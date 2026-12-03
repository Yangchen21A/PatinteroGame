# Patintero Pixel Adventure

| | |
|---|---|
| **Student** | ESPINOCILLA, _FirstName_ – _StudentNumber_ |
| **Course** | MOBILE DEV 002 – Advanced Mobile Application Development (Weeks 13–18) |
| **Theme** | Philippine Games and Sports |
| **Platform** | Android 8.0+ (API 26), landscape, ARM64 (primary); Windows (editor) |
| **Engine** | Unity 6000.6.3f1, URP 2D |
| **Repository** | _URL_ |
| **Current version / commit** | _1.0.0_ / _commit ID_ (update weekly) |

A pixel-art digital version of **Patintero**, the Filipino street game. You are the runner: cross every line to the top of the court and back without being touched by the taggers, who may only move along their lines.

## Install
- **APK:** copy `Espinocilla_Patintero_v<version>.apk` to an Android phone → allow "Install unknown apps" → install.
- **Editor:** open the folder with Unity 6000.6.3f1 → open `Assets/Scenes/Game.unity` → Play.
- **Build:** first add **Android SDK & NDK Tools** and **OpenJDK** in Unity Hub (Installs > 6000.6.3f1 > Add modules). Then File > Build Profiles → Android → Switch Platform → menu **Patintero > Build Android APK** (output in `Builds/`). Release Player Settings (name, package id, version, landscape, IL2CPP ARM64, icon) are applied automatically by `Assets/Editor/ReleaseSettings.cs`.

## Controls
| Action | Phone | Keyboard |
|---|---|---|
| Move | Touch & drag anywhere (floating joystick) | WASD / Arrows |
| Start | START button | Space / Enter |
| Pause | II button / Back | P / Esc |
| Retry | Play again | R |

## Features by week
| Week | Deliverable | Implementation |
|---|---|---|
| 13 | SA5, PT5 | Local player profiles, validated nicknames, HMAC-signed save with backup & recovery, local leaderboard (`Assets/Scripts/Data`) |
| 14 | PT6 | Touch joystick, pause/settings, text size, high contrast, danger rings, colour-blind mode, difficulty, volume, vibration, safe area |
| 15 | AS3 milestone | Rules extracted to `PatinteroRun`; 34 EditMode tests (`Assets/Tests/EditMode`); interruption handling |
| 16 | SA6, AS3 | `PerformanceMonitor` overlay + 60 s CSV capture; HUD string caching (A/B toggle); FPS cap option |
| 17 | PT7 | Credits, version label, global error handling, camera fit for all screen ratios, release Player Settings + generated icon, build script, technical docs & user guide |
| 18 | PA2 | Defense preparation |

Documentation templates for each week are in [`Docs/`](Docs/). Weekly reflections: [`Docs/Reflection_Template.md`](Docs/Reflection_Template.md).

## Tests
Window > General > Test Runner > **EditMode** > Run All.

## Known limitations
- Leaderboard is local to the device (no online service).
- Save signature stops casual editing, not reverse-engineering of the APK.
- Profiles do not transfer between phones.
- IMGUI interface; no screen-reader support.

## Credits
See the in-game Credits screen and [`Docs/Week13/Responsible_Development_Record.md`](Docs/Week13/Responsible_Development_Record.md). Parts of the code and documentation templates were drafted with AI assistance (Claude, Anthropic) and reviewed by the student.
