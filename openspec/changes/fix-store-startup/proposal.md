# Proposal

## Why

- During check 7.1, the Microsoft Store `0.2.0.0` package crashed on startup with `System.InvalidOperationException: No VelopackLocator has been set`. `Program.Main` skips `VelopackApp.Build().Run()` in packaged mode, leaving `VelopackLocator` unset, but `App.StartUpdates()` unconditionally calls `NavpakyUpdateManager.FromReleases()` before checking `Program.Mode.IsStore` (or read-only portable mode). `App.OnStartup` also calls `StartCloseForUpdate()` without checking `!store`.
- In `PackagedSignInLaunch.SetAsync` and `WindowsStartupTask.EnableAsync` / `DisableAsync`, `.ConfigureAwait(false)` drops the caller's UI STA `SynchronizationContext` after an asynchronous await, allowing `StartupTask.RequestEnableAsync()` and `Disable()` to execute off the UI thread in violation of `add-store-package` Design D3.

## What Changes

- Extract update-service selection into `StartupUpdates` and update `App.StartUpdates()` so Store mode and read-only portable mode return `UnavailableUpdates` without calling `NavpakyUpdateManager.FromReleases()` or touching `VelopackLocator`.
- Guard `StartCloseForUpdate()` with `if (!store)` in `App.OnStartup`.
- Remove `.ConfigureAwait(false)` from `PackagedSignInLaunch.SetAsync` and `WindowsStartupTask.EnableAsync` / `DisableAsync` so startup-task mutations resume on the caller's UI STA `SynchronizationContext`, keeping `.ConfigureAwait(false)` only in `WindowsStartupTask.ReadAsync()` where `App.ReadSignIn()` blocks synchronously at startup.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `store-package`: "Packaged mode" makes explicit that packaged startup initializes no Velopack update manager and requires no `VelopackLocator`.

## Impact

- `src/Navpaky.App/App.xaml.cs`, `src/Navpaky.App/Updates/StartupUpdates.cs`, `src/Navpaky.App/Store/WindowsStartupTask.cs`, `src/Navpaky.Win32/Store/PackagedSignInLaunch.cs`, and unit tests in `tests/Navpaky.App.Tests` and `tests/Navpaky.Win32.Tests`.
- No new dependencies and no UI text changes.
