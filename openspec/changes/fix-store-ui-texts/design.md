# Design

## Context

All windows in this change are WPF windows created and shown on the app's or the wizard's UI (STA) thread. No Win32 or UI Automation API is added.

A probe of the wizard's Store-copy window in Ukrainian showed WPF UI 4.3's message box at its 450 px `MaxWidth`, with the footer split into equal button columns of 209 px. The "Відкрити «Установлені програми»" label needs 218 px plus the button's padding. The check box label, a plain string, didn't wrap and ran past the box. WPF UI sets the box's width once, in its `Loaded` handler, from a measure that ignores the footer's needs.

## Decisions

### D1. One fitting message box for the app and the wizard

`FittingMessageBox` moves from `Navpaky.App/Views` to `Navpaky.Ui`, which both the app and the wizard reference. After WPF UI's `Loaded` handler it sets `SizeToContent = WidthAndHeight`, so WPF measures the content and the button row on every pass. Its `MaxWidth` is 600. The content has a fixed width, `FittingMessageBox.TextWidth` (426 px, WPF UI's 450 less the content margins): a plain-string content becomes a wrapping `TextBlock` of that width, and the Store windows' `StackPanel` gets that width, with the check box label a wrapping `TextBlock` inside it. Wrapping text never decides the box's width, because its measured width shifts with layout rounding and then needs one more line than the height allows. Only the button row, whose labels don't wrap, can widen the box. `QuietMessage.Create` and the wizard's `StoreCopyWindow` build this box.

Alternatives rejected: raising `MaxWidth` on each window (WPF UI's own sizing still left the Ukrainian button 5 px short), and letting wrapping text size the box (the first box of a test process came out a few pixels narrower than measured, and its last line was cut).

The test `TextFit` walks a shown box's visual tree, measures each `TextBlock` there, and reports every one narrower or shorter than its text, or cut by an ancestor's bounds. It runs for the windows in this change, in English and Ukrainian. In a test process the very first message box keeps a check box label measured before its text settings were final, so the app's fit test shows one box first. Whether a running app's first box does the same is left to the by-hand checks.

### D2. The quick panel's current-app row is the app's name

`QuickPanelViewModel.CurrentAppText` returns the name itself. The `QuickCurrentApp` resource ("In {0}") goes.

### D3. Installer Copy in user-facing texts only

The glossary gets **Installer Copy**: the installed Navpaky that NavpakySetup puts on the PC, per-user or for all users, as opposed to the Store copy. User-facing texts say "the installer copy" and "Navpaky from the installer" in English, and «копія з інсталятора» and «Navpaky з інсталятора» in Ukrainian, which matches the installer's own word «інсталятор». Code identifiers (`GitHubCopy`, `RemoveGitHubCopyAsync`), log lines and spec prose that describe the release channel keep "GitHub": they name the channel the build comes from, not text the user reads, and renaming them changes no behaviour.

URLs kept: `NavpakyUpdateManager.Repository` (the update feed, not shown), `InstallSource.ReleasesPage` (the button "Get the new version" opens it; the user needs it to get a newer all-users copy), and the font licence file's copyright line (licence text is kept verbatim).

### D4. The splash closes on time

The splash's only way to close was the fade animation's `Completed` event. WPF's animation clock runs from the render loop. When a layered window stops being rendered, which the lab saw right after sign-in and after the import restart (the card was stuck at its first frame, an empty caret, or at the greeting), `Completed` never fires and the topmost card stays. The frame timer is a `DispatcherTimer` and keeps running, so the close no longer waits for the animation: `Close` starts the fade and a `DispatcherTimer` that closes the window at twice the fade's length. `Finish` closes the window once, whichever comes first.

The root cause, a render stall in the lab's session, is inferred from both stuck states and can't be reproduced in a unit test: removing the fade from the window doesn't stop the fade's clock, so its `Completed` still fires, and a test can't stop WPF's render loop. The lab rerun after sign-in and after the import restart is the check.
