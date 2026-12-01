#include <Arduino.h>
#include "messages.h"

namespace {
	// Max 39 characters each (3 lines of 13). This is the offline fallback list.
	const char* const CHEERS[] = {
		"You're doing great",
		"Small steps still count",
		"Be kind to yourself today",
		"You got this!",
		"Breathe. You are okay.",
		"Proud of you!",
		"One thing at a time",
		"It is okay to rest",
		"You are not alone",
		"Today is a fresh start",
	};
	constexpr int COUNT = sizeof(CHEERS) / sizeof(CHEERS[0]);   // number of messages
	int lastIndex = -1;                                         // remembers the previous pick
}

const char* messagePick() {
	int i;
	do { i = random(COUNT); } while (i == lastIndex && COUNT > 1);   // pick again if it repeats
	lastIndex = i;
	return CHEERS[i];
}