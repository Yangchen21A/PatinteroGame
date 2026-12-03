# AS3 Milestone – Testing Evidence, Defect Correction and Acceptance

## 1. Test plan and environment

| Item | Value |
|---|---|
| Build identifier / commit | _e.g. 1.0.0-wk15 / abc1234_ |
| Environment 1 (physical) | _phone model, Android version, RAM, resolution_ |
| Environment 2 | _2nd phone **or** Unity Editor Game view at 1080×2400 portrait / Android emulator (instructor-approved)_ |
| Tools | Unity Test Framework 1.8 (EditMode), manual test cases, screen recorder |
| Supported range | Android 8.0 (API 26) and above (`AndroidMinSdkVersion: 26`) |

**Acceptance criteria (release candidate):**
1. All Critical/High test cases pass on Environment 1.
2. 100 % of EditMode automated tests pass.
3. No open defect causes data loss, blocks the core loop, exposes another profile's data, or crashes repeatedly.
4. Core loop (menu → play → win/lose → retry) completes 5 times in a row without error.

## 2. Requirements and traceability matrix

| Req ID | Requirement | Test cases |
|---|---|---|
| R-NAV-01 | Title/profile → menu → play → results → menu navigation works | TC-01, TC-02 |
| R-INPUT-01 | Runner moves with touch joystick and keyboard | TC-03, TC-04, TC-20 |
| R-RULE-01 | Crossing the far line scores and flips direction | TC-05, `PatinteroRunTests.CrossingTop_*`, `StayingAboveTop_*`, `BottomDoesNotScore_*` |
| R-RULE-02 | Tagged → lose life, back to start | TC-06, `Tag_LosesLifeAndResetsDirection` |
| R-RULE-03 | Win at target score, lose at 0 lives | TC-07, TC-08, `ReachingPointsToWin_Wins`, `LastLife_Loses_*` |
| R-RULE-04 | Taggers stay on their lines | TC-09 |
| R-PROFILE-01 | Valid nickname rules | TC-10, `ProfileValidatorTests` |
| R-SAVE-01 | Results persist across restarts | TC-11, `CreateProfile_SavesAndReloads` |
| R-SAVE-02 | Tampered / corrupt saves are detected and recovered | TC-12, `EditedSaveFile_*`, `GarbageFiles_*`, `SaveCopiedFromAnotherDevice_*` |
| R-SEC-01 | One profile cannot alter another's records | TC-13, `SelectUnknownId_IsRefused`, `DeleteActiveProfile_SignsOut` |
| R-PAUSE-01 | Pause/resume, Back button, auto-pause on background | TC-14, TC-15, TC-21 |
| R-SET-01 | Settings apply and persist; out-of-range values sanitised | TC-16, `OutOfRangeSettings_AreSanitized` |
| R-AUDIO-01 | Sound + text feedback on point / tag / win / lose | TC-17 |
| R-RESET-01 | Restart / retry fully resets the run | TC-18 |
| R-STAB-01 | No crash in 10-minute session | TC-19 |

## 3. Test cases

### Functional
| ID | Steps | Expected | Env1 actual | Env2 actual | Status |
|---|---|---|---|---|---|
| TC-01 | Fresh install → create profile → PLAY → START | Gameplay begins | | | |
| TC-02 | Visit every menu screen and return | No dead ends; Back/Esc returns | | | |
| TC-03 | Drag finger in 8 directions | Runner follows; joystick drawn under finger | | | |
| TC-04 | WASD and arrows | Runner moves; diagonal not faster | | | |
| TC-05 | Reach top beyond last line | +1, "run back DOWN" | | | |
| TC-06 | Touch a tagger | Life −1, back to start, blink, sound, vibration | | | |
| TC-07 | Score 6 points (Easy) | YOU WIN, time shown, saved | | | |
| TC-08 | Lose all lives | GAME OVER, score saved | | | |
| TC-09 | Watch taggers 30 s | Never leave their line | | | |
| TC-10 | Names: `ab`, 13 chars, `<x>`, `Niño` | Only `Niño` accepted | | | |
| TC-11 | Play, force-close app, reopen | Best score/stats kept | | | |
| TC-12 | Edit save file / replace with garbage | Recovered with message, no crash | | | |
| TC-13 | Profiles A and B play | Separate stats; deleting A does not affect B | | | |
| TC-14 | Pause (II) mid-run → Resume | Taggers and timer freeze, then continue | | | |
| TC-15 | Android Back during play / in menus | Pauses / goes back; app doesn't exit unexpectedly | | | |
| TC-16 | Change all settings, restart app | Settings kept | | | |
| TC-17 | Score, get tagged, win, lose with volume 0 | Text messages still shown | | | |
| TC-18 | Restart from pause and from results | Score 0, full lives, taggers home | | | |

### Negative / boundary
| ID | Steps | Expected | Env1 actual | Env2 actual | Status |
|---|---|---|---|---|---|
| TC-19 | Play continuously 10 min | No crash; FPS stable | | | |
| TC-20 | Rapid multi-finger tapping / two fingers on screen during play | Only first finger controls joystick; no error | | | |
| TC-21 | Home button / notification during run, return after 1 min | Game paused, no lost data | | | |
| TC-22 | Rapidly tap PLAY / Restart 10× | Single run starts; no duplicate state | | | |
| TC-23 | Rotate phone (if not locked) | Layout still usable | | | |
| TC-24 | Storage full / read-only (editor: make save file read-only) | Warning message "could not be saved", game continues | | | |
| TC-25 | Create 5 profiles then 6th | Refused with message | | | |
| TC-26 | Tagged exactly while crossing the goal | Deterministic result recorded (note which) | | | |

## 4. Automated test results
_Paste a screenshot of the Test Runner (EditMode → Run All) with caption: build, date, number passed/failed._

## 5. Defect log

| ID | Title | Severity | Steps to reproduce | Expected | Actual | Evidence | Status | Fix commit | Regression tests re-run |
|---|---|---|---|---|---|---|---|---|---|
| DEF-01 | | | | | | | Open | | |

## 6. Regression results after fixes

| Defect | Tests re-run | Result | Build/commit |
|---|---|---|---|
| | | | |

## 7. Acceptance summary

| Passed | Failed | Blocked | Deferred |
|---|---|---|---|
| | | | |

_Decision: is the build ready for optimisation (Week 16)? Justify with the numbers above._
