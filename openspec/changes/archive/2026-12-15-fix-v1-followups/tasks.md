# Tasks

## 1. Removal messages fit and warn (design D1, D2)

- [x] 1.1 Add `FittingMessageBox` (`src/Navpaky.App/Views/`) that keeps WPF-UI's style and sets `SizeToContent = Height` after WPF-UI's `OnLoaded`; failing test first in `tests/Navpaky.App.Tests/Views/FittingMessageBoxTests.cs` that shows the box off-screen with texts of many lengths in English and Ukrainian and asserts that the content gets at least the height its text needs; verify `dotnet test tests/Navpaky.App.Tests` passes
- [x] 1.2 Add `PortableRemovalDialog` choosing the confirmation text by `PortableDataChoice` (`Profile` and `null` → new `PortableRemoveDataConfirmProfile` warning that an installed Navpaky on this PC keeps its data in the same place and loses it too; `Beside` → `PortableRemoveDataConfirm`), with English and Ukrainian strings; use it and `FittingMessageBox` for both removal messages in `App.xaml.cs`; failing tests first in `tests/Navpaky.App.Tests/Views/PortableRemovalDialogTests.cs` and the translation completeness tests; verify `dotnet test tests/Navpaky.App.Tests` passes
- [x] 1.3 Append the by-hand look at 100%, 125% and 150% scale, in English and Ukrainian, for both storage choices to `docs/manual-tests/deferred-by-hand.md` under `## fix-v1-followups`; verify the checklist names every case the spec's scenarios list (by-hand run deferred to `deferred-by-hand.md`)

## 2. Language changes off the UI thread (design D3)

- [x] 2.1 `Localizer.Follow` runs `show` on the view's dispatcher when the change comes from another thread; failing test first in `tests/Navpaky.Setup.Tests/WizardWindowTests.cs`: with a wizard window open on the STA thread, `Localizer.Instance.Use` from the test thread does not throw, and the window shows the new language once its dispatcher runs; verify `dotnet test tests/Navpaky.Setup.Tests` passes, and passes again with `WizardViewModelTests` run right after `WizardWindowTests` 10 times in a row

## 3. Debug build in CI (design D4)

- [x] 3.1 Add a `debug-build` job to `.github/workflows/ci.yml` (checkout without credentials, setup-dotnet from `global.json`, `dotnet build -c Debug`, no tests); verify the job passes on the PR and `dotnet build Navpaky.slnx -c Debug` passes locally (local Debug build passed; the PR run of the job is checked before ready)

## 4. Verification

- [x] 4.1 Run `dotnet build Navpaky.slnx -c Release` and `dotnet test Navpaky.slnx -c Release --no-build` at the final head and record the SHA and results in the PR body
- [x] 4.2 Run `/ponytail-review branch` and a `security-audit` guidance-mode review of `git diff origin/main...HEAD` (CI and dependencies area); record the `## Security review` block in the PR body
