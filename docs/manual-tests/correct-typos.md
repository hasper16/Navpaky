# Desktop checks: correct-typos

Which Words are corrected, the engine's order of Decisions, Undo, the settings and the counter are covered by unit tests; how often typos and right Words are changed is measured by `tools/Navpaky.Accuracy --typos` ([accuracy](../accuracy.md)). What needs a real Windows desktop is checked by a tool.

## Automated: `tools/Navpaky.DesktopChecks typo-correction`

Needs the English (US) and Russian Layouts installed. Close every running Navpaky, then run from the repository root (Debug build, the default):

```bash
dotnet run --project tools/Navpaky.DesktopChecks -- typo-correction
```

Do not touch the mouse or keyboard for about 2 minutes. The tool runs Navpaky's worker in its own process and changes the settings in memory only. It types the spec's example Words into its own test window and into Notepad on an empty file in the temp folder. It prints one ✅ or ❌ line per check, a summary, and exit code 1 when any check fails; output never carries text.

| Check | What the tool expects |
|---|---|
| Switched off | "the wrold" + Space stays |
| Trigger Keys | Space gives "the world "; Tab gives "the world" and then moves the focus; Enter leaves the typo, although it is a Trigger Key |
| The Word before | "wrold" as the first Word stays; a click between "the " and "wrold" makes it stay too |
| Wrong-layout Word | with the typo switches on, "ghbdtn" + Space still gives "привет " and the Layout Russian |
| Notepad | Space gives "the world " |
| Undo | Ctrl+Z and a double tap of Shift each restore the typed text and record one Undo; the same typo typed again stays |
| Everywhere | English (US) stays the Layout after each Typo Correction and Undo; the clipboard is untouched |

Last run: 13 of 13 at 499ee1d on the owner's desktop, 2026-12-26, in 54 s (English (US), Ukrainian (Enhanced) and Russian Layouts); the input-language list and the clipboard unchanged, nothing left running. The rule for typing a dropped Word again ([here](add-auto-correction.md)) came after that run.

## By hand

See the `correct-typos` section of [deferred-by-hand.md](deferred-by-hand.md).
