# Week 16 Self-Assessment and Reflection (DRAFT)

**Student:** ESPINOCILLA, Edgardo – 23-11250  
**Game title:** Patintero Pixel Adventure · **Theme:** Philippine Games and Sports · **Week:** 16
**Task(s):** AS3 Testing, Optimisation and Evaluation · SA6 Performance and Resource Analysis
**Repository:** https://github.com/Yangchen21A/PatinteroGame (branch `main`) · **Commit:** `cb21d46` · **Build:** 1.0.0

> Draft status: sections 1–4 are drafted from the project's real change history. Sections 5–7 are yours to write, from your own experience. Check every sentence and change anything that isn't how you remember it. Delete this note before exporting to PDF.

## 1. Work completed
I worked on smoothness and on performance checking. The game has an FPS and memory overlay, and the runner's movement stutter was fixed.

## 2. Evidence
- `Assets/Scripts/Diagnostics/PerformanceMonitor.cs` (FPS and memory overlay)
- `Assets/Scripts/PlayerController.cs`: Rigidbody2D interpolation (commit `cb21d46`)
- Profiler measurements: _[YOUR NUMBERS from your phone. None were recorded during development.]_

## 3. Challenge encountered
The runner moved with a slight stutter. Physics runs at 50 updates per second, but the screen refreshes 60 or more times per second, so the position jumped between frames.

## 4. Decision and result
I turned on Rigidbody interpolation, which smooths the position between physics updates, and turned it off for the single frame of a teleport so the runner doesn't slide back after being tagged. Movement became smooth. _[Add your before/after measurement here if you take one.]_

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
