# PT6 – Cross-Platform Gameplay and Usability/Accessibility Evaluation

| Field | Value |
|---|---|
| Build / commit ID tested | _fill in_ |
| Platforms | Android APK on _device, Android version, screen size_ · Windows Editor/Standalone _resolution_ |

## 1. Cross-platform evidence

| Check | Android (touch) | Windows (keyboard/mouse) | Evidence file |
|---|---|---|---|
| Launches to profile/menu | | | |
| Movement (joystick / WASD) | | | |
| Pause (II button / Back / Esc / P) | | | |
| Text inside safe area (notch) | | n/a | |
| Sound + vibration on tag | | sound only | |
| Win and loss reachable | | | |

## 2. Representative player tasks

| Task | Covers | Success criterion |
|---|---|---|
| A. Create a player and start a game | Onboarding | Reaches gameplay in < 60 s without help |
| B. Score 2 points | Core loop | Gets 2 points (any number of lives used) |
| C. Pause, raise the text size, resume | Pause / settings | Completes without help |
| D. After being tagged, explain what happened and continue | Recovery from failure | States "I was tagged / back to start" and continues |
| E. Find your best score | Progress review | Opens the Leaderboard or reads it on the menu |

## 3. Protocol

**Briefing (read aloud):** "This is a test of the game, not of you. Please think aloud as you play. I will not help, because I want to see where the game is unclear. You can stop at any time."

**Consent statement (participant ticks):**
> ☐ I agree to take part in this playtest of *Patintero Pixel Adventure*. I understand that only my actions and comments during play are recorded, that no name, photo, or contact details are kept, that I will be referred to as P1/P2/P3, and that I may stop at any time.

**Participant criteria:** has not seen the game before; did not help develop it; owns or regularly uses a smartphone. Recorded attributes: _age range only (e.g. 15–20)_, _played Patintero in real life? Y/N_. **Do not record names.**

**Observer rules:** no coaching. If the participant is stuck for 60 s, record "help requested / given" and the help given.

## 4. Observation sheet (copy one per participant)

| Task | Completed? | Time (s) | Errors / wrong taps | Hesitation (>5 s) | Asked for help? | Direct quote |
|---|---|---|---|---|---|---|
| A | | | | | | |
| B | | | | | | |
| C | | | | | | |
| D | | | | | | |
| E | | | | | | |

**Closing questions:** 1) What was the goal of the game? 2) What was hardest? 3) Was any text hard to read? 4) Did the game feel like real Patintero? Why or why not?

## 5. Accessibility audit checklist

| Item | How to check | Result | Notes |
|---|---|---|---|
| Readable text size | Default text on the smallest test phone at arm's length; Settings → A+ up to 160 % | | |
| Contrast | High-contrast panels ON/OFF; check HUD over the light court | | |
| Understandable icons | "II" pause button understood without explanation? | | |
| Touch-target size ≥ 48 dp | All buttons use `ButtonHeight = max(2.2 × text, 48 dp)` (`GameUI.cs`) | | |
| Alternative feedback | Every sound has on-screen text (TAGGED!, Point!, YOU WIN!); vibration optional | | |
| Colour independence | Taggers distinguishable with colour-blind mode (yellow) and danger rings (shape, not colour) | | |
| Volume control | Settings slider 0–100 % | | |
| Pause behaviour | Pause button, Back/Esc/P, auto-pause when app loses focus | | |
| Game pace | Difficulty Easy (75 % speed, +2 lives) / Normal / Hard | | |
| Input not excluding players | One-finger floating joystick works with either hand; pause button can move left | | |
| Safe area | Nothing under the notch / rounded corners (`Screen.safeArea`) | | |

## 6. Findings matrix (fill from observations only)

| ID | Finding (observed behaviour) | Participants affected | Severity (Critical / Major / Minor / Cosmetic) | Evidence | Fix | Verified after fix? |
|---|---|---|---|---|---|---|
| F1 | | _e.g. 2 of 3_ | | | | |
| F2 | | | | | | |
| F3 | | | | | | |

_Severity guide: Critical = blocks the core loop; Major = causes errors or help requests; Minor = slows the player; Cosmetic = opinion only._

## 7. Implemented usability / accessibility features in this build

These features exist in the code. In your report, link each one to an observed finding (F#) or to an audit item from section 5. **Do not claim a feature came from a playtest observation unless it did.**

| Feature | Code | Linked finding / audit item |
|---|---|---|
| Floating touch joystick (any hand, analog speed) | `Input/TouchJoystick.cs`, `PlayerController.cs` | |
| Pause button + Back/Esc + auto-pause on interruption | `GameUI.DrawHud`, `GameManager.Update/OnApplicationPause` | |
| Adjustable text size (80–160 %) | `GameSettings.textScale`, `GameUI.SetupStyles` | |
| High-contrast text panels | `GameSettings.highContrast` | |
| Tagger danger rings showing the real tag radius | `Tagger.ApplyVisuals` | |
| Colour-blind friendly taggers | `GameSettings.colorblindTaggers` | |
| Difficulty / pace selection | `GameManager.StartRun` | |
| Volume slider, vibration toggle | `GameUI.DrawSettings`, `Core/Haptics.cs` | |
| Left-handed pause position | `GameSettings.leftHandedPause` | |
| "Ready" screen with goal + controls before play; How to Play screen | `GameUI.DrawReady`, `DrawHowToPlay` | |
| HUD direction cue ("run to the TOP ^") and run timer | `GameUI.BuildHudStrings` | |

## 8. Re-test after corrections

| Finding | Task re-run | Before (observed) | After (observed) | Commit |
|---|---|---|---|---|
| | | | | |

## 9. Remaining limitations (prioritised)
1. _fill in_
