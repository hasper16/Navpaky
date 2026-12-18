# Tasks

## 1. Store startup update service (design D1)

- [x] 1.1 Write failing unit tests in `tests/Navpaky.App.Tests/Updates/StartupUpdatesTests.cs` proving `StartupUpdates.Create` returns `UnavailableUpdates` in Store mode and read-only portable mode without invoking the manager factory (when `VelopackLocator.IsCurrentSet` is false), and invokes it for all-users and writable non-Store modes; extract `StartupUpdates` in `src/Navpaky.App/Updates/StartupUpdates.cs`, update `App.StartUpdates()`, and guard `StartCloseForUpdate()` with `if (!store)` in `App.OnStartup`

## 2. StartupTask UI-thread affinity (design D2)

- [x] 2.1 Write a failing unit test in `tests/Navpaky.Win32.Tests/Store/PackagedSignInLaunchTests.cs` using a custom `SynchronizationContext` verifying `PackagedSignInLaunch.SetAsync(true)` invokes `IStartupTaskHandle.EnableAsync()` on the caller's `SynchronizationContext` after an async `ReadAsync()`; remove `.ConfigureAwait(false)` from `PackagedSignInLaunch.SetAsync` and `WindowsStartupTask.EnableAsync` / `DisableAsync`, keeping `.ConfigureAwait(false)` only in `WindowsStartupTask.ReadAsync()`

## 3. Verification

- [x] 3.1 Run `dotnet format Navpaky.slnx --verify-no-changes`, `dotnet build Navpaky.slnx -c Release`, `dotnet build src/Navpaky.App -c Release -p:StoreBuild=true`, and `dotnet test Navpaky.slnx -c Release --no-build`
- [x] 3.2 Run security review (`security-audit` guidance mode) on `git diff origin/main...HEAD`, push `change/fix-store-startup`, open the PR against `main`, and resolve all review threads
