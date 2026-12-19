# Tasks

## 1. Message boxes fit their labels (design D1)

- [x] 1.1 Failing test first: `tests/Navpaky.Setup.Tests/StoreCopyWindowFitTests.cs` with the shared `TextFit` helper shows the wizard's Store-copy window in en and uk and finds no clipped label; move `FittingMessageBox` to `src/Navpaky.Ui`, fitting width and height with `MaxWidth` 600 and plain text kept at 426 px; build `StoreCopyWindow` on it with a wrapping check box label. Verify: the new test, `FittingMessageBoxTests` and `StoreCopyWindowTests` pass
- [x] 1.2 Failing test first: `tests/Navpaky.App.Tests/Views/QuietMessageFitTests.cs` (linking `TextFit`) shows the Store conflict window (per-user and all-users) and the Store-copy notice in en and uk and finds no clipped label; build `QuietMessage` on the fitting box and give `StoreConflictWindow` a wrapping check box label. Verify: the new test, `DuplicateOfferWindowTests` and `StoreConflictWindowTests` pass

## 2. Quick panel current app (design D2)

- [x] 2.1 Failing test first: a `QuickPanelViewModel` test expects the current-app text to equal the app's name in en and uk; return the name and delete `QuickCurrentApp` from both resx files and `Strings.Designer.cs`. Verify: `QuickPanelViewModelTests` pass

## 3. No GitHub in user-facing texts (design D3)

- [x] 3.1 Add **Installer Copy** to `GLOSSARY.md`; failing test first: a resource test asserts that no en or uk string of the app and the wizard contains "GitHub"; reword the nine app strings in both languages (the build regenerates `Strings.Designer.cs`). Verify: the new test passes and the 1.2 fit test still passes with the new labels

## 4. Splash closes on time (design D4)

- [x] 4.1 Close the splash through a `DispatcherTimer` at twice the fade's length as well as on the fade's end, once only. No honest unit test exists: removing the fade from the window doesn't stop its clock, so `Completed` still fires, and a stalled render can't be made in a test (design D4). Verify: `SplashScriptTests` pass; the stuck splash after sign-in and after the import restart is a by-hand check deferred to `deferred-by-hand.md`

## 5. Verification

- [x] 5.1 Run `dotnet build Navpaky.slnx -c Release` and `dotnet test Navpaky.slnx -c Release --no-build`; append this change's by-hand checks (Ukrainian windows in the lab, splash after sign-in and after import, quick panel row) to `docs/manual-tests/deferred-by-hand.md`. Verify: both commands pass at the head commit
