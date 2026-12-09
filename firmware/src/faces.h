#pragma once
#include <Arduino.h>

enum class Face { Neutral, Happy, Love, Sad, Stressed, Angry, Tired, Bored, Calm, Surprised, Silly, Sleep, Dizzy };

Face faceForEmotion(const String& emotion);

void drawFace(Face face);
void drawNeutralEyes(bool open);
void drawCaption(const char* text);          // one short line under the face, max 13 characters
void drawBreathingFace();               // closed eyes, no mouth
void drawBreathMouth(float level);      // 0.0 = small, 1.0 = wide
void drawCountdown(int number);         // big digit in the middle
void drawMessageCard(const char* text);   // heart + the text wrapped over up to 3 lines
void drawCountNumber(int number, const char* caption);   // big 1-2 digit number + one line under it
void drawSleepZ(int stage);               // 0 = none, 1 = z, 2 = z Z, 3 = z Z Z (small to big, going up)
void drawComplimentCard(const char* text);   // like the message card, but a gold star and gold text
