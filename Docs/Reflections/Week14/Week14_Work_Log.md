# Week 14 Work Log: what actually happened

> A factual record to write your reflection from. It is **not** the reflection. Your reflection must be in your own words (module rule), and AI use stays disclosed.
> Honest note: the work was done in a few long sessions with Claude Code (AI assistant), **not spread over six weeks**. It is grouped here by which week's task it belongs to. If asked, say it like that.

## Task: PT6 Cross-Platform Gameplay and Usability/Accessibility

## What happened
- Touch joystick for phones (`TouchJoystick.cs`); keyboard keeps working on PC.
- Settings and accessibility options, sounds and vibration (`GameUI.cs`, `Sfx.cs`, `Haptics.cs`).
- **You noticed** the guard lines didn't match the house door, and that the player didn't really enter the house. Fixed: lines aligned to the door, and the runner must walk through the door to score (`ff6910a`).
- **You noticed** the runner got tagged too easily. Fixed: a safe gap between each line to stop and reposition (`50eed81`).
- **You noticed** the house was too close to the top line. Fixed: house moved up to leave a walkway (`867591e`).

## What you saw or decided yourself
- The three layout and usability problems above were your observations from playing.

## Questions for your reflection
- How did it feel to play before the safe gaps? Too hard? Unfair?
- Why does a usability problem like this matter more on a phone than on a PC?
- What did it feel like on a real phone compared with the keyboard?
