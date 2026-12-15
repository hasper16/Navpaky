# Design

## Context

See `proposal.md` (Why).

- The confirmation is a WPF-UI 4.3.0 `MessageBox` built in `App.ConfirmAndRemovePortableData`. On `Loaded`, WPF-UI's `ResizeToContentSize` sets an explicit `Height` from the root's `DesiredSize`, once, with no slack. A probe on the test UI thread (200% scale) found that for 18 of 48 English and 14 of 53 Ukrainian text lengths, the text then gets 0.24 DIP less height than it needs, so its last line is cut. WPF turns an explicit `Height` into whole device pixels and lays the parts out with layout rounding, so the deficit, and how much of a line it hides, depends on the display scale and the text.
- With profile storage, a portable run's `DataFolders` are `%APPDATA%\Navpaky` and `%LOCALAPPDATA%\Navpaky` (`PortableStartup.FallbackToProfile` → `DataFolders.Resolve`). That is exactly what an installed copy uses for this user, per-user or all-users (`DataFolders.ForCurrentUser`). The installed copy's program folder (`%LOCALAPPDATA%\navpaky-app` or Program Files) and its startup entry are not touched. With "Next to Navpaky", data is `<root>\data` only.
- `Localizer.Follow(view, show)` subscribes `show` to `Localizer.Instance.PropertyChanged` on `Loaded` and unsubscribes on `Unloaded`. `Window.Close()` only queues `Unloaded` on the dispatcher. A probe showed the handler still subscribed right after `Close()`, released only after a dispatcher flush. `WizardViewModel.Language` calls `Localizer.Instance.Use` on the calling thread, which in `WizardViewModelTests` is the xUnit thread. So when that test runs right after a `WizardWindowTests` test, before the STA thread has run the queued `Unloaded`, `show` runs on the xUnit thread against an STA window, and the test fails with the cross-thread `InvalidOperationException`.
- `ci.yml` has one `build` job (Release build, tests, accuracy, publish smoke) on `windows-latest`.

## Goals / Non-Goals

**Goals:** no cut-off text in the removal messages at any scale; an accurate warning with profile storage; a Debug compile in CI; isolated wizard tests without retries.

**Non-Goals:** resizing WPF-UI message boxes elsewhere in the app (`QuietMessage`, the install question), which show short texts; they can adopt the same type later. Changing the Settings hint texts. Making the Debug job required (the orchestrator decides). Running tests in Debug.

## Decisions

### D1. A message box that sizes its height to its content

Add `FittingMessageBox : Wpf.Ui.Controls.MessageBox` in `src/Navpaky.App/Views/`. It takes WPF-UI's style (`SetResourceReference(StyleProperty, typeof(MessageBox))`, since a derived type has no default style) and overrides `OnLoaded`: after `base.OnLoaded()` (which sets the width, clamped to 450, and centres the box) it sets `SizeToContent = Height`. WPF then measures the content at the final width on every layout pass and sizes the window to it, rounding up to whole device pixels, so the text always gets its full height. All of this runs on the UI thread in `Loaded`. The probe found no short cases after the change.

*Alternatives:* a few DIP of bottom slack (guesses at a number that may not hold at every scale or font); rounding `Height` up to device pixels by hand (fixes the window size but not layout rounding inside the template); a `ScrollViewer` (hides text behind a scroll bar in a confirmation).

### D2. Confirmation text by data location

`PortableRemovalDialog.Confirm(PortableDataChoice? choice)` returns the `FittingMessageBox` for the confirmation. `Profile` (also the read-only fallback) uses the new string `PortableRemoveDataConfirmProfile`, which adds the warning about the installed copy. `Beside` keeps `PortableRemoveDataConfirm`. `null`, a choice with no data location, cannot reach this action, and gets the profile text, the safe side. The "could not delete" message uses `FittingMessageBox` too. English and Ukrainian strings, the two UI languages.

### D3. `Localizer.Follow` runs on the view's thread

`Follow`'s handler calls `show()` directly when `view.Dispatcher.CheckAccess()`. Otherwise it queues `show` with `view.Dispatcher.BeginInvoke`, the same way WPF bindings marshal a property change from another thread. A queued refresh that reaches a closed window only sets texts on it. `BeginInvoke`, not `Invoke`, so a language change from a thread the UI thread is waiting on cannot deadlock. This fixes the cause for every view, so the tests need no ordering, flushing or retries.

*Alternative:* flush the STA dispatcher in `WizardWindowTests.Dispose`. That hides the race in one fixture, and any future test or code path that changes the language off the UI thread would hit it again.

### D4. Debug build job

A separate `debug-build` job in `ci.yml`: checkout, setup-dotnet from `global.json`, `dotnet build -c Debug` (restore included), no tests, same `permissions: contents: read` and `persist-credentials: false`. A separate job runs in parallel with `build` and shows up as its own check, so the Release job's run time and the required check's name stay as they are.

## Risks / Trade-offs

- [`SizeToContent` set after WPF-UI has centred the box moves its bottom edge by a fraction of a pixel] → The change is below one line, so the box still looks centred.
- [A later WPF-UI version changes `OnLoaded`] → The fit test fails then, since it measures the real template.
- [The Debug job costs a second Windows runner per push] → It is about one build of runner time, and it runs in parallel.
