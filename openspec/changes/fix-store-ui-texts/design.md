# Design

## Context

All windows in this change are WPF windows created and shown on the app's or the wizard's UI (STA) thread. No Win32 or UI Automation API is added.

A probe of the wizard's Store-copy window in Ukrainian showed WPF UI 4.3's message box at its 450 px `MaxWidth`, with the footer split into equal button columns of 209 px. The "Відкрити «Установлені програми»" label needs 218 px plus the button's padding. The check box label, a plain string, didn't wrap and ran past the box. WPF UI sets the box's width once, in its `Loaded` handler, from a measure that ignores the footer's needs.

## Decisions

### D1. One fitting message box for the app and the wizard

`FittingMessageBox` moves from `Navpaky.App/Views` to `Navpaky.Ui`, which both the app and the wizard reference. After WPF UI's `Loaded` handler it sets `SizeToContent = WidthAndHeight`, so WPF measures the content and the button row on every pass. Its `MaxWidth` is 600. A plain-string content is shown as a wrapping `TextBlock` no wider than 426 px, WPF UI's 450 less the content margins, so a text-only message keeps its width and only a wide button row widens the box. `QuietMessage.Create` and the wizard's `StoreCopyWindow` build this box. Check box labels in `StoreConflictWindow` and `StoreCopyWindow` become wrapping `TextBlock`s as wide as the text above them.

Alternative rejected: raising `MaxWidth` on each window. WPF UI's own sizing still left the Ukrainian button 5 px short.

The test `TextFit` walks a shown box's visual tree and reports every `TextBlock` narrower or shorter than its text, or cut by an ancestor's bounds. It runs for the windows in this change, in English and Ukrainian.

### D2. The quick panel's current-app row is the app's name

`QuickPanelViewModel.CurrentAppText` returns the name itself. The `QuickCurrentApp` resource ("In {0}") goes.

### D3. Installer Copy in user-facing texts only

The glossary gets **Installer Copy**: the installed Navpaky that NavpakySetup puts on the PC, per-user or for all users, as opposed to the Store copy. User-facing texts say "the installer copy" and "Navpaky from the installer" in English, and «копія з інсталятора» and «Navpaky з інсталятора» in Ukrainian, which matches the installer's own word «інсталятор». Code identifiers (`GitHubCopy`, `RemoveGitHubCopyAsync`), log lines and spec prose that describe the release channel keep "GitHub": they name the channel the build comes from, not text the user reads, and renaming them changes no behaviour.

URLs kept: `NavpakyUpdateManager.Repository` (the update feed, not shown), `InstallSource.ReleasesPage` (the button "Get the new version" opens it; the user needs it to get a newer all-users copy), and the font licence file's copyright line (licence text is kept verbatim).

### D4. The splash closes on time

The splash's only way to close was the fade animation's `Completed` event. WPF's animation clock runs from the render loop. When a layered window stops being rendered, which the lab saw right after sign-in and after the import restart (the card was stuck at its first frame, an empty caret, or at the greeting), `Completed` never fires and the topmost card stays. The frame timer is a `DispatcherTimer` and keeps running, so the close no longer waits for the animation: `Close` starts the fade and a `DispatcherTimer` that closes the window when the fade's time is up. Closing twice is harmless (`Finish` runs once).

The root cause, a render stall in the lab's session, is inferred from both stuck states. It can't be reproduced in a unit test. The test removes the fade animation once it starts, which is what a stalled render looks like to the code, and checks that the window still closes.
