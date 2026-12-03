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

A pixel-art digital version of **Patintero**, the Filipino street game. You are the runner: cross every guard line, walk **into the house door** at the top, then run back to the start, without being touched by the taggers, who may only move along their lines.

- The house walls are solid; the door is the only way in, and stepping into it scores the "up" point.
- The grass between two lines is a safe gap: wait there for an opening, then dash.
- A green **bot teammate** waits by your next line, on the other side, and lures the tagger away (taggers chase whichever runner is closest to their line). It can't be tagged or score; turn it off in Settings.
- **2 PLAYERS: Runner vs Tagger** (local, same phone/keyboard): player 1 runs (left half of the screen / WASD); player 2 steers the tagger with the white ring, which is always the one guarding the runner's next line (right half of the screen, drag left/right / arrows or J/L). The other taggers stay on AI. 2-player games are not recorded on the profile or leaderboard.
- **ONLINE: 2 phones (same Wi-Fi or hotspot)**: phone 1 taps HOST and is the runner; phone 2 taps JOIN, picks the game from the list (or types the address shown on the host) and steers the white-ring tagger by dragging anywhere. The host phone runs the game and sends the state to phone 2 about 30 times a second over UDP (ports 47777/47778, local network only, no internet or account). If either phone leaves or the connection drops for 5 s, both return to the menu with a message.

## Install
- **APK:** copy `Espinocilla_Patintero_v<version>.apk` to an Android phone → allow "Install unknown apps" → install.
- **Editor:** open the folder with Unity 6000.6.3f1 → open `Assets/Scenes/Game.unity` → Play.
- **Build:** first add **Android SDK & NDK Tools** and **OpenJDK** in Unity Hub (Installs > 6000.6.3f1 > Add modules). Then File > Build Profiles → Android → Switch Platform → menu **Patintero > Build Android APK** (output in `Builds/`). Command line (editor closed, or on a copy of the project): `Unity.exe -batchmode -quit -projectPath <dir> -buildTarget Android -executeMethod BuildScript.BuildAndroidCommandLine [-androidSdk <dir>] [-androidNdk <dir>] [-androidJdk <dir>] [-apkOutDir <dir>]`. Release Player Settings (name, package id, version, landscape, IL2CPP ARM64, icon) are applied automatically by `Assets/Editor/ReleaseSettings.cs`.

## Controls
| Action | Phone | Keyboard |
|---|---|---|
| Move | Touch & drag anywhere (floating joystick) | WASD / Arrows |
| Player 2 tagger (2-player mode) | Drag left/right on the right half | Arrows / J, L (runner uses WASD) |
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
- Online mode works only on the same local network; messages are not encrypted (only nicknames, positions, score and input are sent). Some routers block device-to-device traffic ("AP/client isolation") - use one phone's hotspot instead. If the game doesn't appear in the list, type the host's address.

## Credits
See the in-game Credits screen and [`Docs/Week13/Responsible_Development_Record.md`](Docs/Week13/Responsible_Development_Record.md). Parts of the code and documentation templates were drafted with AI assistance (Claude, Anthropic) and reviewed by the student.
