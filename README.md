# Haotični Kupidon (Chaotic Cupid) — SNUS Kolokvijum 2

A PubSub matchmaking app: a "cupid" background service sends one love letter per minute to every
registered player, choosing the match by score (city, age, and a cryptographic random factor).
Built with **ASP.NET Core + SignalR** (cross-platform; runs on macOS).

The assignment text lives in [`docs/SPEC.md`](docs/SPEC.md) (original PDF beside it).

## Layout

```
src/
  Shared/   class library — DTOs + the two spec interfaces (IPersonService, ICupidService)
  Server/   ASP.NET Core host — SignalR hub + matching + the per-minute background cupid
  Client/   console app — one process per player
```

## Prerequisites

.NET 8 SDK:

```bash
brew install --cask dotnet-sdk@8
dotnet --version   # 8.x
```

## Build

```bash
dotnet build ChaoticCupid.sln
```

## Run

1. **Server** (terminal 1):

   ```bash
   dotnet run --project src/Server
   ```

   Listens on `http://localhost:5215`, hub at `/cupid`.

2. **Clients** (one terminal per player):

   ```bash
   dotnet run --project src/Client
   ```

   Each prompts for username / city / age / phone (validated), then connects.

### Commands (client)

| Input               | Effect                                                            |
| ------------------- | ----------------------------------------------------------------- |
| `confirm` (or ⏎)    | Acknowledge the last letter — required before receiving the next. |
| `/block <username>` | Stop receiving letters "from" that user.                          |
| `/quit`             | Disconnect and exit.                                              |

## Demo tip

A real minute is slow to demo. Lower the cupid interval via config or env var:

```bash
Cupid__IntervalSeconds=10 dotnet run --project src/Server
```

(or edit `src/Server/appsettings.json` → `Cupid:IntervalSeconds`). Register two players in the
**same city** with **ages within ±2** to make a high-scoring match likely.

## Tests

```bash
dotnet test ChaoticCupid.sln
```

`tests/ChaoticCupid.Tests` contains:

- **End-to-end tests** — a real in-memory server (`WebApplicationFactory<Program>`) with real
  SignalR clients over the test transport. The cupid is triggered deterministically per round (no
  timing flakiness). They cover: matching + never-from-self, single-person-gets-nothing, the
  receipt lock, `/block` (blocked user never reappears as sender), the phone-hidden invariant for
  the "not interested" tagline (asserted over 50 rounds), and registration validation.
- **Unit tests** — the deterministic `BaseScore` rules and the crypto RNG range.

## Spec mapping & design notes

- **Two interfaces** (spec): `IPersonService` (register / confirm / block) and `ICupidService`
  (the send-round) in `src/Shared/Contracts`.
- **`InitSinglePerson`** — exposed as a SignalR hub method; validates empty / non-numeric /
  negative input on both client and server.
- **Per-minute cupid** — `CupidBackgroundService` (`PeriodicTimer`) → `CupidService`.
- **Scoring** — same city `+30`, age within ±2 `+20`, crypto random `0..100`; highest score wins;
  a player never matches themselves and never matches users they've blocked.
- **Receipt lock** — a player is marked `AwaitingConfirmation` on send and skipped until they
  `confirm`.
- **Caller identity** — `ConfirmReceipt` / `BlockUser` derive the acting user from the SignalR
  `Context.ConnectionId` (the client never supplies its own username on the wire).
- **`RNGCryptoServiceProvider`** — the spec mandates this exact class. It is obsolete on .NET 8
  (`SYSLIB0023`) but still functions cross-platform (verified on macOS/.NET 8), so it is used
  directly in `CryptoRandom` (with the obsolete warning suppressed locally and unbiased rejection
  sampling) to comply with the spec literally.
