# Proposal

## Why

The owner's by-hand lab run on the private Microsoft Store package 0.2.1.0 found UI defects to fix before v1.0.0 and before the Store listing goes public:

- In Ukrainian, the wizard's "Navpaky from the Microsoft Store is installed" window cuts off its check box label and its "Open Installed apps" button. The installed copy's notice about the Store copy cuts off the same button. WPF UI caps a message box at 450 px and gives each button an equal share of that width, which is too narrow for longer labels.
- The quick panel's current-app row reads "In {app}" ("У {app}" in Ukrainian, which is ungrammatical with a nominative app name).
- The app's texts name GitHub ("Remove the GitHub copy", "from the GitHub copy" and others). The owner wants no GitHub in the app's and the installer's user-facing texts.
- After sign-in and after the import restart, the launch splash (the card with the Language pill and the greeting or the empty caret) stayed on top of other windows instead of fading out after about three seconds.

## What Changes

- The message boxes in question size themselves to their content, up to a wider limit, so a long button label or check box label shows whole in every UI language. Plain text keeps WPF UI's text width, so the box grows only for its buttons.
- The quick panel shows just the current app's name.
- A new term, Installer Copy, replaces "GitHub copy" in every user-facing text, in English ("the installer copy") and Ukrainian ("копія з інсталятора"). Links the user needs (the release page that the "Get the new version" button opens) stay.
- The launch splash closes when its fade time is up, whether or not the fade animation reports that it has finished.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `store-package`: the conflict window's and the removal flow's quoted texts use the Installer Copy term; the Store-copy notice fits its texts.
- `install-wizard`: the Store-copy window fits its texts in every UI language.
- `tray-and-settings`: the quick panel shows the current app's name without a prefix.
- `app-lifecycle`: the splash disappears on time even when the fade animation never reports that it has finished.

## Impact

- `src/Navpaky.Ui` (the shared fitting message box, moved from `src/Navpaky.App/Views`), `src/Navpaky.App/Views/QuietMessage.cs`, `StoreConflictWindow.cs`, `src/Navpaky.Setup/Wizard/StoreCopyWindow.cs`, `src/Navpaky.App/Feedback/LaunchSplash.cs`, `src/Navpaky.App/ViewModels/QuickPanelViewModel.cs`, the app's `Strings*.resx` and `Strings.Designer.cs`, `GLOSSARY.md`, and tests in `tests/Navpaky.App.Tests` and `tests/Navpaky.Setup.Tests`.
- No new dependencies. Internal identifiers such as `GitHubCopy` stay (design D3).
