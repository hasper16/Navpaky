# Design

## Context

`Program.Main` checks `PackageIdentity.Current()` before anything else and skips `VelopackApp.Build().Run()` when `Mode.IsStore` is true, leaving `VelopackLocator.IsCurrentSet` false. `App.OnStartup` then runs on the WPF UI STA thread and calls `StartUpdates()` and `StartCloseForUpdate()`. Previously `StartUpdates()` called `NavpakyUpdateManager.FromReleases()` unconditionally before checking `Program.Mode.IsStore` or `_isPortable && !_portableCanUpdate`, which constructed `Velopack.UpdateManager` with a null locator and threw `InvalidOperationException` when `VelopackLocator.Current` was read.

For launch at sign-in in the Store build (`add-store-package` Design D3), `App` invokes `PackagedSignInSync.ApplyAsync` on the WPF UI STA thread (`SynchronizationContext.Current` is the dispatcher's context). `PackagedSignInLaunch.SetAsync` and `WindowsStartupTask.EnableAsync` / `DisableAsync` previously awaited with `.ConfigureAwait(false)`, discarding the UI `SynchronizationContext` before calling `Windows.ApplicationModel.StartupTask.RequestEnableAsync()` and `Disable()`. Meanwhile `App.ReadSignIn()` calls `PackagedSignInLaunch.ReadAsync().GetAwaiter().GetResult()` synchronously on the UI thread at startup and when opening Welcome.

No Win32 or UI Automation APIs are added by this change.

## Decisions

### D1. Defer `NavpakyUpdateManager` construction to non-Store updatable modes

Extract update-service creation into `StartupUpdates.Create(...)` (`src/Navpaky.App/Updates/StartupUpdates.cs`). Given `isStore`, `isMachineInstall`, `isReadOnlyPortable`, and `Func<NavpakyUpdateManager> createManager`:

- When `isStore` is true, return `new UnavailableUpdates()` immediately without invoking `createManager`.
- When `isMachineInstall` is true, invoke `createManager()` and return `new AllUsersUpdates(manager)`.
- When `isReadOnlyPortable` is true, return `new UnavailableUpdates()` immediately without invoking `createManager`.
- Otherwise, invoke `createManager()` and return `new VelopackUpdates(...)`.

`App.StartUpdates()` passes a factory method that wraps `NavpakyUpdateManager.FromReleases()` (plus the `#if DEBUG` `--update-feed` override). In `App.OnStartup`, `StartCloseForUpdate()` is guarded with `if (!store)` alongside `StartLocationChecks()`.

### D2. Keep UI STA `SynchronizationContext` for startup-task mutations

Remove `.ConfigureAwait(false)` from all awaits in `PackagedSignInLaunch.SetAsync` (`src/Navpaky.Win32/Store/PackagedSignInLaunch.cs`) and `WindowsStartupTask.EnableAsync` / `DisableAsync` (`src/Navpaky.App/Store/WindowsStartupTask.cs`). Every continuation during `SetAsync` then posts back to the caller's `SynchronizationContext`, so `StartupTask.GetAsync`, `StartupTask.RequestEnableAsync()`, and `StartupTask.Disable()` run on the UI STA thread.

Keep `.ConfigureAwait(false)` in `WindowsStartupTask.ReadAsync()`, because `App.ReadSignIn()` blocks on `_packagedSignIn.ReadAsync().GetAwaiter().GetResult()` on the UI thread and awaiting without `.ConfigureAwait(false)` there would deadlock on the dispatcher context. When `SetAsync` awaits `_task.ReadAsync()` without `.ConfigureAwait(false)`, `SetAsync`'s own continuation still returns to the UI `SynchronizationContext`.
