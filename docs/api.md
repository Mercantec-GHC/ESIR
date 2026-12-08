# ESIR robot API – contract for the firmware team

Status: **Resume and Stop are implemented on the server and tested with a simulated robot. The firmware does not support them yet and nothing has been tried on a physical robot.**

All calls need the header `X-Device-Key` (unchanged). JSON uses camelCase; enum values are camelCase strings.

## Poll for the next command

```
GET /api/v1/devices/{deviceId}/commands/next
GET /api/v1/devices/{deviceId}/commands/next?capabilities=control
```

- `200` with one command, or `204` when there is nothing.
- **Without** `capabilities=control` (the current firmware) the robot gets exactly what it got before: only emotion commands. Resume and Stop are never sent to it.
- **With** `capabilities=control` the robot says it understands control commands. Only then may it receive them. The value is a comma separated list, case-insensitive, and other values are ignored.

### Emotion command (unchanged fields, two added)

```json
{ "id": "6f1c0b0e-…", "type": "emotion", "emotion": "happy", "action": null,
  "createdAt": "2026-12-07T12:00:00+00:00", "expiresAt": "2026-12-07T12:01:00+00:00", "status": "pending" }
```

Emotions: `happy`, `sad`, `stressed`, `angry`, `tired`, `bored`. Lifetime 60 s. Old firmware that reads only `id` and `emotion` keeps working.

### Control command

```json
{ "id": "0d2e9c3a-…", "type": "control", "emotion": "", "action": "stop",
  "createdAt": "2026-12-07T12:00:00+00:00", "expiresAt": "2026-12-07T12:00:30+00:00", "status": "pending" }
```

`action` is `"stop"` or `"resume"`. Lifetime 30 s. There is no `pause`.

## Report status

```
POST /api/v1/devices/{deviceId}/status
{ "commandId": "<id>", "status": "accepted" | "running" | "completed" }
```

| Result | Meaning |
| --- | --- |
| `204` | Recorded |
| `404` | Unknown command id |
| `400` | Status not allowed (for a control command only `accepted`, `running`, `completed`, and never backwards) |
| `409` | The command has expired or been replaced; the report is ignored |

The website only shows "received", "working" or "done" after the robot reported it. The server never marks a control command done by itself.

## Semantics

- **Delivery is at least once.** The same command is returned on every poll until the robot reports on it (`accepted`, or later). The firmware **must remember the last handled `id`** and not act twice on it, but still report `accepted` again if it sees it again.
- **Stop:** do what the Stop touch pad does today (`stopEverything()`), then report `accepted`, `running`, `completed`. It takes priority: a waiting Stop replaces a waiting Resume, and control commands are delivered before emotion commands.
- **Resume:** leave a stopped or paused state and continue normal operation. If the robot is not stopped or paused, do nothing and still report `completed`. The server does not queue a Resume while a Stop is still waiting to be taken.
- **Expired:** a command not accepted within its lifetime is dropped and never delivered later.
- **Offline:** the server cannot reach a robot that is not polling. The command waits and expires; it is never shown as done.
- **Stop holds emotions:** after the robot reports `accepted` (or later) for a Stop, the server stops handing out emotion commands until the robot reports `accepted` for a Resume. An emotion waiting when the Stop was queued or accepted is dropped (never delivered). A Stop that expires unaccepted holds nothing. `accepted` only means the robot took the command, not that it finished; report `completed` only when it is true.
- Emotion commands keep their old behaviour whenever the robot is not stopped: the newest replaces a waiting one, and any status is accepted.

## What the firmware needs to do (not done)

1. Poll `…/commands/next?capabilities=control`.
2. Read `type` and `action` (today only `id` and `emotion` are read).
3. Handle `type == "control"`: run Stop or Resume, dedupe by `id`.
4. Report `accepted` when a control command is taken, then `running` and `completed` only when they are true.

Where the firmware is today (`net.cpp` on `develop`): it already polls about once per second, without `capabilities=control`, and reads only `id` and `emotion`. For an emotion it reports `running` as soon as the reaction starts and `completed` when it really ends. It reports no `accepted` (the server accepts any status for emotions) and it knows nothing about control commands, so it is never sent Resume or Stop.

## Implemented and tested

- Server: queue, Stop priority, expiry, capability gating, status rules (`RobotStore`, `DeviceController`).
- Password gate and per-login unlock with a per-person rate limit (`ControlGate`, `RobotControlService`).
- The ESIR Robot Control section on `/relax`.
- 33 automated test cases in `test/ESIR.Web.Tests`: emotion compatibility, JSON shapes, Stop priority and queue, expiry, login and password enforcement, expired unlock, missing configuration, simulated robot, `X-Device-Key` checks unchanged.

## Limitations

- No physical robot was used. Real hardware behaviour is unverified.
- Unlock state and the queue are in memory: a server restart locks everyone and drops waiting commands.
- The "stopped" memory is in server memory too: after a restart of the server or the robot it can differ from the physical robot until a Resume is accepted.
- An already-open Blazor connection keeps the sign-in it started with and is not closed on log out. Every command is checked again on the server, and logout and password change end the unlock in all sessions of that account. This is not full Identity session revalidation: other account changes are not noticed by an open page until it is closed or reloaded.
- Wrong-password limits are per person only (5 tries, then 5 minutes). Accounts are free to create, so someone could still guess with many accounts; use a long control password.
- An unlock belongs to one open Relax page of one account. The same account in another browser or tab has its own lock, and failed password tries are counted per account across all of them.
