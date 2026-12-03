# Week 13 Work Log: what actually happened

> A factual record to write your reflection from. It is **not** the reflection. Your reflection must be in your own words (module rule), and AI use stays disclosed.
> Honest note: the work was done in a few long sessions with Claude Code (AI assistant), **not spread over six weeks**. It is grouped here by which week's task it belongs to. If asked, say it like that.

## Tasks: PT5 Player Profile Service · SA5 Theme and Player Analysis

## What happened
- You asked for the Patintero game tasks for Weeks 13–18, then asked to "fix my game, make it meet module requirements".
- Built with Claude Code: player profiles with nickname checks (`ProfileValidator.cs`), a save file that detects tampering (`SaveSystem.cs`, HMAC signature), and the core rules in one class (`PatinteroRun.cs`).
- EditMode tests were added for the rules, nicknames and save security (commit `a37535b`).
- The AI-use record was started (`Docs/Week13/Responsible_Development_Record.md`).

## What you saw or decided yourself
- You chose the theme and game: Patintero, a Philippine street game.
- You asked for the work to follow the module requirements.

## Questions for your reflection
- Why Patintero? What do you know about how it is played in real life?
- Can you explain in one sentence how the save file detects tampering? (If not, study `SaveSystem.cs` before the defense.)
- Did you run the tests in Unity's Test Runner yourself? What was the result?
