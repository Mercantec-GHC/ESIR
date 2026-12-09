#pragma once
#include <Arduino.h>

constexpr uint32_t SERIAL_BAUD = 115200;
constexpr uint8_t DISPLAY_ROTATION = 0;

// Touch pads
constexpr unsigned long HOLD_MS = 1000; 
constexpr unsigned long RELEASE_DEBOUNCE_MS = 80;   // pad must stay up this long to count as released
constexpr unsigned long MIN_TAP_MS = 30;             // touches shorter than this are noise
constexpr unsigned long STOP_MS     = 1200;    // "Stopped" feedback

// How long reactions show (ms)
constexpr unsigned long PET_MS      = 2000;
constexpr unsigned long PET_HOLD_MS = 3000;
constexpr unsigned long CHEER_MS    = 5000;
constexpr unsigned long EMOTION_MS  = 10000;   // a feeling picked on the website
constexpr unsigned long HAPPY_MS      = 5000;  // happy face + sparkle
constexpr unsigned long TIRED_FACE_MS = 3000;  // sleepy face, lights fading
constexpr unsigned long TIRED_MSG_MS  = 6000;  // then the "take a break" card
constexpr unsigned long SAD_FACE_MS   = 2500;  // sad face: "I see you"
constexpr unsigned long SAD_MSG_MS    = 6000;  // then a cheerful message
constexpr unsigned long BORED_MS      = 7000;  // silly face + lights

// Angry: count down from 10, lights cool from red to blue
constexpr int ANGER_COUNT = 11; //shows numbers from 10 to 0, assigned 11, bcs it's a shortcut to show the intro and then countdown from 10
constexpr unsigned long ANGER_STEP_MS = 1500;   // time per number (15 s in total)
constexpr unsigned long ANGER_DONE_MS = 3000;   // calm face at the end
constexpr unsigned long ANGER_INTRO_MS = 1500;   // introduction before the countdown starts

// Blinking (only on the idle face)
constexpr unsigned long BLINK_MIN_MS = 2500;   // shortest wait between blinks
constexpr unsigned long BLINK_MAX_MS = 6000;   // longest wait between blinks
constexpr unsigned long BLINK_MS     = 150;    // how long the eyes stay closed

// Breathing: 3-2-1 countdown, then 5 cycles of 4 in, 6 out
constexpr unsigned long COUNTDOWN_STEP_MS = 1000;
constexpr int COUNTDOWN_STEPS = 3;
constexpr unsigned long BREATHE_IN_MS  = 4000;
constexpr unsigned long BREATHE_HOLD_MS = 1500;   // pause after the inhale
constexpr unsigned long BREATHE_OUT_MS = 6000;
constexpr int BREATHE_CYCLES = 2; // set 2 for testing and demo, change to 5 for normal use

// Sleep
constexpr unsigned long SLEEP_AFTER_MS  = 60000;   // inactivity before ESIR falls asleep (1 min for demos)
constexpr unsigned long SLEEP_Z_STEP_MS = 900;     // time between the z, Z, Z animation steps
constexpr unsigned long WAKE_MS         = 2000;    // how long the "good morning" reaction shows

// Motion (the accelerometer reads in g, 1.0 g = gravity). Tune these on the real robot.
constexpr bool  MOTION_DEBUG = false;               // true: print movement values in the Serial Monitor
constexpr float PICKUP_DEV_G = 0.25f;               // movement above this counts towards "being lifted"
constexpr int   PICKUP_SAMPLES = 25;                // ...it must add up to this many readings (about 0.25-0.5 s of lifting)
constexpr unsigned long PICKUP_STILL_MS = 1000;     // must be still this long before the next pick-up counts
constexpr unsigned long TOUCH_BUMP_MS = 600;        // a pad tap bumps the robot: no pick-up this soon after a touch
constexpr float SHAKE_DEV_G = 0.8f;                 // movement this hard counts towards a shake (taps stay below about 0.3)
constexpr int   SHAKE_SCORE = 16;                   // hard readings fill a bucket (+2 each, -1 when calm); full = shake
constexpr unsigned long SHAKE_COOLDOWN_MS = 1500;   // ignore new shakes for this long
constexpr unsigned long PICKUP_MS = 1500;           // surprised face when picked up
constexpr unsigned long DIZZY_MS = 2500;            // dizzy face on shakes 3 and 4
constexpr unsigned long COMPLIMENT_MS = 4000;       // compliment card on shakes 1 and 2
constexpr unsigned long SHAKE_RESET_MS = 10000;     // after this long without a shake the cycle starts over

// LEDs
constexpr uint8_t LED_BRIGHTNESS = 40;         // 0-255; keep it soft for the eyes

// Network
constexpr unsigned long POLL_EVERY_MS  = 1000;
constexpr unsigned long WIFI_RETRY_MS  = 30000;  // try Wi-Fi again every 30 s when offline
constexpr uint32_t HTTP_TIMEOUT_MS     = 2000;
constexpr uint32_t BODY_WAIT_MS        = 2000;   // how long to wait for the body of a command after its headers arrived