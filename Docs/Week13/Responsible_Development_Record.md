# Responsible-Development Record (AI and Third-Party Disclosure)

_Keep this file updated every week. It is shown in the in-game Credits screen and is required for PT5 / PT7 / PA2._

## AI tools used

| Date | Tool | What it was used for | Files / output affected | What I verified / changed myself |
|---|---|---|---|---|
| 2026-12-03 | Claude (Anthropic), via Claude Code | Generated reference code for: save system with HMAC, profile validation, rules class, touch joystick, settings/accessibility UI, sound generation, performance monitor, edit-mode tests, Android build script; drafted documentation templates in `Docs/` | `Assets/Scripts/**`, `Assets/Tests/**`, `Assets/Editor/BuildScript.cs`, `Docs/**`, `README.md`, `.gitignore` | _Describe what you read, tested, changed, and can explain line by line. Remove anything you cannot defend._ |
| | | | | |

AI was **not** used to produce test results, participant feedback, profiler measurements, or reflections. Those must come from my own testing.

## Third-party assets and code

| Asset | Source / author | License | Modified? |
|---|---|---|---|
| Unity Engine 6000.6.3f1, URP, 2D packages, Test Framework | Unity Technologies | Unity Terms of Service / Unity Companion License | No |
| `Assets/Characters/Player.png`, `Players.png` | _fill in: self-made or source URL_ | _fill in_ | _fill in_ |
| Sound effects | Generated in code (`Assets/Scripts/Audio/Sfx.cs`) | N/A (original) | — |
| Fonts | Unity default IMGUI font | Unity | No |

## References consulted
- Unity Manual: `Application.persistentDataPath`, `JsonUtility`, Unity Test Framework.
- Microsoft .NET docs: `System.Security.Cryptography.HMACSHA256`.
- OWASP MASVS: MASVS-STORAGE, MASVS-CODE (input validation).
