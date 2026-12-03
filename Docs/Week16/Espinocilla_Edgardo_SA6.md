# SA6 – Game Performance and Resource Analysis

> All numbers in this report must come from your own captures. Leave a cell blank rather than estimate.

## 1. Controlled test scenario (repeat identically every time)

| Condition | Value |
|---|---|
| Device | _model, Android version, battery ≥ 50 %, not charging, airplane mode, brightness 50 %_ |
| Build | **Patintero > Build Android APK (Development + Profiler)**, commit _id_ |
| Quality / resolution | _URP asset, native resolution_ |
| Settings in game | Difficulty Normal, Target FPS _60_, overlay OFF (overlay itself costs time) |
| Scene | `Assets/Scenes/Game.unity` |
| Input sequence (≥ 60 s) | 1) Menu → PLAY → START. 2) Hold up-right 3 s, then left 2 s, then up until scoring. 3) Repeat crossing up/down for the rest of 60 s; if tagged, continue. 4) At 60 s pause. |
| Capture method | Settings → **Record 60 s performance capture**, then press START within 3 s. CSV appears in the app's files folder. Simultaneously record Unity Profiler (Window > Analysis > Profiler, target = device) and save the `.data` file. |
| Repetitions | 3 runs per configuration; report the median |

## 2. Baseline measurements

| Metric | Source | Run 1 | Run 2 | Run 3 | Median |
|---|---|---|---|---|---|
| Average frame time (ms) | CSV `frame_ms` | | | | |
| 95th percentile frame time (ms) | CSV | | | | |
| Average FPS | 1000 / avg ms | | | | |
| GC allocated per frame (bytes, avg) | CSV `gc_alloc_bytes` | | | | |
| Frames with GC.Collect spikes | Profiler CPU (GC.Collect markers) | | | | |
| CPU main thread: `Patintero.DrawHUD` ms | Profiler CPU Hierarchy | | | | |
| CPU main thread: `GUI.Repaint` / OnGUI total ms | Profiler | | | | |
| Draw calls / batches | Profiler Rendering or Frame Debugger | | | | |
| Total used memory (MB) | CSV / Memory Profiler | | | | |
| Load time: tap icon → menu visible (s) | stopwatch / screen recording | | | | |
| APK size (MB) | Build log line from **Patintero > Build Android APK** | | | | |

## 3. Bottleneck candidates (verify; do not assume)

| # | Hypothesis | How to confirm with evidence |
|---|---|---|
| B1 | IMGUI HUD builds new strings every `OnGUI` call (several times per frame), so steady GC allocation leads to GC spikes | Settings → Optimized HUD **OFF** vs **ON**: compare `gc_alloc_bytes` and `Patintero.DrawHUD` time |
| B2 | IMGUI (`OnGUI`) overall CPU cost on low-end phones | Profiler CPU: share of frame spent in `GUI.Repaint` / `GUIUtility` |
| B3 | Frame-rate cap: Android defaults to 30 FPS; at 60 FPS, battery/thermal cost | Compare Target FPS 30 vs 60: frame time, battery % drop over 10 min |
| B4 | Sprite rendering / draw calls from many separate environment sprites (trees, rocks, fences) | Frame Debugger: number of draw calls; check whether sprites share an atlas |
| B5 | Texture import settings (uncompressed / oversized `Players.png`) | Memory Profiler textures list; check import settings |

## 4. Findings
_For each confirmed bottleneck: profiler screenshot (captioned), the raw numbers, why it matters on a phone._

## 5. Optimisation priorities (justify by measured impact × effort × risk)

| Priority | Bottleneck | Planned change | Expected effect | Risk / trade-off |
|---|---|---|---|---|
| 1 | | | | |
| 2 | | | | |
