# Week 15 Self-Assessment and Reflection (DRAFT)

**Student:** ESPINOCILLA, Edgardo – 23-11250  
**Game title:** Patintero Pixel Adventure · **Theme:** Philippine Games and Sports · **Week:** 15
**Task(s):** AS3 Milestone: Testing, Defect Correction and Acceptance
**Repository:** https://github.com/Yangchen21A/PatinteroGame (branch `main`) · **Commit:** `50eed81`, `cb21d46`, `ec05efc`, `861fd4e` · **Build:** 1.0.0

> Draft status: sections 1–4 are drafted from the project's real change history. Sections 5–7 are yours to write, from your own experience. Check every sentence and change anything that isn't how you remember it. Delete this note before exporting to PDF.

## 1. Work completed
I tested the game in Play mode, reported the defects I found and had each one fixed, then rechecked it. The automated EditMode tests were run as well.

## 2. Evidence
| Defect | Found by | Cause | Fix (commit) |
|---|---|---|---|
| Character invisible | Me, in Play mode | A Unity setting (faster Play mode) kept old sprite data between runs | Reset that data at every start (`50eed81`) |
| A guard blocks the runner inside the door, so they can't get out | Me | Taggers could stand directly in front of the doorway | Taggers keep the doorway clear for a short time (`ec05efc`) |
| Stutter while moving, and sliding after being tagged | Me (Play mode bugs) | Physics updated at a different rate from the screen; teleport was smoothed | Interpolation and a clean teleport (`cb21d46`) |
| Hard to line up with the narrow door on a phone | Found while fixing the door bug | The door is narrow for touch control | Door assist guides the runner in (`861fd4e`) |

Automated tests: 34 of 34 passed (Unity Test Runner, EditMode, run on 2026-12-03).

## 3. Challenge encountered
The invisible-character bug didn't happen every time, which made it confusing. The cause was a Play mode setting that skips reloading scripts, so old cached sprite data survived from the previous run.

## 4. Decision and result
Instead of turning off the faster Play mode setting, the cached data is now reset whenever Play mode starts. The characters show up every time and Play mode stays fast.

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
