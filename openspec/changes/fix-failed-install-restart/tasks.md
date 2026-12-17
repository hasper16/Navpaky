# Tasks

## 1. Running copy (design D1, D2)

- [ ] 1.1 Add `IRunningCopy` (`Runs(root)`, `Start(root)`) and `RunningCopy` in `src/Navpaky.Setup/Install/`: `Runs` lists `Navpaky.App` processes of this session under the root through `ProcessFacts.ImagePath`; `Start` starts `<root>\current\Navpaky.App.exe` and returns `false` without starting when elevated, when the file is missing or when starting throws; failing tests first in `tests/Navpaky.Setup.Tests/RunningCopyTests.cs` (elevated starts nothing, missing file starts nothing, path-under-root check, an empty root runs nothing); verify `dotnet test tests/Navpaky.Setup.Tests` passes

## 2. Wizard starts it again (design D1, D2)

- [ ] 2.1 `WizardViewModel` takes an `IRunningCopy`, notes `Runs(Folder.Folder)` right before `RunSetup`, and after `Settle` of a failure other than `MayStillRun` and `DataNotRestored` calls `Start` when it ran before and runs no more; `RestartNote` is `InstallRestarted`, `InstallNotRestarted` or null; failing tests first in `WizardViewModelTests` with a fake running copy (stopped and failed → started and note; elevated fake refusing → not-restarted note; not running before → nothing; still running → nothing; `MayStillRun` and `DataNotRestored` → nothing; success → nothing; all-users mode → started for the all-users root); verify `dotnet test tests/Navpaky.Setup.Tests` passes
- [ ] 2.2 Show `RestartNote` below the failure text in `WizardWindow`, add `InstallRestarted` and `InstallNotRestarted` in English and Ukrainian, pass `RunningCopy` in `App.xaml.cs`; failing test first in `WizardWindowTests` (the note shows on the failure page and is hidden without one) and the translation completeness tests; verify `dotnet test tests/Navpaky.Setup.Tests` passes
- [ ] 2.3 Append the by-hand checks with a really locked install root (per-user and all-users, unelevated and "Run as administrator") to `docs/manual-tests/deferred-by-hand.md` under `## fix-failed-install-restart`; verify the checklist covers every scenario of the new requirement (by-hand run deferred to `deferred-by-hand.md`)

## 3. Verification

- [ ] 3.1 Run `dotnet build Navpaky.slnx -c Release` and `dotnet test Navpaky.slnx -c Release --no-build` at the final head and record the SHA and results in the PR body
- [ ] 3.2 Run `/ponytail-review branch` and a `security-audit` guidance-mode review of `git diff origin/main...HEAD` (installer; process execution); record the `## Security review` block in the PR body
