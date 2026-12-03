# Week 17 Self-Assessment and Reflection (DRAFT)

**Student:** ESPINOCILLA, Edgardo – 23-11250  
**Game title:** Patintero Pixel Adventure · **Theme:** Philippine Games and Sports · **Week:** 17
**Task(s):** PT7 Final Game Refinement and Release Candidate
**Repository:** https://github.com/Yangchen21A/PatinteroGame (branch `main`) · **Commit:** `50eed81`, `0c7fba9`, `861fd4e`, `bb7c177` · **Build:** 1.0.0

> Draft status: sections 1–4 are drafted from the project's real change history. Sections 5–7 are yours to write, from your own experience. Check every sentence and change anything that isn't how you remember it. Delete this note before exporting to PDF.

## 1. Work completed
I refined the game into a release candidate. I added a bot teammate that helps the player cross, a 2-player mode on one phone (runner against a real tagger), and online 2-player across two phones on the same Wi-Fi or hotspot. I then built the release APK.

## 2. Evidence
- `Assets/Scripts/BotTeammate.cs` (bot that baits the guards to the other side; can be turned off in Settings)
- `Assets/Scripts/Input/TwoPlayerInput.cs` (2 players on one phone, commit `0c7fba9`)
- `Assets/Scripts/Net/NetSession.cs` (online play over the local network, commit `bb7c177`)
- `Builds/Espinocilla_Patintero_v1.0.0.apk`: about 33 MB, version 1.0.0, Android 8.0 and up, 64-bit

## 3. Challenge encountered
Building the APK took many attempts:
- Unity Hub couldn't download the Android NDK, so it had to be downloaded manually.
- The C++ compile step took about 23 minutes on this PC, and the build had to be restarted each time a new feature was added.
- The final packaging step failed twice: first the internet slowed to about 11 KB/s, then it dropped completely.

## 4. Decision and result
I stopped adding features to the build that was in progress, let the packaging step retry once the internet recovered, and verified the finished APK (signature, app name, version, internet permission). The APK built successfully. Online mode hasn't yet been tested on two real phones.

## 5. Self-assessment
_[YOUR WORDS: what you did well, and what is still weak or incomplete.]_

## 6. Next action
_[YOUR WORDS: one improvement for next week, and why it comes first.]_

## 7. Weekly prompts (module p. )
_[Copy this week's four prompts from the module and answer them yourself.]_

## 8. Disclosure
- Code, documentation templates and the draft of sections 1–4 of this reflection were produced with Claude (Anthropic) through Claude Code, from the project's commit history. I reviewed and edited them. See `Docs/Week13/Responsible_Development_Record.md`.
- Other help: _[people, if any]_

> I confirm that this reflection describes my own development experience and that all assistance, including AI assistance, has been disclosed.
