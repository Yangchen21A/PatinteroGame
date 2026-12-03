# PT7 – Final Game Refinement and Release Candidate

| Field | Value |
|---|---|
| Version / build number | _1.0.0 (Bundle Version Code 1)_ |
| Release tag / commit | `v1.0.0-rc1` / _commit ID_ |
| APK | `Builds/Espinocilla_Patintero_v1.0.0.apk` (built with **Patintero > Build Android APK**) |

## 1. Feature-freeze checklist

| Item | Done | Evidence |
|---|---|---|
| Theme-to-mechanics still valid (SA5 §1 re-checked against final build) | ☐ | |
| Title/profile screen, instructions (Ready screen + How to Play) | ☐ | |
| Core loop, win/loss, scoring, progression (taggers speed up) | ☐ | |
| Pause, settings, restart/retry, quit to menu | ☐ | |
| Credits with third-party + AI acknowledgement | ☐ | |
| Player-data component (profiles, protected save, leaderboard) | ☐ | |
| Usability/accessibility fixes from Week 14 | ☐ | |
| Critical defects from Week 15 closed | ☐ | |
| Optimisations kept from Week 16 regression-tested | ☐ | |
| No experimental/unfinished features | ☐ | |
| Player Settings applied by `Assets/Editor/ReleaseSettings.cs` (Patintero > Apply Release Player Settings): "Patintero Pixel Adventure", `com.espinocilla.patinteropixeladventure`, 1.0.0 (code 1), landscape only, IL2CPP ARM64, generated icon `Assets/Art/AppIcon.png` | ☐ | |
| Global error handling: `Core/ErrorHandler.cs` (friendly message + `error_log.txt`) | ☐ | |
| Camera fits the whole court on 4:3 to 21:9 screens (`GameManager.FitCamera`) | ☐ | |

## 2. Repository hygiene

| Check | Command / method | Result |
|---|---|---|
| No secrets | `git grep -inE "apikey|password|secret|keystore"` | |
| No Library/Temp/Logs/Builds committed | `git ls-files Library Temp Logs Builds \| wc -l` = 0 | |
| `_Recovery/` scenes removed (unused autosave copies) | | |
| Unused assets removed | | |
| Release tagged | `git tag -a v1.0.0-rc1 -m "Release candidate"` | |

## 3. Clean-install test

| Step | Expected | Actual |
|---|---|---|
| Uninstall old version; `adb install Builds/...apk` | Installs | |
| First launch | Profile screen, no error | |
| Complete core loop (win and lose once) | Results saved | |
| Kill app, reopen | Data preserved | |
| Settings → Reset my scores / Delete profile | Data reset correctly | |
| Credits and How to Play visible | Yes | |
| Full demo sequence (§6) without crash | Stable | |

## 4. Technical documentation

### 4.1 Architecture

```mermaid
flowchart TB
  subgraph Scene[Game.unity]
    Player[Player: PlayerController + Rigidbody2D]
    Court[Court lines, Ground, Environment sprites]
  end
  GM[GameManager\nstate machine Menu/Ready/Playing/Paused/Won/Lost] --> Run[PatinteroRun\npure rules]
  GM -->|spawns| T[Tagger x4\nline-constrained AI]
  GM --> UI[GameUI\nIMGUI screens + HUD]
  GM --> J[TouchJoystick]
  GM --> PM[PerformanceMonitor]
  J --> Player
  UI --> Svc[GameServices]
  GM --> Svc
  Svc --> Save[SaveSystem\nprofiles, HMAC save, leaderboard]
  Save --> Val[ProfileValidator]
  Save --> File[(persistentDataPath/patintero_save.json)]
  GM --> Sfx[Sfx generated tones]
  GM --> H[Haptics]
```

### 4.2 Important scripts

