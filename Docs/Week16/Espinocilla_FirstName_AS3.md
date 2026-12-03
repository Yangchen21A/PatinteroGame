# AS3 – Testing, Optimisation and Evaluation Report

## 1. Summary
_Half a page: what was tested (from the AS3 milestone), what was optimised, the measured result, and the remaining risks._

## 2. Testing (carried over from the Week 15 milestone)
- Traceability matrix, executed tests, defect log: see `Docs/Week15/Espinocilla_FirstName_AS3_Milestone.md` (attach final version).
- Final counts: _passed / failed / blocked / deferred_.

## 3. Optimisation change log (one change per commit)

| Change ID | Bottleneck | Change | Files | Commit | Kept? |
|---|---|---|---|---|---|
| OPT-01 | B1 HUD string allocation | Cache HUD strings; rebuild only when score / lives / direction / whole seconds change; GUI styles and textures created once | `Assets/Scripts/UI/GameUI.cs` (`RefreshHudCache`) | | |
| OPT-02 | B3 frame cap | Explicit `Application.targetFrameRate` (30 / 60 option), `vSyncCount = 0` | `Core/GameServices.cs` | | |
| OPT-03 | Overlay cost | Perf overlay text rebuilt only twice per second | `Diagnostics/PerformanceMonitor.cs` | | |
| OPT-04 | _from your findings, e.g. sprite atlas / texture compression_ | | | | |

> **Controlled comparison for OPT-01:** both versions are in the same build. Settings → Developer → "Optimized HUD" OFF = baseline, ON = optimised. Run the identical 60 s scenario 3× each.

## 4. Before-and-after results (raw values, same device and scenario)

| Metric | Before (median of 3) | After (median of 3) | Difference | % change |
|---|---|---|---|---|
| GC alloc per frame (bytes) | | | | |
| `Patintero.DrawHUD` (ms) | | | | |
| Avg frame time (ms) | | | | |
| 95th pct frame time (ms) | | | | |
| GC.Collect count in 60 s | | | | |
| Memory (MB) | | | | |
| Battery drop in 10 min at 30 vs 60 FPS (%) | | | | |

_Attach the CSV files and Profiler `.data` captures; name them e.g. `SA6_before_run1.csv`._

## 5. Trade-offs
| Change | Benefit | Cost (quality, maintainability, battery, gameplay) | Decision |
|---|---|---|---|
| 30 FPS cap | | Less smooth movement | |
| HUD caching | | Slightly more code / state to keep in sync | |

## 6. Regression after optimisation

| Test cases re-run | Result | Build / commit |
|---|---|---|
| TC-01…TC-18 core functional + full EditMode suite | | |

## 7. Evaluation
_Did each change produce a defensible measured benefit? If the HUD was already within target (e.g. < 1 ms), say so: the module accepts "a technically valid finding that the tested area already meets the defined target."_
