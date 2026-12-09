#include "motion.h"
#include "hardware.h"
#include "config.h"
#include <math.h>

// Idea: gravity always pulls with 1 g, so a resting robot reads (almost) the same vector over and over.
// We keep a slow "baseline" of that vector. How far the newest reading is from the baseline
// ("deviation") tells us how much the robot is being moved:
//   small but lasting deviation = picked up, big short jolts = shake.

namespace {
	float bx = 0, by = 0, bz = 1;           // baseline: where gravity points while resting
	bool haveBaseline = false;
	unsigned long lastReadAt = 0;

	// pick-up
	int pickupScore = 0;                    // grows while the robot is being moved, drains when it is calm
	bool pickupArmed = true;                // false until the robot has been still again
	unsigned long lastMovingAt = 0;

	// shake
	int shakeScore = 0;                     // hard movement fills this fast, calm drains it
	unsigned long shakeCooldownUntil = 0;

	unsigned long lastDebugAt = 0;
	float peakDev = 0;                      // biggest deviation since the last debug print
}

Motion motionPoll() {
	unsigned long now = millis();
	if (now - lastReadAt < 10) return Motion::None;           // the sensor gives about 100 readings per second
	lastReadAt = now;

	if (!carrier.IMUmodule.accelerationAvailable()) return Motion::None;
	float x, y, z;
	carrier.IMUmodule.readAcceleration(x, y, z);

	if (!haveBaseline) {                                      // first reading: start from it
		bx = x; by = y; bz = z;
		haveBaseline = true;
		lastMovingAt = now;
		return Motion::None;
	}

	float dx = x - bx, dy = y - by, dz = z - bz;
	float dev = sqrtf(dx * dx + dy * dy + dz * dz);           // how far from "resting"

	bx += 0.02f * dx;                                         // the baseline follows slowly
	by += 0.02f * dy;
	bz += 0.02f * dz;

	if (MOTION_DEBUG) {                                       // print the PEAK of each 100 ms, so short jolts show up
		if (dev > peakDev) peakDev = dev;
		if (now - lastDebugAt >= 100) {
			lastDebugAt = now;
			// if (peakDev > 0.05f) {
			// 	Serial.print("motion peak: ");
			// 	Serial.println(peakDev, 2);
			// }
			peakDev = 0;
		}
	}

	// ---- shake: a lot of hard movement in a short time ----
	if (dev > SHAKE_DEV_G) shakeScore += 2;                   // hard movement fills the bucket quickly...
	else if (shakeScore > 0) shakeScore--;                    // ...and it drains while things are calm
	if (shakeScore >= SHAKE_SCORE && now >= shakeCooldownUntil) {
		shakeScore = 0;
		pickupScore = 0;
		shakeCooldownUntil = now + SHAKE_COOLDOWN_MS;
		pickupArmed = false;                                  // a shake is not a pick-up
		lastMovingAt = now;
		return Motion::Shake;
	}

	// ---- pick-up: movement that lasts, after being still ----
	if (dev > PICKUP_DEV_G) {
		lastMovingAt = now;
		if (pickupScore < PICKUP_SAMPLES + 5) pickupScore++;
	} else if (pickupScore > 0) {
		pickupScore--;
	}
	if (pickupScore >= PICKUP_SAMPLES && pickupArmed) {
		pickupArmed = false;
		pickupScore = 0;
		return Motion::PickUp;
	}
	if (!pickupArmed && dev <= PICKUP_DEV_G && now - lastMovingAt >= PICKUP_STILL_MS) pickupArmed = true;   // still again
	return Motion::None;
}
