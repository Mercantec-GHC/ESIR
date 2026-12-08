#include <Arduino.h>
#include "config.h"
#include "hardware.h"
#include "faces.h"
#include "lights.h"
#include "touch.h"
#include "net.h"
#include "messages.h"

MKRIoTCarrier carrier;

enum class Mode { Idle, Reaction, Breathing, Counting, Paused };
Mode mode = Mode::Idle;
unsigned long reactionEndsAt = 0;

// Optional second step: when the current face ends, show this message card
const char* pendingText = nullptr;
unsigned long pendingMs = 0;
Face pendingLights = Face::Neutral;

// Breathing
unsigned long breathStartedAt = 0;
int lastPhase = -1;               // 0 = breathe in, 1 = breathe out
int lastNumber = -1;              // for countdown
unsigned long lastLedUpdate = 0;

// Counting down (angry)
unsigned long countStartedAt = 0;
int lastCountNumber = -1;
unsigned long lastCountLed = 0;

// Blinking
unsigned long nextBlinkAt = 0;
unsigned long eyesOpenAt = 0;
bool eyesClosed = false;

void scheduleBlink() {
	nextBlinkAt = millis() + random(BLINK_MIN_MS, BLINK_MAX_MS);
}

void updateBlink() {
	if (mode != Mode::Idle) return;
	unsigned long now = millis();
	if (!eyesClosed && long(now - nextBlinkAt) >= 0) {
		drawNeutralEyes(false);
		eyesClosed = true;
		eyesOpenAt = now + BLINK_MS;
	} else if (eyesClosed && long(now - eyesOpenAt) >= 0) {
		drawNeutralEyes(true);
		eyesClosed = false;
		scheduleBlink();
	}
}

void goIdle() {
	mode = Mode::Idle;
	netReport("completed");   // tell the website the reaction is over
	drawFace(Face::Neutral);
	lightsOff();
	eyesClosed = false;
	scheduleBlink();
}

void react(Face face, unsigned long durationMs, const char* caption = nullptr) {
	pendingText = nullptr;                       // a new reaction cancels a waiting message
	mode = Mode::Reaction;
	reactionEndsAt = millis() + durationMs;
	drawFace(face);
	if (caption) drawCaption(caption);
	lightsFor(face);
}

void showMessage(const char* text, unsigned long durationMs, Face lights = Face::Love) {
	pendingText = nullptr;
	mode = Mode::Reaction;                       // same mode as react(), so loop() ends it
	reactionEndsAt = millis() + durationMs;
	drawMessageCard(text);
	lightsFor(lights);
}

// Call right after react(): when that face ends, the message card follows.
void thenMessage(const char* text, unsigned long durationMs, Face lights = Face::Love) {
	pendingText = text;
	pendingMs = durationMs;
	pendingLights = lights;
}

void stopEverything() {
	if (mode == Mode::Idle) return;                 // nothing to stop, don't redraw
	pendingText = nullptr;
	mode = Mode::Reaction;                          // loop() returns to idle when the timer ends
	reactionEndsAt = millis() + STOP_MS;
	drawFace(Face::Calm);
	drawCaption("Stopped");
	lightsOff();                                    // react() would colour the LEDs, Stop must not
}

void startBreathing() {
	pendingText = nullptr;
	mode = Mode::Breathing;
	breathStartedAt = millis();
	lastPhase = -1;
	lastNumber = -1;
	lightsOff();
}

void startCounting() {
	drawMessageCard("We will count from 10 to 1 together");
	pendingText = nullptr;
	mode = Mode::Counting;
	countStartedAt = millis();
	lastCountNumber = -1;
	lightsOff();
}

void updateCounting() {
	const unsigned long totalMs = ANGER_COUNT * ANGER_STEP_MS;
	unsigned long elapsed = millis() - countStartedAt;

	if (elapsed >= totalMs) {
		react(Face::Calm, ANGER_DONE_MS, "Feel better?");
		return;
	}

	if (elapsed < ANGER_INTRO_MS) {
		return;
	}

	int number = ANGER_COUNT - int(elapsed / ANGER_STEP_MS);   // 10, 9, ... 1
	if (number != lastCountNumber) { 		
		lastCountNumber = number;
		drawCountNumber(number, "Let it go");
	}

	if (millis() - lastCountLed >= 40) {                       // smooth red -> blue
		lastCountLed = millis();
		lightsCoolDown(float(elapsed) / totalMs);
	}
}

