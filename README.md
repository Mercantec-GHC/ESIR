# ESIR – Emotional Supportive Interactive Robot

ESIR is a small desk companion for students. You interact with it by touching, tilting, shaking or picking it up, and it answers with an animated face and LED light. A companion website lets you pick how you feel, and ESIR responds on the robot and on the screen, for example with a guided breathing exercise or cheering messages with hearts.

ESIR is a companion, not a therapist or an emergency service. It does not record conversations, and it stores no personal data or emotion history.

> **Status:** in development (student project, November–December 2026). Features below are planned unless marked as done.

---

## Contents

- [Features](#features)
- [Tech stack](#tech-stack)
- [How it works](#how-it-works)
- [Repository structure](#repository-structure)
- [Getting started](#getting-started)
- [Configuration](#configuration)
- [Robot API](#robot-api)
- [Firmware](#firmware)
- [Deployment](#deployment)
- [Way of working](#way-of-working)
- [Team](#team)

---

## Features

**On the robot**

- Animated face on the round display and RGB LED patterns
- Five touch pads as shortcuts: **Pet**, **Breathe**, **Pause / Resume**, **Cheer me up**, **Stop**
- Reactions to tilt (eyes follow), a gentle shake (dizzy) and being picked up (surprised)
- Falls asleep after a few minutes without interaction and wakes on touch or motion
- Keeps working without Wi-Fi; Stop always works

**On the website**

- Pick one of six emotions: happy, sad, stressed, angry, tired, bored
- ESIR responds on both the robot and the website:

| Emotion | Robot | Website |
| --- | --- | --- |
| Happy | Smile and celebration | Cheering message and hearts |
| Sad | Gentle eyes and a heart | Reassuring message and hearts |
| Stressed | Breathing cue with pulsing LEDs | Guided breathing animation in sync with the robot |
| Angry | Calm face and slow lights | Acknowledges the feeling and offers a pause |
| Tired | Sleepy eyes and soft light | Suggests a short break with a timer |
| Bored | Curious eyes and playful lights | Suggests a simple activity |

- Live robot status: online or offline, current activity, last interaction
- Pause, Resume and Stop controls
- Public company pages: about ESIR, team and progress

## Tech stack

| Part | Technology |
| --- | --- |
| Website (frontend) | Blazor Server (Interactive Server render mode) |
| Backend | ASP.NET Core on .NET 10, Minimal API for the robot endpoints |
| Robot hardware | Arduino MKR WiFi 1010 + Arduino Opla (MKR IoT Carrier) |
| Firmware | Arduino C++ with PlatformIO |
| Robot ↔ server | HTTPS + JSON, the robot polls the server |
| Body | 3D-printed shell (CAD) |
| Hosting | Docker Compose on Dokploy behind Cloudflare and Traefik |
| Planning | GitHub Projects and Issues |

## How it works

```
 Browser  ──SignalR──>  ASP.NET Core (Blazor Server + Minimal API)  <──HTTPS polling──  Arduino robot
                              │
                     in-memory services:
                     command queue, robot status
```

1. A user picks an emotion on the website. The Blazor page calls a C# service, which queues a command for the robot.
2. The robot asks the server for its next command about once per second.
3. The robot runs the matching reaction and reports its status back (received, running, completed, breathing phase).
4. The website updates live and shows only what the robot has confirmed.

There is no database in the first version: commands and robot status live in memory and nothing personal is stored.

## Repository structure

Planned layout (folders are added as the project grows):

```
src/ESIR.Web/            Blazor Server app + robot API (Minimal API)
tests/Esir.Tests/        xUnit tests
tools/RobotSimulator/    console app that behaves like the robot, for testing without hardware
firmware/                PlatformIO project for the Arduino MKR WiFi 1010 + Opla
cad/                     3D models and print files for the robot body
docs/                    pitch, API contract, decisions, test checklist
Dockerfile               container image (planned)
README.md
```

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Visual Studio 2026 or VS Code with the C# Dev Kit
- For the firmware: VS Code with the [PlatformIO](https://platformio.org/) extension
- Optional: [Docker](https://www.docker.com/) to build and run the container locally

### Run the website locally

```bash
git clone https://github.com/Mercantec-GHC/ESIR.git
cd ESIR
dotnet run --project src/ESIR.Web
```

Then open the URL shown in the terminal (for example `https://localhost:5001`).

### Run the tests

```bash
dotnet test
```

### Test without the robot

Start the simulator in a second terminal. It polls the local server and acts like the robot:

```bash
dotnet run --project tools/RobotSimulator
```

## Configuration

Settings come from `appsettings.json`, `appsettings.Development.json` (local) or environment variables (Docker and Dokploy). Never commit real secrets.

| Setting | Environment variable | Example | Purpose |
| --- | --- | --- | --- |
| Device ID | `Devices__0__Id` | `esir-01` | The robot that may connect |
| Device key | `Devices__0__Key` | random 32-character secret | The robot sends this in the `X-Device-Key` header |
| Control password | `Site__ControlPassword` | team password | Protects the control page |
| Command lifetime | `Commands__TtlSec` | `30` | Seconds before an unanswered command expires |
| Offline after | `Robot__OfflineAfterSec` | `5` | Seconds without a poll before the robot shows as offline |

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
- **Not included yet:** password reset by email, roles, and protection of the control page (Issues #31 and #32).
- **Cookie keys:** ASP.NET Core Data Protection keeps its keys inside the container by default, so a redeploy may log everyone out. Storing them in the database would need another migration, so it is left as a follow-up.

To try it against a database of its own (never the project database), create an empty PostgreSQL database and point the app at it with a user secret or `ConnectionStrings__Default`. The app creates the tables when it starts.

## Robot API

All robot calls need the header `X-Device-Key`. JSON uses camelCase; enum values are lowercase strings.

| Method | Path | Purpose |
| --- | --- | --- |
| `GET` | `/api/v1/devices/{deviceId}/commands/next` | The robot gets its next command (`200`) or nothing (`204`) |
| `POST` | `/api/v1/devices/{deviceId}/status` | The robot reports its state and acknowledges commands |
| `GET` | `/healthz` | Health check for Docker and Dokploy |

Example command:

```json
{ "id": "c-8f2a41", "type": "emotion", "emotion": "stressed" }
```

The full contract is in `docs/api.md` (planned).

## Firmware

The firmware lives in `firmware/` and is built with PlatformIO.

1. Copy `firmware/include/secrets.example.h` to `firmware/include/secrets.h` and fill in Wi-Fi name, password, server address, device ID and device key. `secrets.h` is git-ignored.
2. Connect the MKR WiFi 1010 with USB.
3. Build and upload from VS Code (PlatformIO: Upload) or run:

```bash
cd firmware
pio run --target upload
pio device monitor
```

## Deployment

Dokploy deploys `./compose.yaml` from `develop` as a Docker Compose service. Set `ESIR_HOST=esir.mercantec.tech` in the Dokploy environment. Cloudflare serves HTTPS and forwards requests to Traefik, which routes them to `esir-web` on port 8080. Check `https://esir.mercantec.tech/healthz` after deployment.

Set `ESIR_DEVICE_KEY` in Dokploy when connecting the physical robot. Device requests are rejected while the key is empty. The device ID defaults to `esir-01` and can be set with `ESIR_DEVICE_ID`. Keep a single replica because Blazor Server and the robot command queue use in-memory state.

Run the container locally with Docker Compose. The local override publishes port 5080 and provides a development-only device key.

```bash
docker compose up --build
```

Open `http://localhost:5080`.

## Way of working

- Tasks are GitHub Issues, tracked on the GitHub Project board.
- One branch per issue, for example `12-command-service`.
- Pull requests reference their issue (`Closes #12`) and get one review before merging into `main`.
- Day-to-day communication happens in Microsoft Teams.

## Team

- Patricia
- Victoria
- Yuliia

ESIR Robotics – student project at Mercantec, 2026.
