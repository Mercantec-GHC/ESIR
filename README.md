# ESIR – Emotional Supportive Interactive Robot

ESIR is a small desk companion for students. You interact with it by touching it, and it answers with an animated face, LED light and short supportive messages. A companion website lets you pick how you feel, and ESIR responds on the robot and on the screen, for example with a guided breathing exercise, a countdown for anger, or a cheerful message.

ESIR is a companion, not a therapist or an emergency service. It does not record conversations, and it stores no emotion history. The website only stores the account details of people who sign up.

> **Status:** V1 (core) is working end to end: robot, website, API and deployment. Student project, November–December 2026. See [Not done yet](#not-done-yet) for what is still planned.

---

## Contents

- [Features](#features)
- [Tech stack](#tech-stack)
- [How it works](#how-it-works)
- [Repository structure](#repository-structure)
- [Getting started](#getting-started)
- [Configuration](#configuration)
- [Robot control](#robot-control-issue-31)
- [Robot API](#robot-api)
- [Firmware](#firmware)
- [Deployment](#deployment)
- [Not done yet](#not-done-yet)
- [Way of working](#way-of-working)
- [Team](#team)

---

## Features

### On the robot

Five touch pads. A tap is a short touch; a hold is a touch of one second or more.

| Pad | Name | What it does |
| --- | --- | --- |
| 1 | **Pet** | Tap: happy face and "Hehe!" for 2 seconds. Hold: hearts for 3 seconds |
| 2 | **Breathe** | Guided breathing: a 3-2-1 countdown, then breathe in, hold, breathe out, rest. The LEDs count down the time left and the mouth grows and shrinks |
| 3 | **Cheer me up** | A random supportive message on a card with a heart |
| 4 | Not used yet | Reserved for a future feature |
| 5 | **Stop** | Cancels whatever the robot is doing and goes back to idle. It is the only pad that works during an exercise |

Other behaviour:

- While idle the robot blinks every few seconds.
- During breathing and the anger countdown, every pad except Stop is ignored, and feelings sent from the website are ignored too.
- The robot keeps working without Wi-Fi. Touch never depends on the network.

### Feelings from the website

When someone picks a feeling on the website, the robot does more than pull a face:

| Feeling | What the robot does |
| --- | --- |
| **Happy** | Happy face with the caption "Yuubbiii!!!" and a rainbow of LEDs for 5 seconds |
| **Sad** | Sad face for 2.5 seconds ("I see you"), then a random cheerful message for 6 seconds |
| **Stressed** | Starts the guided breathing exercise |
| **Angry** | A short introduction card, then a slow countdown from 10 to 1 while the LEDs fade from red to blue, then a calm face with "Feel better?" |
| **Tired** | Sleepy face while amber LEDs slowly dim, then the card "It's okay to take 5 min break" |
| **Bored** | Silly face (a wink and a tongue) with sparkling LEDs for 7 seconds |

### On the website

- Pick one of six feelings: happy, sad, stressed, angry, tired, bored. ESIR answers on screen with its face and a short sentence.
- See whether the robot is online and how the last feeling is going: waiting for ESIR, got it, responding, done, or did not answer.
- Resume and Stop the shared ESIR robot from the "ESIR Robot Control" section on `/relax`. This needs a login and a control password (see [Robot control](#robot-control-issue-31)).
- A Relax page with a breathing animation and two short exercises (5-4-3-2-1 and letting go of tension). These run on the website only.
- Create an account, log in, change your password and see your profile (My ESIR).
- Public pages about ESIR, the team and the progress of the project.

| Page | Address |
| --- | --- |
| About ESIR | `/` |
| Relax (feelings and exercises) | `/relax` |
| Progress | `/progress` |
| Team | `/team` |
| My ESIR (needs login) | `/my-esir` |
| API documentation (Swagger) | `/swagger` |

## Tech stack

| Part | Technology |
| --- | --- |
| Website | Blazor Server (interactive server render mode) |
| Backend | ASP.NET Core on .NET 10, MVC controllers for the robot API |
| Accounts | ASP.NET Core Identity with PostgreSQL (Entity Framework Core and Npgsql) |
| Robot hardware | Arduino MKR WiFi 1010 + Arduino Opla (MKR IoT Carrier) |
| Firmware | Arduino C++ with PlatformIO |
| Robot and server | HTTP + JSON, the robot polls the server |
| Body | 3D-printed shell (CAD) |
| Hosting | Docker Compose on Dokploy behind Cloudflare and Traefik |
| Planning | GitHub Projects and Issues |

## How it works

```
 Browser ──SignalR──> ASP.NET Core ──> RobotStore (in memory) <── polls ── Arduino robot
                           │
                           └──> PostgreSQL (user accounts only)
```

1. Someone picks a feeling on the website. The Blazor page calls `RobotStore` directly (there is no separate request for this) and the feeling becomes the robot's pending command.
2. The server never contacts the robot. The robot **asks** for its next command once per second (`GET .../commands/next`). The robot sits behind a router, so the server could not reach it anyway.
3. When a command arrives, the robot shows the reaction at once. Then it reports `running`, and when the reaction really ends it reports `completed`.
4. The website shows the status of the last command and whether the robot is online. The robot counts as online if it asked for a command in the last 15 seconds.

Things to know:

- **One command at a time.** A new feeling replaces one that has not been picked up yet. A command that nobody picks up expires after 60 seconds. Resume and Stop have their own slot and expire after 30 seconds.
- **In memory.** Commands, robot status, the robot-control unlock and the "stopped" state are kept in memory and are lost when the app restarts. Only user accounts are stored in the database. Keep a single replica of the app.
- **The robot never freezes on the network.** The firmware sends a request and keeps working (touch, animations, blinking) while it waits for the answer. A slow or broken connection cannot make the robot deaf to touch.

## Repository structure

```
src/ESIR.Web/            Blazor Server app, robot API, Identity, EF Core migrations
  Api/                   robot API (controllers and the device key filter)
  Components/            pages, shared components and the account pages
  Services/RobotStore.cs the in-memory command and status service
  Data/                  database context, entities and migrations
test/ESIR.Web.Tests/     xUnit tests (with a simulated robot)
firmware/                PlatformIO project for the Arduino MKR WiFi 1010 + Opla
  src/                   main.cpp, faces, lights, touch, net and messages
  include/               config.h (settings) and the secrets file (git-ignored)
test/                    empty for now, the test project is planned
docs/                    project pitch
compose.yaml             production stack: web app + PostgreSQL (used by Dokploy)
compose.override.yaml    local additions: port 5080 and a development device key
Dockerfile               container image of the web app
.env.example             variables to copy into .env
README.md
```

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Visual Studio 2026 or VS Code with the C# Dev Kit
- [Docker](https://www.docker.com/) (the website needs a PostgreSQL database)
- For the firmware: VS Code with the [PlatformIO](https://platformio.org/) extension

### Run the whole stack with Docker (easiest)

```bash
git clone https://github.com/Mercantec-GHC/ESIR.git
cd ESIR
cp .env.example .env        # then edit .env and set your own values
docker compose up --build
```

Open `http://localhost:5080`. Docker starts the database and the app, creates the tables and publishes port 5080 for the robot.

In `.env`:

| Variable | Purpose |
| --- | --- |
| `POSTGRES_PASSWORD` | Password of the database. Required. Use only letters, digits, `-` and `_` |
| `ESIR_DEVICE_KEY` | The key the robot must send. Without it the local default `dev-key-change-me` is used |

### Run the website from Visual Studio or `dotnet run`

The app refuses to start without a database connection. Start only the database in Docker, then give the app its connection string with a user secret:

```bash
docker compose up -d db
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5433;Database=esir;Username=esir;Password=<POSTGRES_PASSWORD from .env>" --project src/ESIR.Web
dotnet run --project src/ESIR.Web
```

The app listens on `http://0.0.0.0:5080` and uses the device key `dev-key-change-me` from `appsettings.Development.json`. Migrations run at startup.

### Try the robot API without the robot

```bash
curl -i -H "X-Device-Key: dev-key-change-me" http://localhost:5080/api/v1/devices/esir-01/commands/next
```

`204 No Content` means nothing is waiting. Pick a feeling on `/relax`, run the command again and you get `200` with the command. Use your own key if you set `ESIR_DEVICE_KEY`.

### Connect the real robot

See [Firmware](#firmware). For a robot on your local computer, the Windows firewall must allow incoming connections on port 5080, and the robot and the computer must be on the same network.

### Tests

The tests are in `test/ESIR.Web.Tests/` (xUnit). Run them with `dotnet test ESIR.slnx`. They use a simulated robot, with no network and no database, so nothing is sent to hardware.

## Configuration

Settings come from `appsettings.json`, `appsettings.Development.json` (local), user secrets (local) or environment variables (Docker and Dokploy). Never commit real secrets. In environment variables, `:` becomes `__`.

| Setting | Environment variable | Purpose |
| --- | --- | --- |
| `Devices:0:Id` | `Devices__0__Id` (Compose: `ESIR_DEVICE_ID`, default `esir-01`) | The robot that may connect |
| `Devices:0:Key` | `Devices__0__Key` (Compose: `ESIR_DEVICE_KEY`) | Secret the robot sends in the `X-Device-Key` header. Requests are rejected while it is empty |
| `Site:ControlPassword` | `Site__ControlPassword` (Compose: `ESIR_CONTROL_PASSWORD`) | Unlocks Resume and Stop on `/relax`. Empty or missing keeps the controls locked. Never commit it |
| `ConnectionStrings:Default` | `ConnectionStrings__Default` (Compose: built from `POSTGRES_PASSWORD`) | PostgreSQL connection. The app does not start without it |

Two values are fixed in `Services/RobotStore.cs`: the robot counts as offline after 15 seconds without a poll, a feeling expires after 60 seconds, and Resume and Stop expire after 30 seconds.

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

## Robot API

All robot calls need the header `X-Device-Key`. An unknown device id gives `404`, a missing or wrong key gives `401`. JSON uses camelCase and enum values are camelCase strings. The robot API is also listed at `/swagger`.

| Method | Path | Purpose |
| --- | --- | --- |
| `GET` | `/api/v1/devices/{deviceId}/commands/next` | The robot asks for its next command: `200` with the command or `204` when nothing is waiting. It also counts as the robot's heartbeat |
| `POST` | `/api/v1/devices/{deviceId}/status` | The robot reports how a command is going: `204` when accepted, `404` if the command id is not the current one |
| `GET` | `/healthz` | Health check for Docker and Dokploy |

Example command from `commands/next`:

```json
{
  "id": "0b0d8c52-6c19-4f6b-8d52-3c1f1f0f9a11",
  "emotion": "sad",
  "createdAt": "2026-12-08T09:30:00+00:00",
  "expiresAt": "2026-12-08T09:31:00+00:00",
  "status": "pending"
}
```

The emotions are `happy`, `sad`, `stressed`, `angry`, `tired` and `bored`.

Example status report:

```json
{ "commandId": "0b0d8c52-6c19-4f6b-8d52-3c1f1f0f9a11", "status": "running" }
```

The robot reports `running` as soon as it shows a reaction and `completed` when the reaction ends. A command stays `pending` on the server until the robot reports on it, so the robot remembers the id of the last command it handled and ignores repeats. The newest command always replaces an older one that is still pending, so a report for an old command gets `404`. That is expected.

Resume and Stop are added in a backward-compatible way. The written contract, with the JSON for both, is in [docs/api.md](docs/api.md).

## Firmware

The firmware lives in `firmware/` and is built with PlatformIO.

### Setup

1. Copy `firmware/include/arduino_secrets.example.h` to `firmware/include/arduino_secrets.h` and fill in your values. The file is git-ignored.
2. Connect the MKR WiFi 1010 with USB.
3. Build and upload from VS Code (PlatformIO: Upload) or run:

```bash
cd firmware
pio run --target upload
pio device monitor
```

The values in `arduino_secrets.h`:

| Value | Local server | Deployed server |
| --- | --- | --- |
| `SECRET_SERVER_HOST` | LAN IP of your computer | `esir.mercantec.tech` |
| `SECRET_SERVER_PORT` | `5080` | `80` |
| `SECRET_DEVICE_ID` | `esir-01` | `esir-01` |
| `SECRET_DEVICE_KEY` | same as `ESIR_DEVICE_KEY` of the server | same as `ESIR_DEVICE_KEY` of the server |
| `SECRET_WIFI_SSID` and `SECRET_WIFI_PASS` | a network the board can join | a network the board can join |

Good to know:

- The MKR WiFi 1010 cannot join WPA2-Enterprise networks (typical for schools). Use a phone hotspot or a home network.
- The robot talks plain HTTP, so the device key travels unencrypted. HTTPS for the robot is a possible later improvement.
- Without Wi-Fi the robot retries every 30 seconds and touch keeps working.

### Settings

All timings and tuning values are in `firmware/include/config.h`, for example how long each reaction lasts, the breathing timings, the LED brightness and how often the robot polls (once per second). `BREATHE_CYCLES` is 2 for demos and testing; set it to 5 for normal use.

### Source files

| File | Purpose |
| --- | --- |
| `main.cpp` | Modes (idle, reaction, breathing, counting), pad behaviour, reactions to website feelings |
| `faces.cpp` | Drawing the faces, captions, countdown numbers and message cards |
| `lights.cpp` | LED colours and effects (sparkle, rainbow, fade, breathing bar, red to blue) |
| `touch.cpp` | Reads the five pads and turns them into taps and holds, with debouncing |
| `net.cpp` | Wi-Fi, polling and status reports, without waiting for the network |
| `messages.cpp` | The list of supportive messages, picked at random without repeating the last one |

## Deployment

The site runs on Dokploy as a **Docker Compose** service (not as a plain Application) that deploys `compose.yaml` from the `develop` branch. Cloudflare serves HTTPS and forwards requests to Traefik, which routes them to `esir-web` on port 8080. Check `https://esir.mercantec.tech/healthz` after a deployment.

Set these in the environment of the Compose service in Dokploy:

| Variable | Purpose |
| --- | --- |
| `ESIR_HOST` | Host name for Traefik, `esir.mercantec.tech` |
| `POSTGRES_PASSWORD` | Database password |
| `ESIR_DEVICE_KEY` | Key for the robot. Device requests are rejected while it is empty |
| `ESIR_DEVICE_ID` | Optional, defaults to `esir-01` |

Lessons learned:

- **Use only letters, digits, `-` and `_` in `POSTGRES_PASSWORD`.** A colon or similar character is not handled correctly by the deployment tooling.
- **`POSTGRES_PASSWORD` only applies when the database volume is first created.** If you change it later, the app can no longer log in. In the terminal of the **db** container run `psql -U esir -d esir -c "ALTER USER esir WITH PASSWORD '$POSTGRES_PASSWORD';"` and deploy again.
- **A separate Application with the same name will not see these variables.** Environment variables belong to the service that runs the stack.
- Keep a single replica, because the command queue is in memory.

Running locally with Docker Compose is described in [Getting started](#getting-started).

## Not done yet

Planned, but not built:

- Reactions to tilting, shaking and picking up the robot, and falling asleep after a while without touch
- A fourth pad function
- Supportive messages stored in the database, with different messages per feeling (today they come from a list in the firmware)
- Showing what the robot is doing right now on the website
- Breathing on the website in sync with the robot (today the two run separately)
- A robot simulator
- HTTPS for the robot
- Later versions: refined gestures, a movable body and voice replies

## Way of working

- Tasks are GitHub Issues, tracked on the GitHub Project board.
- One branch per issue, for example `12-command-service`.
- Pull requests reference their issue (`Closes #12`) and get one review before merging.
- Day-to-day communication happens in Microsoft Teams.

## Team

- Patricia
- Victoria
- Yuliia

ESIR Robotics – student project at Mercantec, 2026.
