# Week 14 Self-Assessment and Reflection (DRAFT)

**Student:** ESPINOCILLA, Edgardo – 23-11250  
**Game title:** Patintero Pixel Adventure · **Theme:** Philippine Games and Sports · **Week:** 14
**Task(s):** PT6 Cross-Platform Gameplay and Usability/Accessibility
**Repository:** https://github.com/Yangchen21A/PatinteroGame (branch `main`) · **Commit:** `ff6910a`, `50eed81`, `867591e` · **Build:** 1.0.0

> Draft status: sections 1–4 are drafted from the project's real change history. Sections 5–7 are yours to write, from your own experience. Check every sentence and change anything that isn't how you remember it. Delete this note before exporting to PDF.

## 1. Work completed
The game runs on Android with a floating touch joystick and on PC with the keyboard. Settings include accessibility options, sound and vibration. While playtesting, I found three layout problems and had them fixed: the guard lines didn't line up with the house door, the runner didn't actually enter the house, and the house sat too close to the top guard line.

## 2. Evidence
- `Assets/Scripts/Input/TouchJoystick.cs`, `UI/GameUI.cs`, `Core/Haptics.cs`, `Audio/Sfx.cs`
- Commit `ff6910a`: guard lines aligned with the door; the runner must walk through the door to score
- Commit `50eed81`: a safe gap between each line
- Commit `867591e`: house moved up, leaving a walkway in front of it

## 3. Challenge encountered
While playing, I noticed the runner got tagged too easily because the guard lines were packed together with no place to stop. There was no time to wait for an opening.

## 4. Decision and result
I added a safe gap between each pair of lines, where the runner can stop and reposition before the next dash. Crossing became a matter of timing instead of luck.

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
