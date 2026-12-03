# SA5 – Theme, Player, and Advanced Game-Integration Analysis

| Field | Value |
|---|---|
| Student | ESPINOCILLA, _FirstName_ – _StudentNumber_ |
| Game title | Patintero Pixel Adventure |
| Theme | Philippine Games and Sports |
| Platform / engine | Android (primary), Windows (editor/desktop) – Unity 6000.6.3f1, URP 2D |
| Build version | _e.g. 1.0.0-wk13_ |
| Repository / branch / commit | _URL_ / _branch_ / _commit ID_ |

> ✏️ Items in _italics_ are blanks you must fill in. Review every sentence and rewrite it in your own words: you must be able to defend it without notes.

## 1. Theme-to-Mechanics Justification

Patintero (also called *harang taga*) is a traditional Filipino street game. Taggers stand on lines drawn on the ground and may only move **along** their line. Runners try to cross every line and come back without being touched. The game turns those real rules into its mechanics, so the theme drives play instead of only decorating it.

| Real Patintero rule / culture | Game mechanic | Where in code |
|---|---|---|
| Taggers may only move along their own line | `Tagger` moves on one axis only, clamped to the line's ends (`min`/`max`) | `Assets/Scripts/Tagger.cs` |
| The centre-line tagger (*patotot*) patrols the middle lengthwise | A vertical tagger is spawned on `CenterLine` | `GameManager.SetupCourt()` |
| Runners cross all lines and come back | Score at the far end, then direction flips (`HeadingUp`) | `Core/PatinteroRun.cs` `UpdateRunner()` |
| A touched runner is out | Tag = lose a life, return to the start | `PatinteroRun.Tag()`, `GameManager.GetTagged()` |
| Timing and reading the tagger, not raw speed | Taggers react with a delay (`reactionTime`), so feints work; they speed up after each point | `Tagger.Update()`, `GameManager.UpdatePlaying()` |
| Played at night in the street or yard | Pixel-art yard court; "Did you know?" cultural tips on the menu | `Scenes/Game.unity`, `UI/GameUI.cs` `ThemeTips` |

**Theme-related player decisions:** when to wait and when to dash, which gap to use, and whether to fake one tagger out before crossing the centre line. Getting this wrong costs a life (a consequence), and the danger ring plus the "TAGGED!" message give immediate feedback.

## 2. Target Player and Intended Experience

