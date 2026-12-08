#include "lights.h"
#include "hardware.h"
#include "config.h"

namespace {
	constexpr int LED_COUNT = 5;

	// A running light effect. Any normal light call (off / for / breath bar) cancels it.
	enum class Effect { None, Sparkle, Fade };
	Effect effect = Effect::None;
	unsigned long effectStart = 0;
	unsigned long effectLength = 0;
	unsigned long lastEffectStep = 0;

	// Write colours as normal RGB; the carrier's LEDs want green, red, blue
	uint32_t colour(uint8_t r, uint8_t g, uint8_t b) {
		return carrier.leds.Color(g, r, b);
	}

	void fillAll(uint32_t c) {
		for (int i = 0; i < LED_COUNT; i++) carrier.leds.setPixelColor(i, c);
		carrier.leds.show();
	}
}

void lightsBegin() {
	carrier.leds.setBrightness(LED_BRIGHTNESS);   // global cap for all colours
	lightsOff();
}

void lightsOff() {
	effect = Effect::None;
	fillAll(0);
}

void lightsFor(Face face) {
	effect = Effect::None;
	switch (face) {
		case Face::Happy:    fillAll(colour(255, 180, 0));  break;  // warm yellow
		case Face::Love:     fillAll(colour(255, 80, 120)); break;  // pink
		case Face::Sad:      fillAll(colour(40, 80, 255));  break;  // soft blue
		case Face::Stressed:
		case Face::Calm:     fillAll(colour(0, 200, 160));  break;  // teal
		case Face::Angry:    fillAll(colour(0, 200, 60));   break;  // calm green
		case Face::Tired:    fillAll(colour(255, 100, 0));  break;  // amber
		case Face::Bored: {                                         // rainbow
			const uint32_t c[LED_COUNT] = {
				colour(255, 0, 0), colour(255, 160, 0), colour(0, 200, 0),
				colour(0, 120, 255), colour(160, 0, 255) };
			for (int i = 0; i < LED_COUNT; i++) carrier.leds.setPixelColor(i, c[i]);
			carrier.leds.show();
			break;
		}
		default: lightsOff(); break;
	}
}

void lightsBreathBar(float remaining, bool inhale) {
	effect = Effect::None;
	uint32_t on = inhale ? colour(0, 200, 160)      // teal
	                     : colour(60, 100, 255);    // soft blue
	int count = (int)ceilf(remaining * LED_COUNT);  // 1.0 -> 5 LEDs, 0.5 -> 3, 0.0 -> 0
	for (int i = 0; i < LED_COUNT; i++)
		carrier.leds.setPixelColor(i, i < count ? on : 0);
	carrier.leds.show();
}

void lightsStartSparkle() {
	effect = Effect::Sparkle;
	lastEffectStep = 0;
}

void lightsStartFade(unsigned long durationMs) {
	effect = Effect::Fade;
	effectStart = millis();
	effectLength = durationMs;
	lastEffectStep = 0;
}

void lightsUpdate() {
	if (effect == Effect::None) return;
	unsigned long now = millis();
	if (now - lastEffectStep < 70) return;           // about 14 steps per second is plenty
	lastEffectStep = now;

	if (effect == Effect::Sparkle) {
		const uint32_t palette[] = {
			colour(255, 180, 0), colour(255, 80, 120), colour(0, 200, 160),
			colour(255, 255, 255), 0 };              // 0 = this LED is off right now
		for (int i = 0; i < LED_COUNT; i++)
			carrier.leds.setPixelColor(i, palette[random(5)]);
		carrier.leds.show();
	} else {                                         // Fade
		unsigned long t = now - effectStart;
		if (t >= effectLength) { lightsOff(); return; }
		float left = 1.0f - float(t) / effectLength; // 1.0 -> 0.0
		fillAll(colour((uint8_t)(255 * left), (uint8_t)(100 * left), 0));
	}
}
