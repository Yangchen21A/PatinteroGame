# Week 13 Self-Assessment and Reflection (DRAFT)

**Student:** ESPINOCILLA, Edgardo – 23-11250  
**Game title:** Patintero Pixel Adventure · **Theme:** Philippine Games and Sports · **Week:** 13
**Task(s):** PT5 Player Profile Service · SA5 Theme and Player Analysis
**Repository:** https://github.com/Yangchen21A/PatinteroGame (branch `main`) · **Commit:** `9c837ff`, `a37535b` · **Build:** 1.0.0

> Draft status: sections 1–4 are drafted from the project's real change history. Sections 5–7 are yours to write, from your own experience. Check every sentence and change anything that isn't how you remember it. Delete this note before exporting to PDF.

## 1. Work completed
I chose Patintero, a traditional Filipino street game, as the theme and set up the Unity 6 2D project with the court, the guard lines and the house. Using Claude Code, I added player profiles with nickname checks, a save file that detects tampering, and the game rules in a separate class so they can be tested.

## 2. Evidence
- `Assets/Scripts/Data/ProfileValidator.cs`, `SaveData.cs`, `SaveSystem.cs` (HMAC signature on the save file)
- `Assets/Scripts/Core/PatinteroRun.cs` (scoring, lives, crossing rules)
- EditMode tests: `ProfileValidatorTests.cs` (13 tests) and `SaveSystemTests.cs` (14 tests)
- Commits `17bb793`, `9c837ff`, `a37535b`

## 3. Challenge encountered
The save data needed protection so a player couldn't edit their score in the file. A plain save file can be changed in any text editor, so the save is signed (HMAC) and rejected when the signature doesn't match.

## 4. Decision and result
I kept the rules in their own class (`PatinteroRun`), separate from Unity objects, so they could be checked by automated tests. All rule, nickname and save tests pass.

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
