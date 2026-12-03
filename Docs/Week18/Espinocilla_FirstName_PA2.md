# PA2 – Final Demonstration and Defense Preparation

## 1. Final pre-submission checklist
- ☐ Final tag `v1.0.0` created; tag + commit ID written in README and this file
- ☐ APK submitted is the **same file** installed on the demo phone (compare file size/date)
- ☐ Backup: APK on a USB drive + second phone/emulator ready
- ☐ Technical report (PT7 §4), user guide (PT7 §5), evidence portfolio (Weeks 13–17), presentation, signed originality declaration
- ☐ Responsible-development record updated with every AI use through Week 18
- ☐ Demo phone: charged, Do Not Disturb on, old save cleared or prepared, prepared tampered save file

## 2. Presentation outline (10 slides max)
1. Title: Patintero Pixel Adventure, Philippine Games and Sports
2. Target player and intended experience
3. Theme-to-mechanics table (real rules → code)
4. Architecture diagram (PT7 §4.1)
5. Player data & security: local profile, HMAC save, recovery (DFD)
6. Usability findings → changes (real participant evidence)
7. Testing: traceability, defects found/fixed, automated tests
8. Performance: baseline → optimised (raw numbers)
9. Known limitations and next improvement
10. Credits, licences and AI disclosure

## 3. Demonstration sequence
Use PT7 §6 and rehearse it at least twice with a timer.

## 4. Likely defense questions: prepare your OWN answers
The module prohibits reading AI-generated answers during the defense. Open the listed file and practise explaining it aloud in your own words.

| Question | Where to look |
|---|---|
| How does a tagger stay on its line? | `Tagger.Update()` – `Mathf.Clamp(..., min, max)` and the single-axis move |
| How is a point scored and why can't it be scored twice? | `PatinteroRun.UpdateRunner()` – `HeadingUp` flip |
| What happens, step by step, when you're tagged? | `GameManager.GetTagged()`, `PatinteroRun.Tag()` |
| Why a local profile and not Firebase? | SA5 §6 |
| What does the HMAC protect against, and what not? | `SaveSystem` class comment, SA5 §8 |
| What if the save file is corrupted? | `SaveSystem.Load()` → backup → reset with `.corrupt-*` |
| Where are keys/secrets? | There are none; key derived at runtime – show `.gitignore` and `git grep` |
| How does the app behave when interrupted? | `GameManager.OnApplicationPause/Focus` |
| Which usability finding changed the game? | PT6 §6–8 (your data) |
| Show a defect you found and its regression test | AS3 milestone §5–6 |
| What was the bottleneck and how did you measure it? | SA6 / AS3 §4, `PerformanceMonitor`, `Patintero.DrawHUD` marker |
| Why IMGUI instead of uGUI? Trade-off? | `GameUI` header comment; PT7 §4.6 |
| What would you change if you restarted? | Your Week 18 reflection |
| Which parts were AI-assisted and how did you verify them? | Responsible-development record |

## 5. Originality declaration (sign)
> I declare that this game and its documentation are my own individual work, except for the third-party resources and AI assistance disclosed in the Responsible-Development Record, which I have reviewed, tested, and can explain.
>
> Signature: __________  Date: __________
