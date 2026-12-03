# Week 17 Work Log: what actually happened

> A factual record to write your reflection from. It is **not** the reflection. Your reflection must be in your own words (module rule), and AI use stays disclosed.
> Honest note: the work was done in a few long sessions with Claude Code (AI assistant), **not spread over six weeks**. It is grouped here by which week's task it belongs to. If asked, say it like that.

## Task: PT7 Final Game Refinement and Release Candidate

## What happened
- **You asked** for a bot that helps the player cross. Added: a green-shirt teammate that baits the guards to the other side (`BotTeammate.cs`); it can be turned off in Settings.
- **You asked** for multiplayer with a real tagger. Added: 2 players on one phone (`0c7fba9`), then **you asked** for two phones, so online play over the same Wi-Fi or a hotspot was added (`bb7c177`, `NetSession.cs`).
- Building the APK was a long struggle:
  - Unity Hub kept failing to download the Android NDK (network error), so it was downloaded manually.
  - The build was restarted several times to include new features; the C++ compile alone took about 23 minutes on this PC.
  - The last step failed twice: first the internet was very slow (around 11 KB/s), then it dropped completely ("No such host").
  - When the connection came back it finished: `Builds/Espinocilla_Patintero_v1.0.0.apk`, about 33 MB, Android 8.0+.

## Questions for your reflection
- Was the bot actually helpful when you played? Too easy with it on?
- Did you install the APK on your phone(s)? Did online mode connect? What happened?
- What did the APK build problems teach you about release planning?
