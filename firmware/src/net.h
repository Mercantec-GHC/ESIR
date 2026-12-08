#pragma once
#include <Arduino.h>

void netBegin();
bool netOnline();
// Checks Wi-Fi and asks the server for a command.
// Returns the emotion ("happy", ...) or "" when there is nothing new.
String netPoll();
// Tells the server how the website's command is going ("completed").
// Does nothing when no website command is active. Never waits.
void netReport(const char* status);