- **Target player:** _confirm or change: Filipino students aged 10–20 who know Patintero from childhood or have never played it; casual mobile players on mid-range Android phones._
- **Context of play:** short sessions (1–3 minutes per run), one hand or two thumbs, often in noisy places (so sound is never the only feedback).
- **Intended experience:** the tension of the real street game: waiting for a gap, then a quick dash; nostalgia and cultural learning.
- **Stakeholders:** player, instructor/assessor, parents (younger players' data privacy), the developer (maintainability).

## 3. Core Gameplay Loop

```mermaid
flowchart LR
  A[Read tagger positions] --> B[Wait / feint]
  B --> C[Dash through a gap]
  C -->|crossed far line| D[+1 point, turn around, taggers faster]
  C -->|touched| E[-1 life, back to start]
  D --> A
  E -->|lives left| A
  E -->|no lives| F[Game over: result saved to profile]
  D -->|points = target| G[Win: result saved, personal best]
  F --> H[Retry / Menu]
  G --> H
```

## 4. Data Inventory

| # | Data item | Category | Source | Stored where | Sent anywhere? | Who can access | Retention / deletion |
|---|---|---|---|---|---|---|---|
| D1 | Nickname (`displayName`) | Player | Typed by player, validated | `patintero_save.json` (app-private storage) | No | Players on this device | Until profile deleted |
| D2 | Profile id (random GUID) | Player | Generated | save file | No | Game code only (never shown) | With profile |
| D3 | Games played, wins, best score, fastest win, last 10 runs | Gameplay | Generated at end of run | save file | No | Players on this device (leaderboard) | "Reset my scores" or delete profile |
| D4 | Settings (volume, text size, contrast, rings, colour-blind, difficulty, haptics, FPS) | Device/preferences | Player | save file | No | Game | Overwritten on change; deleted with app data |
| D5 | Device identifier (`SystemInfo.deviceUniqueIdentifier`) | Device | OS | **Not stored**: used in memory only as HMAC key material | No | Game code | Never persisted |
| D6 | HMAC signature of the save | Service/security | Generated | save file envelope | No | Game code | Rewritten on every save |
| D7 | Performance capture CSV (frame time, GC, memory) | Analytics (developer only, manual) | Developer starts it | `perf_*.csv` in app storage | No (copied manually by the developer) | Developer | Delete manually |
| D8 | Backup / corrupt copies of the save | Service | Save system | `.bak`, `.corrupt-*` files | No | Game / developer | Next save / manual |
| D9 | Error log (`error_log.txt`: time, error message, stack trace) | Diagnostics | `ErrorHandler` on any uncaught exception / error | app storage, capped 64 KB | No | Developer (for defect reports) | Oldest half trimmed automatically; deleted with app data |

**Not collected:** real name, email, password, location, contacts, advertising ID, analytics or crash reporting. The game has no network code.

## 5. Data-Flow Diagram

```mermaid
flowchart TD
  P((Player)) -->|types nickname| V[ProfileValidator]
  V -->|valid| S[SaveSystem]
  V -->|invalid: error message| P
  G[GameManager / PatinteroRun] -->|RecordRun score, win, time| S
  UI[GameUI Settings] -->|settings| S
  OS[(Android OS)] -->|device id, memory only| K[HMAC key]
  K --> S
  S -->|JSON + HMAC, atomic write| F[(patintero_save.json\napp-private storage)]
  F -->|on launch: verify HMAC| S
  S -->|tampered/corrupt| B[(.bak backup)]
  S -->|both bad| C[(.corrupt-* kept, fresh start)]
  S -->|profiles, leaderboard| UI
  D[Delete profile / Reset scores] --> S
```

## 6. Identity Model Decision

| Option | Fit for this game | Decision |
|---|---|---|
| No account | Simple, but scores could not belong to different people sharing one phone | Rejected |
| **Local profile** | Offline game; family/classmates share phones; no personal data needed | **Chosen** |
| Anonymous auth (Firebase) | Adds a network dependency, SDK size and configuration secrets for no gameplay benefit | Deferred (future online leaderboard) |
| Email auth | Collects personal data (risky for minors); disproportionate | Rejected |

_Justify in your own words why this is proportionate (see Week 13 lab purpose: "an offline game may use a local profile and protected save design")._

## 7. Integration Plan

| Step | Component | Integration point | Verification |
|---|---|---|---|
| 1 | `ProfileValidator` | Profile screen in `GameUI` | Unit tests `ProfileValidatorTests` |
| 2 | `SaveSystem` + `GameServices` | Loaded on start; `GameManager.EndRun()` → `RecordRun()` | `SaveSystemTests`, manual PT5 tests |
| 3 | Settings | `GameUI.DrawSettings()` → `GameServices.ApplySettings()` | Manual tests T13-07/08 |
| 4 | Interruption saving | `OnApplicationPause` / `OnApplicationQuit` | Manual test T13-09 |
| 5 (future) | Online leaderboard (Firebase) | Would read `bestScore` from the active profile | Out of scope; listed as known limitation |

## 8. Risks and Mitigations

| Risk (Week 13 guide) | Mitigation in this game |
|---|---|
| Exposed keys or credentials | No service keys exist; HMAC key derived at runtime, not in repo; `.gitignore` excludes builds, keystores, `.env` |
| Unclear ownership of player records | Each record belongs to a profile id; only the active profile is updated; unknown ids are refused |
| Weak error handling | Validation messages; corrupt-save recovery with message to player; save failure shows a warning instead of crashing |
| Service dependence without offline behaviour | Fully offline by design |
| Unacknowledged generated / third-party material | Credits screen + `Responsible_Development_Record.md` |
| **Limitation:** HMAC salt is in the app binary, so a determined attacker who decompiles the APK could re-sign a save | Acceptable for an offline game with no prizes; documented |
| **Limitation:** if the OS changes the device id (factory reset), the old save is rejected and kept as `.corrupt-*` | Documented; low likelihood |
