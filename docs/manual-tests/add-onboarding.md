# Desktop checks: add-onboarding

When the welcome opens, the first-start launch-at-sign-in default, the choices, the single-Layout notice, the one-time Undo tip, the location classifier, the install source and the executable watcher are covered by unit tests in `Navpaky.Core.Tests`, `Navpaky.Win32.Tests` and `Navpaky.App.Tests`. What needs the real app on a Windows desktop is checked by a tool; what needs a person is in the `add-onboarding` section of [deferred-by-hand.md](deferred-by-hand.md). Tick a task in `tasks.md` once all of its checks pass on the commit under review.

## Automated: `tools/Navpaky.DesktopChecks onboarding`

Needs the English (US) and Russian Layouts installed and a Debug build. Close every running Navpaky and input probe, then run from the repository root:

```bash
dotnet build && dotnet run --project tools/Navpaky.DesktopChecks -- onboarding
```

Do not touch the mouse or keyboard for about 2 minutes. The tool saves Navpaky's data files and start-at-sign-in entries, puts them back at the end, and starts the Debug app (`src/Navpaky.App/bin/Debug/net11.0-windows/Navpaky.App.exe --check-ui`) with no settings, as at a first start. In this mode the app writes what its tray, indicator, sound and Undo tip did to `%LOCALAPPDATA%\Navpaky\check-ui.txt` and takes the commands `open-settings`, `open-welcome` and `quit` from `check-ui-command.txt` in place of clicks on its tray menu. The tool's own worker only watches Layout changes; the app corrects. The tool reads and presses the welcome window's controls through UI Automation, types only the spec's Word "ghbdtn", and prints one ✅ or ❌ line per check, a summary, and exit code 1 when any check fails. Output carries booleans, counts and codes only, never text.

The data files of Navpaky that a run changes are put back once the app has exited; after a run that was stopped half-way use `restore-data` or `discard-data` ([how](add-keyboard-capture-and-layouts.md)).

| Task | What the tool checks |
|---|---|
| 1.1 | With no settings the welcome window opens at start |
| 2.2 | After switching the try-it field to English (US), "ghbdtn" + Space becomes "привет ", the confirmation appears, the app counts one Correction and shows no Undo tip |
| 1.1 | Done closes the window, `settings.json` gets `"welcomeCompleted": true`, and start at sign-in is on (no switch was touched) |
| 2.4 | The tray command opens the welcome window again, without the earlier confirmation |
| 2.5 | The first Correction in the tool's test window shows the Undo tip; the next Correction does not |
| 1.1 | After Quit and a new start, no welcome window opens |
| 3.2 | A copy of the Debug build started from `%TEMP%`, whose executable is then renamed, shows the "Navpaky's files were moved or deleted" notice within 10 s |

Since this change, the `tray-and-settings` set and the watchdog checks of the default set start the app with the welcome marked completed, so the welcome window does not take the front from their test windows.

Last run: 9 of 9 at 499ee1d on the owner's desktop, 2026-12-26 (Debug build; English (US), Ukrainian (Enhanced) and Russian Layouts; Firefox as default browser, Windows Terminal as default console) in 27 s; the input-language list and Navpaky's data files with their access rights unchanged, the start-at-sign-in entry present, nothing left running. An invented word-analysis log came back as it was.

Run before: 9 of 9 at 3530f7a on the owner's desktop, 2026-12-26 (Debug build; English (US), Ukrainian (Enhanced) and Russian Layouts; Firefox as default browser, Windows Terminal as default console) in 27 s; the input-language list unchanged, nothing left running. At that commit the tool did not yet put back `stats.json`, where the app counts the tool's Words; it was put back by hand from a copy.

Earlier run: 9 of 9 at 812c1f2 on the owner's desktop; `tray-and-settings` 10 of 10 and the default set 36 of 36 on the same commit.

## By hand

The temporary-location warning skips Debug builds (design D4), so it is checked by hand with a Release build: see the `add-onboarding` section of [deferred-by-hand.md](deferred-by-hand.md).
