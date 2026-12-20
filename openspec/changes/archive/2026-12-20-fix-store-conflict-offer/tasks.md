# Tasks

## 1. Offer before Welcome on the first start (design D1, D2)

- [x] 1.1 Failing tests first in `tests/Navpaky.App.Tests/Updates/StoreConflictTests.cs`: with Welcome due, `Start(openWelcome)` asks at once without waiting 30 s and opens Welcome only after "Not now"; opens Welcome at once when nothing is found or a wait is set; opens Welcome when the offer fails; doesn't open Welcome after "Remove"; `Start()` keeps the 30-second delay. Add `Start(Action? openWelcome)` to `StoreConflict`. Verify: `StoreConflictTests` pass
- [x] 1.2 In `App.xaml.cs`, open Welcome at start only when `StoreConflict` doesn't take it over (not the Store copy, or elevated), pass `OpenWelcome` when Welcome is due, and open Welcome after the remove flow returns without a restart while Welcome is still due. Verify: the Release build passes; the first-start order is a by-hand check deferred to `deferred-by-hand.md`

## 2. Window comes to the front (design D3)

- [x] 2.1 Failing tests first in `tests/Navpaky.App.Tests/Views/StoreConflictWindowTests.cs`: `StoreConflictWindow.Present` flashes only when activation is refused. Add `TaskbarButton.Flash` (`FlashWindowEx`, `FLASHW_ALL | FLASHW_TIMERNOFG`) to `src/Navpaky.Win32` and `NativeMethods.txt`, and call `Present` from `AskAsync` once the window has rendered. Verify: `StoreConflictWindowTests` and `QuietMessageFitTests` pass; the foreground and the flash are by-hand checks deferred to `deferred-by-hand.md`

- [x] 2.2 Failing test first in `StoreConflictWindowTests`: the shown window's "Remove the installer copy" button is not the default; clear `IsDefault` on the window's buttons once loaded. Verify: `StoreConflictWindowTests` pass; Enter in the real window is a by-hand check deferred to `deferred-by-hand.md`

## 3. Verification

- [x] 3.1 Append this change's by-hand checks (first Store start beside an Installer Copy: window in front before Welcome in the same session, Welcome after "Not now", no Welcome after an import, flash when the foreground is refused) to `docs/manual-tests/deferred-by-hand.md`; run `dotnet build Navpaky.slnx -c Release` and `dotnet test Navpaky.slnx -c Release --no-build`. Verify: both commands pass at the head commit