void updateBreathing() {
	const unsigned long countdownMs = COUNTDOWN_STEPS * COUNTDOWN_STEP_MS;
	const unsigned long cycleMs = BREATHE_IN_MS + BREATHE_HOLD_MS + BREATHE_OUT_MS + BREATHE_HOLD_MS;
	unsigned long elapsed = millis() - breathStartedAt;

	// Part 1: countdown 3, 2, 1
	if (elapsed < countdownMs) {
		int number = COUNTDOWN_STEPS - int(elapsed / COUNTDOWN_STEP_MS);
		if (number != lastNumber) {
			lastNumber = number;
			drawCountdown(number);
		}
		return;
	}

	// Part 2: breathing cycles
	unsigned long sinceStart = elapsed - countdownMs;
	if (sinceStart >= cycleMs * BREATHE_CYCLES) 
	{ 
		react(Face::Happy, 3000, "Well done!");
		return; 
	}

	unsigned long t = sinceStart % cycleMs;               // time inside this cycle
		int phase;                                            // 0 = inhale, 1 = hold, 2 = exhale, 3 = rest
	float progress;                                       // 0.0 -> 1.0 inside the phase
	if (t < BREATHE_IN_MS) {
		phase = 0;
		progress = float(t) / BREATHE_IN_MS;
	} else if (t < BREATHE_IN_MS + BREATHE_HOLD_MS) {
		phase = 1;
		progress = float(t - BREATHE_IN_MS) / BREATHE_HOLD_MS;
	} else if (t < BREATHE_IN_MS + BREATHE_HOLD_MS + BREATHE_OUT_MS) {
		phase = 2;
		progress = float(t - BREATHE_IN_MS - BREATHE_HOLD_MS) / BREATHE_OUT_MS;
	} else {
		phase = 3;                                        // rest after the exhale
		progress = 0.0f;
	}
	
	if (phase != lastPhase) {
		if (lastPhase == -1) drawBreathingFace();         // first time: replace the countdown
		lastPhase = phase;
		const char* names[] = { "Inhale", "", "Exhale", "" };
		drawCaption(names[phase]);
	}

	if (millis() - lastLedUpdate >= 40) {                 // about 25 updates per second
		lastLedUpdate = millis();
		if (phase == 0) {
			lightsBreathBar(1.0f - progress, true);       // teal, going off one by one
			drawBreathMouth(progress);                    // growing
		} else if (phase == 2) {
			lightsBreathBar(1.0f - progress, false);      // blue, going off one by one
			drawBreathMouth(1.0f - progress);             // shrinking
		} else {
			lightsBreathBar(0.0f, false);                 // rest: lights off
			drawBreathMouth(0.0f);                        // mouth stays small
		}
	}
}

void handleTouch(const TouchEvent& e) {
	if (e.kind == TouchKind::None) return;
	Serial.print(e.kind == TouchKind::Hold ? "Hold pad " : "Tap pad ");
	Serial.println(e.pad);

	if (e.pad == 4) { stopEverything(); return; }   // Stop always wins
	if (mode == Mode::Breathing || mode == Mode::Counting) return;   // exercises: only Stop works

	bool calmMoment = (mode == Mode::Idle || mode == Mode::Reaction);

	switch (e.pad) {
		case 0:   // Pet
			if (!calmMoment) break;
			if (e.kind == TouchKind::Hold) react(Face::Love, PET_HOLD_MS);
			else react(Face::Happy, PET_MS, "Hehe!");
			break;
		case 1:   // Breathe
			if (e.kind == TouchKind::Tap) startBreathing();
			break;
				case 2:   // Cheer me up
			if (e.kind == TouchKind::Tap && calmMoment) showMessage(messagePick(), CHEER_MS);
			break;
	}
}

void handleEmotion(const String& emotion) {
	if (emotion.length() == 0) return;
	Serial.print("Website says: ");
	Serial.println(emotion);
	if (mode == Mode::Breathing || mode == Mode::Counting) {   // only the Stop pad may interrupt
		Serial.println("  ignored: exercise in progress");
		netReport("completed");                    // command is consumed, so it is not sent again
		return;
	}
	if (emotion == "stressed") {
		startBreathing();
	} else if (emotion == "angry") {
		startCounting();                               // count down from 10
	} else if (emotion == "happy") {
		react(Face::Happy, HAPPY_MS, "Yuubbiii!!!");
		lightsStartRainbow();                   // after react(), which sets a steady colour
	} else if (emotion == "tired") {
		react(Face::Tired, TIRED_FACE_MS);
		lightsStartFade(TIRED_FACE_MS);             // amber slowly dims
		thenMessage("It's okay to take 5 min break", TIRED_MSG_MS, Face::Neutral);   // lights off for rest
	} else if (emotion == "sad") {
		react(Face::Sad, SAD_FACE_MS);                 // first show that the robot noticed
		thenMessage(messagePick(), SAD_MSG_MS);        // then comfort with a random cheerful message
	} else if (emotion == "bored") {
		react(Face::Silly, BORED_MS);
		lightsStartSparkle();                          // after react(), which sets steady lights
	} else {
		react(faceForEmotion(emotion), EMOTION_MS);
	}
}

void setup() {
	Serial.begin(SERIAL_BAUD);
	while (!Serial && millis() < 3000) {}   // wait up to 3 s for the Serial Monitor

	carrier.withCase();   // turn on when the board sits inside the 3D-printed case
	if (!carrier.begin()) {
		Serial.println("Opla carrier not found. Check that the board is seated properly.");
		while (true) {}
	}
	carrier.display.setRotation(DISPLAY_ROTATION);
	lightsBegin();
	randomSeed(micros());
	goIdle();
	netBegin();
}

void loop() {
	handleTouch(touchPoll());

	if (mode == Mode::Reaction && long(millis() - reactionEndsAt) >= 0) {
		if (pendingText) showMessage(pendingText, pendingMs, pendingLights);   // step two
		else goIdle();
	}
	lightsUpdate();
	if (mode == Mode::Breathing) updateBreathing();
	if (mode == Mode::Counting) updateCounting();   
	updateBlink();

	handleEmotion(netPoll());                          
}