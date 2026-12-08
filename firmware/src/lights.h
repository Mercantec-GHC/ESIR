#pragma once
#include "faces.h"

void lightsBegin();
void lightsFor(Face face);       // a steady colour that fits the face 
void lightsOff();
void lightsBreathBar(float remaining, bool inhale);
void lightsStartSparkle();                       // twinkling colours until something else sets the lights
void lightsStartFade(unsigned long durationMs);  // amber that slowly dims to off
void lightsUpdate();                             // call every loop(): moves a running effect forward
void lightsStartRainbow();                      // colours spinning around the LEDs
void lightsCoolDown(float progress);              // 0.0 = red ... 1.0 = blue, all LEDs
