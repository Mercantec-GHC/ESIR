#pragma once

enum class Motion { None, PickUp, Shake };

// Call every loop. Returns an event once when the robot is picked up or shaken.
Motion motionPoll();
