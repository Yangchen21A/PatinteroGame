# Week 15 Work Log: what actually happened

> A factual record to write your reflection from. It is **not** the reflection. Your reflection must be in your own words (module rule), and AI use stays disclosed.
> Honest note: the work was done in a few long sessions with Claude Code (AI assistant), **not spread over six weeks**. It is grouped here by which week's task it belongs to. If asked, say it like that.

## Task: AS3 Milestone: Testing, Defect Correction and Acceptance

## Defects that really happened (good material for the defect log)
| Defect | Who found it | Cause | Fix |
|---|---|---|---|
| Character invisible | **You** | Fast "Enter Play Mode" setting kept old sprite data between plays | Reset that data each time play starts (`50eed81`) |
| Guard blocks the runner in the doorway, runner can't get out | **You** | Taggers stood right in front of the door | Taggers keep the doorway clear for a moment (`ec05efc`) |
| Hard to line up with the door on a phone | Found while fixing the above | The door is narrow | "Door assist": pushing up near the door guides you in (`861fd4e`) |
| Play mode bugs: stutter, sliding after being tagged | **You** asked to fix play mode bugs | Physics ran at a different rate than the screen; teleport was smoothed | Interpolation, clean teleport (`cb21d46`) |

## Questions for your reflection
- Which bug annoyed you most when you played? How did you notice it?
- After each fix, did you test that it really was fixed? How?
- Pick one defect and explain its cause in your own words (you'll likely be asked).
