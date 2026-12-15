# Proposal

## Why

`add-portable-zip` (V1) left three follow-ups. Its "Remove data from this PC" confirmation can cut off its last line of text, and with profile storage it does not say that an installed Navpaky of the same user loses its data too, although the folders are shared. CI builds only Release, so a break in Debug-only code (fixed in `9bbe909`) reaches `main` unnoticed. And `WizardViewModelTests.TheInstallRunsInTheChosenMode` failed once on a cross-thread error caused by another test's wizard window.

## What Changes

- The "Remove data from this PC" confirmation sizes itself to its text, so no line is cut off at any display scale or UI language. Its follow-up message about folders it could not delete uses the same sizing.
- With profile storage, the confirmation warns that an installed Navpaky on this PC keeps its data in the same folders and loses it too. With storage next to Navpaky, it keeps today's text. Both are in English and Ukrainian.
- CI gets a cheap Debug build job (build only, no tests) beside the Release job. Required checks stay as they are.
- `Localizer.Follow` runs a view's text refresh on the view's own thread when the language changes on another thread, as WPF bindings already do. This removes the cross-thread failure between the wizard's view-model and window tests without retries.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `tray-and-settings`: requirement "Remove data from this PC" adds that the confirmation shows its whole text and, with profile storage, warns about the installed copy's shared data.

## Impact

- `src/Navpaky.App`: the confirmation dialog in `App.xaml.cs`, a dialog type in `Views/`, `Strings.resx`, `Strings.uk.resx`.
- `src/Navpaky.Ui/Localizer.cs`: `Follow` marshals to the view's dispatcher.
- `.github/workflows/ci.yml`: a new `debug-build` job.
- Tests: `tests/Navpaky.App.Tests` (dialog text and fit), a `Localizer` cross-thread test.
- No new dependencies. No change to stored data or to what removal deletes.
