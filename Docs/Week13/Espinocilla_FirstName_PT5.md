# PT5 – Player Profile Service Component (Local Profile + Protected Save)

| Field | Value |
|---|---|
| Build version / commit ID | _fill in_ |
| Test device(s) | _e.g. Samsung A14, Android 14_ + Unity Editor (Windows 10) |
| Tester / date | _you_ / _date_ |

## 1. What was implemented

| Feature | File(s) |
|---|---|
| Create / select / delete local player profiles (max 5) | `Assets/Scripts/Data/SaveSystem.cs`, `Assets/Scripts/UI/GameUI.cs` (`DrawProfileSelect`) |
| Nickname validation (3–12 chars; letters incl. ñ, digits, space, `_`, `-`; duplicates refused) | `Assets/Scripts/Data/ProfileValidator.cs` |
| Per-profile stats, personal best, last 10 runs, local leaderboard | `SaveSystem.RecordRun()`, `Leaderboard()`, `GameUI.DrawLeaderboard()` |
| Protected save: HMAC-SHA256 signature, atomic write, `.bak` backup, corrupt-file recovery | `SaveSystem.Save()` / `Load()` / `TryReadFile()` |
| Defensive sanitising of every loaded value | `SaveSystem.Sanitize()`, `GameSettings.Sanitize()` |
| Sign out ("Change player"), reset scores, delete profile with confirmation | `GameUI` main menu / settings |
| Save on backgrounding / quit | `GameManager.OnApplicationPause/Quit` |

## 2. Security controls and how to explain them

1. **No secrets in source.** There are no API keys. The HMAC key is computed at runtime from the device identifier, so it is never committed or saved. _Show `.gitignore` and run `git grep -i "key\|password\|secret"` as evidence._
2. **Integrity.** Each save is `{payload, mac}`. On load the MAC is recomputed and compared in constant time. If someone edits `bestScore` in the file, the MAC no longer matches and the save is rejected.
3. **Availability / recovery.** The game writes to a `.tmp` file first, then swaps it in, keeping the previous save as `.bak`. If the main file is bad, the backup is used. If both are bad, the game starts fresh and keeps the bad file.
4. **Authorization.** Profiles are selected by internal id from the device's own file. Only the active profile's record is updated, and unknown or deleted ids are refused.
5. **Input validation.** Nicknames are whitelisted by character class and length, which blocks markup, control characters and emoji.
6. **Privacy by design.** The game collects no real names, no network traffic and no analytics.

## 3. Security / functional tests

Automated tests: **Window > General > Test Runner > EditMode > Run All**. Screenshot the result and paste it here with a caption.

| ID | Case | Steps | Expected | Actual | Pass/Fail | Evidence |
|---|---|---|---|---|---|---|
| T13-01 | First launch | Clear app data → open game | Profile screen shown, no error | | | |
| T13-02 | Create valid profile | Type `Juan` → Create | Main menu "Hi, Juan!" | | | |
| T13-03 | Invalid input | Type `ab`, then `<b>hi</b>`, then empty | Clear error message each time, nothing created | | | |
| T13-04 | Duplicate name | Create `JUAN` when `Juan` exists | "already used" message | | | |
| T13-05 | Profile limit | Create 6th profile | Refused with message | | | |
| T13-06 | Records belong to the right player | Play as A, change player to B, play | A's and B's bests are separate in leaderboard | | | |
| T13-07 | Tampered save | Close game; edit `bestScore` in `patintero_save.json`; reopen | Edit rejected; backup restored; message shown | | | |
| T13-08 | Garbage save + backup | Replace both files with text; reopen | Fresh start, `.corrupt-*` kept, message shown | | | |
| T13-09 | Interrupted session | During a run press Home, then return | Game is paused; stats from earlier runs intact | | | |
| T13-10 | Sign-out / reset | Change player; Reset my scores; Delete profile | Each behaves as labelled; confirmation asked | | | |
| T13-11 | Secrets check | `git grep -inE "apikey|password|secret"` | No credentials found | | | |
| T13-12 | Automated suite | Test Runner → EditMode → Run All | All tests pass (record count) | | | |

> Save file location – Editor (Windows): `%USERPROFILE%\AppData\LocalLow\DefaultCompany\<productName>\`; Android: `/storage/emulated/0/Android/data/<package>/files/` (or menu **Patintero > Open save + performance folder** in the editor).

## 4. Failure evidence
_Paste captioned screenshots for T13-03, T13-07 and T13-08: state what was examined, the result, and why it matters._