| Script | Responsibility |
|---|---|
| `Scripts/GameManager.cs` | Auto-created; builds court & taggers from scene object names; state machine; tagging; pause/interrupt handling; records runs |
| `Scripts/Core/PatinteroRun.cs` | Pure scoring/lives/win/lose rules (unit tested) |
| `Scripts/Tagger.cs` | Tagger movement constrained to one line with reaction delay; danger ring & colour |
| `Scripts/PlayerController.cs` | Physics movement, bounds, keyboard + joystick input |
| `Scripts/Input/TouchJoystick.cs` | Floating analog joystick (touch + mouse) |
| `Scripts/UI/GameUI.cs` | All screens, HUD (cached strings), settings, accessibility |
| `Scripts/Data/SaveSystem.cs` | Local profiles, signed save, backup/recovery, leaderboard |
| `Scripts/Data/ProfileValidator.cs` | Nickname rules |
| `Scripts/Data/SaveData.cs` | Serialised data model + settings sanitising |
| `Scripts/Core/GameServices.cs` | Owns the SaveSystem; applies settings (volume, FPS) |
| `Scripts/Audio/Sfx.cs`, `Core/Haptics.cs` | Feedback |
| `Scripts/Diagnostics/PerformanceMonitor.cs` | Overlay + CSV capture for profiling |
| `Editor/BuildScript.cs` | Repeatable APK build |
| `Tests/EditMode/*` | Automated tests (rules, validation, save security) |

### 4.3 Data and service flow
See SA5 §4–5 (data inventory and DFD). No network services.

### 4.4 Setup
1. Unity Hub → install **6000.6.3f1** with Android Build Support (SDK/NDK/OpenJDK).
2. Open the project folder; open `Assets/Scenes/Game.unity`; press Play.
3. Tests: Window > General > Test Runner > EditMode > Run All.
4. Build: Unity Hub > Installs > 6000.6.3f1 > Add modules: tick **Android SDK & NDK Tools** and **OpenJDK**. Then File > Build Profiles → Android → Switch Platform, then **Patintero > Build Android APK** (or **(Development + Profiler)** for Week 16 profiling).

### 4.5 Testing and performance summary
_Summarise AS3 results and the before/after table here._

### 4.6 Known limitations
- Local-only leaderboard (no online/cloud save).
- Save signature protects against casual edits, not against decompiling the APK.
- Save is bound to the device; moving to a new phone does not transfer profiles.
- UI uses IMGUI (functional, but not as styled as uGUI); no screen-reader support.
- _add from your testing_

### 4.7 Credits and licences
See in-game Credits and `Docs/Week13/Responsible_Development_Record.md`.

## 5. User guide (one page)

**Install:** Enable "Install unknown apps" for your file manager → open the APK → Install.
**Start:** Create a nickname (not your real name) → PLAY → read the goal → START.
**Controls:** Touch and drag anywhere to move (a joystick appears under your finger). II = pause. Keyboard: WASD/Arrows, P/Esc pause, Space start, R retry.
**Goal:** Cross all lines to the top, then back to the bottom; each crossing = 1 point. Avoid the taggers' rings. 6 points wins.
**Settings:** volume, text size, high contrast, danger rings, colour-blind taggers, difficulty, vibration, pause-button side.
**Your data:** stays on your phone. Change player / Reset my scores / Delete player are in the menus.

## 6. Timed mock demonstration (target ≤ 7 min)

| # | Show | Time |
|---|---|---|
| 1 | Launch from clean install; create profile; validation error demo | 1:00 |
| 2 | How to Play; Ready screen; play: score, get tagged, pause | 2:00 |
| 3 | Settings: text size, contrast, colour-blind, rings, difficulty | 1:00 |
| 4 | Win or lose → results → leaderboard → kill/reopen app (persistence) | 1:00 |
| 5 | Tampered save recovery (prepared file) | 0:45 |
| 6 | Perf overlay / CSV, Test Runner all green, Credits | 1:15 |

Mock-run result: _time taken, issues found, fixes_.

## 7. Evidence index

| Evidence | File / location | Supports |
|---|---|---|
| SA5 analysis | `Week_13/Espinocilla_FirstName_SA5.pdf` | Theme, data, security |
| PT5 tests + screenshots | `Week_13/...` | Service component |
| PT6 protocol, observation sheets, findings | `Week_14/...` | Usability |
| AS3 milestone (traceability, defects) | `Week_15/...` | Testing |
| SA6 + AS3 (CSV, profiler captures) | `Week_16/...` | Performance |
| Release APK + this document | `Week_17/...` | Release readiness |
| Repository URL, tag, commits | _URL_ | All |
