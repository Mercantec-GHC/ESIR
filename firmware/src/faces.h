#pragma once
#include <Arduino.h>

enum class Face { Neutral, Happy, Love, Sad, Stressed, Angry, Tired, Bored, Calm, Surprised, Silly };

Face faceForEmotion(const String& emotion);

void drawFace(Face face);
void drawNeutralEyes(bool open);
void drawCaption(const char* text);          // one short line under the face, max 13 characters
void drawBreathingFace();               // closed eyes, no mouth
void drawBreathMouth(float level);      // 0.0 = small, 1.0 = wide
void drawCountdown(int number);         // big digit in the middle
void drawMessageCard(const char* text);   // heart + the text wrapped over up to 3 lines
void drawCountNumber(int number, const char* caption);   // big 1-2 digit number + one line under it
