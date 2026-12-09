# ESIR – Emotional Supportive Interactive Robot

**A small desk robot that notices how you feel, and answers with a face, light and kind words.**

ESIR is a companion for students. You touch it, pick it up or shake it. You tell it how you feel on a website. It answers with an animated face, soft LED light, supportive messages and short calming exercises.

> ESIR is a companion, not a therapist or an emergency service. It does not record conversations and it stores no emotion history. The website stores only the account details of people who sign up.

**Status:** V1 (core) works end to end: robot, website, API and deployment. Student project at Mercantec, November–December 2026.

---

## Contents

1. [At a glance](#at-a-glance)
2. [What ESIR does](#what-esir-does)
3. [Architecture](#architecture)
4. [Connect an Arduino to the server](#connect-an-arduino-to-the-server)
5. [Developer guide](#developer-guide)
6. [Robot API reference](#robot-api-reference)
7. [Configuration](#configuration)
8. [Accounts and login](#accounts-and-login)
9. [Robot control (Issue #31)](#robot-control-issue-31)
10. [Firmware reference](#firmware-reference)
11. [Deployment](#deployment)
12. [Roadmap](#roadmap)
13. [Way of working and team](#way-of-working-and-team)

---

## At a glance

| | |
| --- | --- |
| **The idea** | A robot that responds to feelings with comfort, not with data |
| **Robot** | Arduino MKR WiFi 1010 + Arduino Opla (MKR IoT Carrier): round display, 5 touch pads, 5 RGB LEDs, motion sensor |
| **Website** | Blazor Server on .NET 10: pick a feeling, see the robot's status, relax exercises, accounts |
| **Connection** | The robot asks the server for commands over HTTP + JSON, about once per second |
| **Hosting** | Docker Compose on Dokploy, behind Cloudflare and Traefik, with PostgreSQL |
| **Live site** | https://esir.mercantec.tech |

### Demo in four steps

1. Open the **Relax** page of the website (`/relax`) and pick **Sad**.
2. Within about a second the robot shows a sad face, then a cheerful message.
3. Pick **Angry**: the robot counts down from 10 while its lights fade from red to blue.
4. Pick the robot up, shake it, or leave it alone for a minute and watch it fall asleep.

---

## What ESIR does

### Touch pads

Five pads below the display. A **tap** is a short touch, a **hold** is one second or more. In the Serial Monitor the pads are numbered 0–4; this README uses 1–5.

| Pad | Name | What it does |
| --- | --- | --- |
| 1 | **Pet** | Tap: happy face and "Hehe!" for 2 s. Hold: hearts for 3 s. While asleep, a **hold wakes ESIR up** ("Good morning") |
| 2 | **Breathe** | Guided breathing: a 3-2-1 countdown, then breathe in, hold, breathe out, rest. The LEDs count down the time left, the mouth grows and shrinks |
| 3 | **Cheer me up** | A random supportive message on a card with a heart |
| 4 | **Goodnight** | Sends ESIR to sleep right away |
| 5 | **Stop** | Cancels whatever the robot is doing and goes back to idle. The only pad that works during an exercise |

### Feelings from the website

| Feeling | What the robot does |
| --- | --- |
| **Happy** | Happy face with "Yuubbiii!!!" and a rainbow of LEDs for 5 s |
| **Sad** | Sad face for 2.5 s ("I see you"), then a random cheerful message for 6 s |
| **Stressed** | Starts the guided breathing exercise |
| **Angry** | An introduction card, then a slow countdown from 10 to 1 while the LEDs fade from red to blue, then a calm face with "Feel better?" |
| **Tired** | Sleepy face while amber LEDs slowly dim, then the card "It's okay to take 5 min break" |
| **Bored** | Silly face (a wink and a tongue) with sparkling LEDs for 7 s |

### Movement and sleep

| Event | What the robot does |
| --- | --- |
| **Picked up** | Surprised face and "Whoa!". If asleep, it wakes up ("Oh!") |
| **Shake** | Shakes 1 and 2: a compliment card (gold star, gold text). Shakes 3 and 4: a dizzy face with a spinning rainbow. Then the cycle starts over, also after 10 s without a shake |
| **No activity for 60 s** | ESIR falls asleep: closed eyes and a "z", "Z", "Z" that float up and to the right. The 60 s is a demo value (`SLEEP_AFTER_MS`) |
| **Wake up** | Pick it up, shake it, hold pad 1, or send a feeling from the website |

Other behaviour:

- While idle the robot blinks every few seconds.
- During breathing and the anger countdown, every pad except Stop is ignored, and feelings from the website are ignored too.
- The robot keeps working without Wi-Fi. Touch never depends on the network.

### The website

| Page | Address | What it offers |
| --- | --- | --- |
| About ESIR | `/` | What ESIR is |
| Relax | `/relax` | Pick a feeling, see if the robot is online and how the last feeling is going, breathing animation, two short exercises (5-4-3-2-1 and letting go of tension), Resume/Stop controls |
| Progress | `/progress` | How far the project has come |
| Team | `/team` | The people behind ESIR |
| My ESIR | `/my-esir` | Your profile (needs a login) |
| Log in and create account | `/account/login`, `/account/register` | Accounts for the site |
| API documentation | `/swagger` | Swagger UI for the robot API |

---

## Architecture

### The big picture

```mermaid
flowchart LR
    subgraph Browser
        B["Student<br/>Relax page"]
    end
    subgraph Server["ESIR server (Docker Compose on Dokploy)"]
        W["Blazor Server<br/>pages and components"]
        S["RobotStore<br/>commands and robot status<br/>(in memory)"]
        A["Robot API<br/>MVC controller"]
        D[("PostgreSQL<br/>user accounts only")]
    end
    subgraph Robot["ESIR robot"]
        F["Firmware<br/>MKR WiFi 1010 + Opla"]
    end
    B <-->|"SignalR"| W
    W --> S
    A <--> S
    W --> D
    F -->|"HTTP polling every second"| A
    CF["Cloudflare and Traefik"] -.-> W
    CF -.-> A
```

Three simple ideas hold the design together:

- **The robot always asks, the server never calls.** The robot sits behind a router, so the server could not reach it anyway. Polling once per second is simple, robust and easy to debug.
- **The server keeps the live state in memory.** Commands and robot status are small and short-lived. Only user accounts need a database.
- **The robot never waits for the network.** Touch, animation and blinking keep running while a request is on its way.

### What happens when someone picks a feeling

```mermaid
sequenceDiagram
    participant U as Student (browser)
    participant S as ESIR server
    participant R as Robot
    U->>S: Click "Sad" (SignalR)
    S->>S: RobotStore queues the command
    loop every second
        R->>S: GET commands/next
        S-->>R: 204 nothing waiting
    end
    R->>S: GET commands/next
    S-->>R: 200 command "sad"
    R->>R: Show face and message
    R->>S: POST status "running"
    R->>S: POST status "completed" (when the reaction ends)
    S-->>U: Status updates on the page
```

1. The Blazor page calls `RobotStore` directly. There is no separate web request for it.
2. The robot gets the command on its next poll, at the latest one second later.
3. The robot shows the reaction at once, then reports `running`, and `completed` when the reaction really ends.
4. The website shows only what the robot has reported. The robot counts as **online** if it asked for a command in the last 15 s.

### Firmware architecture

The firmware is one loop that never blocks. Every pass does a little of everything:

```
loop()
 ├─ handleTouch(touchPoll())        pads: taps and holds, debounced
 ├─ handleMotion(motionPoll())      accelerometer: pick-up and shake
 ├─ end of a reaction?              go idle, or show the message that follows the face
 ├─ lightsUpdate()                  sparkle, rainbow, fade
 ├─ breathing / countdown / sleep   update the running activity
 ├─ fall asleep after 60 s idle?
 ├─ updateBlink()
 └─ handleEmotion(netPoll())        network: send, wait, read, report (without waiting)
```

The robot is always in one mode:

```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> Reaction: touch, feeling, pick-up, shake
    Reaction --> Reaction: message follows the face
    Reaction --> Idle: timer ends
    Idle --> Breathing: pad 2 or Stressed
    Idle --> Counting: Angry
    Breathing --> Reaction: finished or Stop
    Counting --> Reaction: finished or Stop
    Idle --> Sleeping: 60 s without activity or pad 4
    Sleeping --> Reaction: pick-up, shake, hold pad 1, feeling
```

| Module | Responsibility |
| --- | --- |
| `main.cpp` | Modes, pad behaviour, reactions to feelings, the main loop |
| `faces.cpp` | Draws faces, captions, big numbers, message cards, the sleeping "z" animation |
| `lights.cpp` | LED colours and effects. Effects advance a little on every loop pass |
| `touch.cpp` | Turns the five pads into taps and holds, with debouncing |
| `motion.cpp` | Reads the accelerometer and detects pick-up and shake |
| `net.cpp` | Wi-Fi, polling and status reports as a small state machine that never waits |
| `messages.cpp` | The cheer and compliment lists, picked at random without repeating |

### Server architecture

| Layer | Where | Responsibility |
| --- | --- | --- |
| Pages and components | `Components/` | Relax page, feeling picker, robot control, account pages |
| Robot API | `Api/Controllers/DeviceController.cs` | `commands/next` and `status`, protected by the device key filter |
| State | `Services/RobotStore.cs` | The pending command, the robot's last contact, Resume/Stop rules |
| Robot control | `Services/RobotControlService.cs`, `ControlGate.cs` | Login plus control password in front of Resume and Stop |
| Accounts | `Data/`, ASP.NET Core Identity | Users, hashed passwords, migrations run at startup |

### Design decisions

| Decision | Why | Trade-off |
| --- | --- | --- |
| Robot polls the server | Works behind routers and school networks, no open ports on the robot | Up to one second of delay |
| In-memory state | Simple and fast, nothing personal is stored | A restart forgets the current command. Run one replica only |
| One robot, one command slot | Matches the project: one team robot | The newest feeling replaces one that is still waiting. No multi-robot support yet |
| Device key in a header | Cheap protection so that only the robot can ask for commands | Sent over plain HTTP today. HTTPS for the robot is a later step |
| Non-blocking network code | A slow connection must never make the robot deaf to touch | More code than a simple blocking request |
| Behaviour in firmware, feelings from the server | The robot reacts even without Wi-Fi to touch | New reactions need a firmware upload |

---

## Connect an Arduino to the server

This chapter takes a robot from a USB cable to "Robot: online" on the website. The same steps apply to your own board; see [Protocol cheat sheet](#protocol-cheat-sheet) if you want to write your own firmware.

### What you need

- Arduino **MKR WiFi 1010** with the **MKR IoT Carrier (Opla)** and a USB cable
- A computer with [VS Code and the PlatformIO extension](https://platformio.org/)
- A Wi-Fi network the board can join (see the warning below)
- The server: either the **deployed site** or your **own computer** running the stack

> **Wi-Fi warning:** the MKR WiFi 1010 cannot join WPA2-Enterprise networks, which most schools use. Use a phone hotspot (2.4 GHz) or a home network.

### Step 1: choose the server

| | Local server | Deployed server |
| --- | --- | --- |
| **Good for** | Development, demos, recording, no one else can click your robot | Showing the real site |
| **Address the robot uses** | The LAN IP of your computer | `esir.mercantec.tech` |
| **Port** | `5080` | `80` |
| **Needs** | Computer and robot on the **same network**, a firewall rule for port 5080 | Internet access for the robot |
| **Start it** | `docker compose up --build` (see [Developer guide](#developer-guide)) | Already running |

The deployed site is public. Anyone who opens `/relax` can send a feeling to **your** robot, because there is only one robot slot on the server.

### Step 2: set the device key on the server

The robot proves who it is with a secret key in the `X-Device-Key` header. The server compares it with its own copy.

- **Local:** put `ESIR_DEVICE_KEY=<your key>` in `.env` (copied from `.env.example`). Without it the default is `dev-key-change-me`.
- **Deployed:** set `ESIR_DEVICE_KEY` in the environment of the Compose service in Dokploy.

The device id defaults to `esir-01` (`ESIR_DEVICE_ID`). Use a key you don't use anywhere else. The robot sends it over plain HTTP, so treat it as a shared classroom secret, not a password.

### Step 3: fill in the secrets file on the robot

Copy `firmware/include/arduino_secrets.example.h` to `firmware/include/arduino_secrets.h`. The file is git-ignored.

```cpp
#define SECRET_WIFI_SSID     "YOUR_WIFI_NAME"
#define SECRET_WIFI_PASS     "YOUR_WIFI_PASSWORD"
#define SECRET_SERVER_HOST   "192.168.1.50"       // see the table below
#define SECRET_SERVER_PORT   5080
#define SECRET_DEVICE_ID     "esir-01"
#define SECRET_DEVICE_KEY    "dev-key-change-me"  // must match the server
```

| Value | Local server | Deployed server |
| --- | --- | --- |
| `SECRET_SERVER_HOST` | LAN IP of your computer (`ipconfig` on Windows, for example `172.20.10.2` on an iPhone hotspot) | `esir.mercantec.tech` |
| `SECRET_SERVER_PORT` | `5080` | `80` |
| `SECRET_DEVICE_ID` | `esir-01` | `esir-01` |
| `SECRET_DEVICE_KEY` | Same as `ESIR_DEVICE_KEY` in `.env` | Same as `ESIR_DEVICE_KEY` in Dokploy |

The host is written **without** `http://` and without a path. A hotspot can give your computer a new address when it restarts, so check it again before a demo.

### Step 4: check the server before you touch the robot

From a computer on the same network, replace the key with yours:

```powershell
curl.exe -i -H "X-Device-Key: <your key>" http://<host>:<port>/api/v1/devices/esir-01/commands/next
```

| You see | Meaning |
| --- | --- |
| `204 No Content` | The server is reachable and the key is right. Nothing is waiting |
| `200 OK` with JSON | Same, and a feeling was waiting |
| `401 Unauthorized` | The key is missing or wrong, or `ESIR_DEVICE_KEY` was never set on the server |
| `404 Not Found` | The device id is wrong. It must be `esir-01` unless you changed `ESIR_DEVICE_ID` |
| Timeout | A firewall or the wrong address. See the table below |

For a local server on Windows, allow the port once (administrator PowerShell). A **block** rule for Docker or ESIR overrides an allow rule, so list those too:

```powershell
New-NetFirewallRule -DisplayName "ESIR 5080" -Direction Inbound -Protocol TCP -LocalPort 5080 -Action Allow -Profile Any
Get-NetFirewallRule -Direction Inbound -Action Block -Enabled True | Where-Object DisplayName -match "docker|esir" | Select DisplayName
```

### Step 5: upload the firmware

```bash
cd firmware
pio run --target upload
pio device monitor
```

### Step 6: check the robot

In the Serial Monitor (115200 baud) you should see the board connect:

```
Connecting to Wi-Fi...
Wi-Fi connected, IP ***.**.**.*
```

Then pick a feeling on the website. The monitor prints `Website says: sad` and the face appears within about a second. On the **Relax** page the robot shows as **online**, and the status of the last feeling goes from "waiting for ESIR" to "ESIR is responding" to "done".

### Troubleshooting

| Problem | Likely cause and fix |
| --- | --- |
| `No Wi-Fi yet. Touch still works; retrying later.` | Wrong name or password, a WPA2-Enterprise network, or 5 GHz only. Use a 2.4 GHz hotspot. The robot retries every 30 s |
| `Server rejected the device key` | `SECRET_DEVICE_KEY` does not match `ESIR_DEVICE_KEY`. On a deployed server, check the variable belongs to the **Compose service** |
| Robot never reacts, website says "Robot: offline" | Wrong host or port, the robot and server are on different networks, or the firewall blocks port 5080. Repeat step 4 from the same network as the robot |
| Website shows "ESIR did not answer" | The command waited 60 s without being picked up. The robot was offline or asleep without a connection |
| `Request failed: bad body` | A slow or lossy connection delivered the headers but the JSON body arrived late. The robot waits up to `BODY_WAIT_MS` (8 s). Move closer, use a local server, or a better network |
| Feelings arrive slowly | Mobile data (phone hotspot to the internet) can add seconds. A local server on the same hotspot avoids it |
| A feeling is ignored | The robot was breathing or counting down. Press Stop (pad 5) first |
| Buttons on the website light up on their own | The site and the robot are shared. Someone else is using the public site. Use a local server |
| Nothing works after changing the secrets | Upload again. The values are compiled into the firmware |

### Protocol cheat sheet

Writing your own firmware? The robot needs only four things:

1. **Ask** every second: `GET /api/v1/devices/{deviceId}/commands/next` with the header `X-Device-Key` and a `Host` header (required when the server is behind Traefik).
2. **Read the answer:** `204` means nothing to do. `200` carries a JSON command with an `id` and an `emotion`.
3. **Remember the last `id`.** The server offers the same command on every poll until the robot reports on it.
4. **Report back:** `POST /api/v1/devices/{deviceId}/status` with `{"commandId": "<id>", "status": "running"}` and later `"completed"`.

The robot never has to open a port. The full contract is in [Robot API reference](#robot-api-reference) and [docs/api.md](docs/api.md).

A minimal blocking example with the libraries the project already uses (`WiFiNINA`, `ArduinoHttpClient`, `ArduinoJson`). The real firmware does the same without waiting, see `firmware/src/net.cpp`:

```cpp
WiFiClient wifi;
HttpClient http(wifi, SECRET_SERVER_HOST, SECRET_SERVER_PORT);
String lastId;

void pollOnce() {
  http.beginRequest();
  http.get(String("/api/v1/devices/") + SECRET_DEVICE_ID + "/commands/next");
  http.sendHeader("X-Device-Key", SECRET_DEVICE_KEY);
  http.endRequest();
  int code = http.responseStatusCode();
  String body = http.responseBody();
  if (code != 200) return;                       // 204 = nothing waiting, 401 = wrong key

  JsonDocument doc;
  if (deserializeJson(doc, body)) return;
  String id = doc["id"].as<String>();
  if (id == lastId) return;                      // already handled
  lastId = id;

  String emotion = doc["emotion"].as<String>();  // "happy", "sad", ...
  // ... show the emotion on your own hardware ...

  String report = "{\"commandId\":\"" + id + "\",\"status\":\"completed\"}";
  http.beginRequest();
  http.post(String("/api/v1/devices/") + SECRET_DEVICE_ID + "/status");
  http.sendHeader("Content-Type", "application/json");
  http.sendHeader("Content-Length", report.length());
  http.sendHeader("X-Device-Key", SECRET_DEVICE_KEY);
  http.beginBody();
  http.print(report);
  http.endRequest();
  http.responseStatusCode();
  http.responseBody();
}
```

Good to know when you build on this:

- A blocking request freezes the board while it waits. On a slow network that can be several seconds, and touch events are missed. The ESIR firmware avoids this with a small state machine.
- The server currently serves **one robot**: one command slot, one device. More boards would need per-device state and keys (see the [Roadmap](#roadmap)).

---

## Developer guide

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Visual Studio 2026 or VS Code with the C# Dev Kit
- [Docker](https://www.docker.com/) (the website needs a PostgreSQL database)
- VS Code with the [PlatformIO](https://platformio.org/) extension for the firmware

### Run the whole stack with Docker

```bash
git clone https://github.com/Mercantec-GHC/ESIR.git
cd ESIR
cp .env.example .env        # then edit .env and set your own values
docker compose up --build
```

Open `http://localhost:5080`. Docker starts the database and the app, creates the tables and publishes port 5080 for the robot.

| Variable in `.env` | Purpose |
| --- | --- |
| `POSTGRES_PASSWORD` | Database password. Required. Use only letters, digits, `-` and `_` |
| `ESIR_DEVICE_KEY` | The key the robot must send. Default: `dev-key-change-me` |
| `ESIR_CONTROL_PASSWORD` | Optional. Unlocks Resume and Stop. Empty keeps the controls off |

### Run the website without Docker for the app

The app refuses to start without a database connection. Start only the database in Docker, then give the app its connection string as a user secret:

```bash
docker compose up -d db
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5433;Database=esir;Username=esir;Password=<POSTGRES_PASSWORD from .env>" --project src/ESIR.Web
dotnet run --project src/ESIR.Web
```

The app listens on `http://0.0.0.0:5080` and uses the device key `dev-key-change-me` from `appsettings.Development.json`. Migrations run at startup.

### Tests

```bash
dotnet test ESIR.slnx
```

The xUnit tests in `test/ESIR.Web.Tests/` cover the robot store, the robot API, the control gate and the control service. They use a simulated robot, with no network and no database.

### Repository structure

```
src/ESIR.Web/              Blazor Server app, robot API, Identity, EF Core migrations
  Api/                     robot API: controller and the device key filter
  Components/              pages, shared components and the account pages
  Services/                RobotStore, RobotControlService, ControlGate
  Data/                    database context, entities and migrations
test/ESIR.Web.Tests/       xUnit tests
firmware/                  PlatformIO project for the Arduino MKR WiFi 1010 + Opla
  src/                     main, faces, lights, touch, motion, net, messages
  include/                 config.h (settings) and the secrets file (git-ignored)
docs/                      project pitch and the robot API contract
compose.yaml               production stack: web app + PostgreSQL (used by Dokploy)
compose.override.yaml      local additions: port 5080 and a development device key
Dockerfile                 container image of the web app
.env.example               variables to copy into .env
```

### Add a new reaction to the robot

For a new behaviour such as a "celebrate" reaction:

1. **Face:** add a name to `enum class Face` in `faces.h` and a `case` in `drawFace()` in `faces.cpp`.
2. **Lights (optional):** add an effect in `lights.cpp` that advances a little in `lightsUpdate()`, and declare it in `lights.h`. Never wait inside an effect.
3. **Behaviour:** use `react(face, ms, "caption")` for a face with a caption, `showMessage(...)` for a message card, or `thenMessage(...)` to show a message after the face. Put the code in `handleEmotion()` (for a feeling) or `handleTouch()` (for a pad).
4. **Settings:** keep durations and thresholds in `config.h`, not in the code.
5. **Rule:** never call `delay()` or wait in a loop. Everything must advance a little per pass through `loop()`, or touch stops working.

### Add a new feeling end to end

1. **Server:** add the name to `RobotStore.Emotions` in `Services/RobotStore.cs`.
2. **Website:** add a sentence in `FeelingPicker.razor.cs` (`Messages`) and, if you like, a face in `RobotFace`.
3. **Firmware:** add a branch in `handleEmotion()` in `main.cpp`. A feeling the firmware does not know falls back to a plain face.
4. Run `dotnet test ESIR.slnx` and try it with `curl` or the robot.

---

## Robot API reference

All robot calls need the header `X-Device-Key`. An unknown device id gives `404`, a missing or wrong key gives `401`. JSON uses camelCase and enum values are camelCase strings. The API is also listed at `/swagger`.

| Method | Path | Purpose |
| --- | --- | --- |
| `GET` | `/api/v1/devices/{deviceId}/commands/next` | The robot asks for its next command: `200` with the command or `204` when nothing is waiting. It also counts as the robot's heartbeat. Add `?capabilities=control` if the robot understands Resume and Stop |
| `POST` | `/api/v1/devices/{deviceId}/status` | The robot reports how a command is going |
| `GET` | `/healthz` | Health check for Docker and Dokploy |

Example command from `commands/next`:

```json
{
  "id": "0b0d8c52-6c19-4f6b-8d52-3c1f1f0f9a11",
  "type": "emotion",
  "emotion": "sad",
  "action": null,
  "createdAt": "2026-12-08T09:30:00+00:00",
  "expiresAt": "2026-12-08T09:31:00+00:00",
  "status": "pending"
}
```

The emotions are `happy`, `sad`, `stressed`, `angry`, `tired` and `bored`. A robot that only reads `id` and `emotion` keeps working.

Example status report:

```json
{ "commandId": "0b0d8c52-6c19-4f6b-8d52-3c1f1f0f9a11", "status": "running" }
```

| Result of the status call | Meaning |
| --- | --- |
| `204` | Recorded |
| `404` | Unknown command id, for example an older command that a newer one replaced |
| `400` | Status not allowed (for a control command only `accepted`, `running`, `completed`, and never backwards) |
| `409` | The control command expired, so the report is ignored |

Rules to know:

- **One command at a time.** A new feeling replaces one that has not been picked up yet. A feeling expires after 60 s, Resume and Stop after 30 s.
- **At least once.** A command stays `pending` until the robot reports on it, so the robot remembers the last `id` it handled and ignores repeats.
- **Reports:** the ESIR firmware reports `running` as soon as it shows a reaction and `completed` when the reaction ends.

The written contract, with the JSON for Resume and Stop, is in [docs/api.md](docs/api.md).

---

## Configuration

Settings come from `appsettings.json`, `appsettings.Development.json` (local), user secrets (local) or environment variables (Docker and Dokploy). Never commit real secrets. In environment variables, `:` becomes `__`.

| Setting | Environment variable | Purpose |
| --- | --- | --- |
| `Devices:0:Id` | `Devices__0__Id` (Compose: `ESIR_DEVICE_ID`, default `esir-01`) | The robot that may connect |
| `Devices:0:Key` | `Devices__0__Key` (Compose: `ESIR_DEVICE_KEY`) | Secret the robot sends in the `X-Device-Key` header. Requests are rejected while it is empty |
| `Site:ControlPassword` | `Site__ControlPassword` (Compose: `ESIR_CONTROL_PASSWORD`) | Unlocks Resume and Stop on `/relax`. Empty or missing keeps the controls locked. Never commit it |
| `ConnectionStrings:Default` | `ConnectionStrings__Default` (Compose: built from `POSTGRES_PASSWORD`) | PostgreSQL connection. The app does not start without it |

Three values are fixed in `Services/RobotStore.cs`: the robot counts as offline after 15 s without a poll, a feeling expires after 60 s, and Resume and Stop expire after 30 s.

---

## Accounts and login

### Accounts and passwords (backend)

User accounts use ASP.NET Core Identity and live in the same PostgreSQL database as the robots (`EsirDbContext`, migration `AddIdentity`, tables `AspNetUsers` and others).

- **Hashing:** passwords are hashed by Identity's built-in `PasswordHasher` (PBKDF2 with a random salt for each user). Only the hash is stored (`AspNetUsers.PasswordHash`). The password is never stored, logged or returned.
- **Rules:** at least 8 characters, with a lowercase letter and a digit. Email addresses must be unique: Identity checks it, and a unique database index (`EmailIndex`) enforces it, ignoring upper and lower case.
- **Database:** the connection string stays in `ConnectionStrings:Default` (user secrets locally, an environment variable in Docker). Migrations run at startup, so back up the database volume before the first deploy of this version.
- **No caching:** accounts are read and written directly in the database. A cache would add nothing at this size, and passwords, hashes and credentials must never be cached.
- **Tests:** tests for hashing and verification are part of Issue #45, but the test project comes with Issue #32. They are still to be written.

### Log in, create account and log out (Issue #52)

| Page | Address | Notes |
| --- | --- | --- |
| Log in | `/account/login` | Optional `?returnUrl=/relax`. Only addresses on this site are accepted. |
| Create account | `/account/register` | Email and password, with a confirmation field. |
| Change password | `/account/change-password` | Only for logged-in people. Others are sent to the login page. |
| Log out | `POST /account/logout` | A form button in the header, protected by an anti-forgery token. |
| Access denied | `/account/access-denied` | Where Identity sends a logged-in person who may not open a page. |

- **Cookie login:** Identity's own login cookie (`.ESIR.Auth`): HttpOnly, SameSite Lax, valid for 8 hours of activity. In development the Secure flag follows the request, so it works on `http://localhost`. Anywhere else the cookie is always Secure, so the site must be reached over HTTPS (Cloudflare provides this in production). The cookie is checked against the account's security stamp every minute, so a password change ends other logins.
- **Why static pages:** a cookie can only be set in a normal HTTP response, so the login, register and change-password pages are ordinary form posts (not interactive Blazor). Anti-forgery protection covers every form.
- **Wrong login:** always the same message, whether the email is unknown or the password is wrong. Five wrong passwords lock that account for five minutes.
- **No email confirmation:** the site cannot send email yet, so a new account is logged in straight away. Anyone can create an account, and there are no roles. Registering with a used email says so (this is hard to avoid on a sign-up form).
- **Logout:** removes the cookie in this browser. A copy of the cookie stays valid until it expires or the password is changed.
- **Display name:** asked for when creating an account (2 to 50 characters after trimming, no control characters, not unique). It is only a label: the email stays the login. The header reads it from a `display_name` claim in the login cookie, so people logged in before it existed see their email until they log in again. Accounts made earlier have no display name yet (My ESIR says "Not set yet"), and there is no way to change it yet. Migration `AddDisplayName` adds one nullable column, `AspNetUsers.DisplayName`.
- **Not included yet:** password reset by email and roles. The control password is described under [Robot control](#robot-control-issue-31).
- **Cookie keys:** ASP.NET Core Data Protection keeps its keys inside the container by default, so a redeploy may log everyone out. Storing them in the database would need another migration, so it is left as a follow-up.

To try it against a database of its own (never the project database), create an empty PostgreSQL database and point the app at it with a user secret or `ConnectionStrings__Default`. The app creates the tables when it starts.

---

## Robot control (Issue #31)

There is one shared ESIR project robot. The public `/relax` page has an **ESIR Robot Control** section under the emotion picker. The emotion part stays public; the control part only does **Resume** and **Stop** (there is no Pause).

Sending a command needs all three of these, and the server checks them on every command (hiding the buttons is not the protection):

1. A person logged in with an ESIR account (Identity). Visitors see "sign in to use the controls".
2. The control password from `Site__ControlPassword`. It is only compared on the server and is never sent to the browser.
3. A valid unlock. It belongs to that login in one open Relax page (not to the account as a whole), so the same account in a second browser or tab must enter the password again. It lasts 10 minutes and ends with **Lock controls**, closing or reloading the page, logging out, or changing the password (logout and password change end it in every open page of that account).

- **Not configured:** with the password missing or empty, nobody can unlock.
- **Wrong tries:** 5 wrong passwords lock that person for 5 minutes. There is deliberately no shared lockout, so one person can never block everyone else.
- **Stop first:** a waiting Stop replaces a waiting Resume. Resume is refused while a Stop has not yet been taken by the robot. A command that the robot does not pick up within 30 seconds expires.
- **Stop holds feelings:** once the robot reports that it accepted a Stop, the server does not hand out feelings until the robot accepts a Resume. A feeling that was waiting when the Stop was queued or accepted is dropped. If the Stop expires without being accepted, nothing is held. With no Stop, feelings work exactly as before.
- **Honest status:** the page only says what the robot has reported: queued, received (not yet reported as done), now running, or completed, and "Command expired" if it was not picked up. "Received" is not proof that the robot has finished or moved. The page never says the robot has stopped or resumed.
- **Old robot software:** Resume and Stop are only sent to a robot that announces `capabilities=control` (see `docs/api.md`). The current firmware does not, so it never gets them. The page then says that the robot software does not support the controls yet.
- **Setup:** locally, set `Site:ControlPassword` with User Secrets (`dotnet user-secrets set "Site:ControlPassword" "<password>" --project src/ESIR.Web`). With Docker Compose or Dokploy, set `ESIR_CONTROL_PASSWORD` (in `.env` or the Dokploy environment); `compose.yaml` maps it to `Site__ControlPassword`. Never put the password in a tracked file.
- **Why shared:** this is a demonstration that the website can control the one team robot. There is no user-to-robot ownership or pairing yet. When that exists, Robot Control is planned to move to My ESIR. The `RobotControl` component and `RobotControlService` do not depend on the Relax page, so the move is small.
- **Limits:** the unlock state and the "stopped" memory are kept in the web server's memory. A restart locks everyone and forgets "stopped", so after a restart of the server or the robot the server's idea can differ from the real robot. A Resume accepted by the robot clears it. An already-open Blazor page keeps the sign-in it started with, so it is not the same as full Identity session revalidation: logout and password change end the unlock, but other changes to an account (for example deleting it or a security-stamp change elsewhere) are not noticed by an open page until it is closed or reloaded. Nothing has been tried on a physical robot; the tests use a simulated robot.

Details for the robot team are in `docs/api.md`.

---

## Firmware reference

### Settings

All timings and tuning values live in `firmware/include/config.h`.

| Group | Examples |
| --- | --- |
| Touch | `HOLD_MS` (a hold is 1 s), `RELEASE_DEBOUNCE_MS`, `MIN_TAP_MS` |
| Reactions | `PET_MS`, `HAPPY_MS`, `SAD_FACE_MS`, `TIRED_FACE_MS`, `BORED_MS`, `DIZZY_MS`, `COMPLIMENT_MS` |
| Breathing | `BREATHE_IN_MS`, `BREATHE_HOLD_MS`, `BREATHE_OUT_MS`, `BREATHE_CYCLES` (2 for demos, 5 for normal use) |
| Anger countdown | `ANGER_COUNT`, `ANGER_STEP_MS`, `ANGER_INTRO_MS` |
| Sleep | `SLEEP_AFTER_MS` (60 s for demos), `SLEEP_Z_STEP_MS`, `WAKE_MS` |
| Motion | `PICKUP_DEV_G`, `PICKUP_SAMPLES`, `SHAKE_DEV_G`, `SHAKE_SCORE`, `TOUCH_BUMP_MS` |
| LEDs | `LED_BRIGHTNESS` (kept low for the eyes) |
| Network | `POLL_EVERY_MS` (1 s), `HTTP_TIMEOUT_MS` (2 s), `BODY_WAIT_MS` (8 s), `WIFI_RETRY_MS` (30 s) |

### Tuning movement

The accelerometer reads in g (1.0 g is gravity). To tune pick-up and shake on your own robot, set `MOTION_DEBUG = true` in `config.h`. The Serial Monitor then prints `motion peak:` values, the largest movement of each 100 ms. In our tests a pad tap stayed below about 0.3, a gentle lift was 0.25 to 0.5 for about a second, and a firm shake went above 1. Set `MOTION_DEBUG` back to `false` when you are done.

### Libraries

PlatformIO installs these from `platformio.ini`: `Arduino_MKRIoTCarrier`, `WiFiNINA`, `ArduinoHttpClient` and `ArduinoJson`.

---

## Deployment

The site runs on Dokploy as a **Docker Compose** service (not as a plain Application) that deploys `compose.yaml` from the `develop` branch. Cloudflare serves HTTPS and forwards requests to Traefik, which routes them to `esir-web` on port 8080. Check `https://esir.mercantec.tech/healthz` after a deployment.

```mermaid
flowchart LR
    I["Internet"] --> CF["Cloudflare"] --> T["Traefik"] --> W["esir-web<br/>port 8080"] --> D[("PostgreSQL<br/>volume")]
```

Set these in the environment of the Compose service in Dokploy:

| Variable | Purpose |
| --- | --- |
| `ESIR_HOST` | Host name for Traefik, `esir.mercantec.tech` |
| `POSTGRES_PASSWORD` | Database password |
| `ESIR_DEVICE_KEY` | Key for the robot. Device requests are rejected while it is empty |
| `ESIR_DEVICE_ID` | Optional, defaults to `esir-01` |
| `ESIR_CONTROL_PASSWORD` | Optional. Unlocks Resume and Stop. Leave empty to keep the controls switched off |

Lessons learned:

- **Use only letters, digits, `-` and `_` in `POSTGRES_PASSWORD`.** A colon or similar character is not handled correctly by the deployment tooling.
- **`POSTGRES_PASSWORD` only applies when the database volume is first created.** If you change it later, the app can no longer log in. In the terminal of the **db** container run `psql -U esir -d esir -c "ALTER USER esir WITH PASSWORD '$POSTGRES_PASSWORD';"` and deploy again.
- **A separate Application with the same name will not see these variables.** Environment variables belong to the service that runs the stack.
- Keep a single replica, because the command queue is in memory.

---

## Roadmap

**Done in V1:** touch pads, face animations, breathing, anger countdown, supportive messages and compliments, sleep and wake, pick-up and shake, the website with feelings and status, accounts and login, Resume/Stop controls on the server, Docker deployment on Dokploy.

**Not done yet:**

- Firmware support for Resume and Stop (the server side exists, the robot does not send `capabilities=control` yet)
- Reactions to tilting (eyes that follow)
- Supportive messages stored in the database, with different messages per feeling (today they come from lists in the firmware)
- Showing what the robot is doing right now on the website
- Breathing on the website in sync with the robot (today the two run separately)
- A robot simulator for testing without hardware
- HTTPS for the robot
- Several robots: per-device state and keys, pairing with a code shown on the robot, and a "lobby" with a PIN so classmates can join with their own boards
- Later versions: refined gestures, a movable body, voice replies

---

## Way of working and team

- Tasks are GitHub Issues, tracked on the GitHub Project board.
- One branch per issue, for example `12-command-service`.
- Pull requests reference their issue (`Closes #12`) and get one review before merging.
- Day-to-day communication happens in Microsoft Teams.

**Team:** Patricia, Victoria, Yuliia

ESIR Robotics – student project at Mercantec, 2026.
