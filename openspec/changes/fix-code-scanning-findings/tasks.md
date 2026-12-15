# Tasks

## 1. CodeQL configuration

- [ ] 1.1 Add `.github/codeql/codeql-config.yml` (keeps `security-and-quality`, excludes
  `cs/unmanaged-code` and `cs/call-to-unmanaged-code` with a one-line reason naming ADR 0001) and
  point `init` at it; verify the PR's CodeQL C# run passes and its SARIF has no result for either
  rule.
- [ ] 1.2 Analyze with `upload: failure-only` and `output: sarif-results`, drop results under any
  `obj/` folder with a PowerShell step that logs kept and dropped counts, upload the rest with
  `upload-sarif` under the same category; verify the PR's CodeQL job log shows dropped > 0 and the
  PR's code-scanning check lists no alert in an `obj/` path.

## 2. Disposal and small findings

- [ ] 2.1 Fix `cs/missed-using-statement` in `src/Navpaky.App/App.xaml.cs`,
  `src/Navpaky.Win32/Keyboard/InputHook.cs`, `src/Navpaky.Win32/OtherSessions.cs`,
  `tools/Navpaky.DesktopChecks/HostWindow.cs` and the two `tests/Navpaky.App.Tests/Updates/` tests;
  verify Release build and all tests pass.
- [ ] 2.2 Fix `cs/dispose-not-called-on-throw` (`SingleInstanceGuard.cs` and its test,
  `TakeoverFlowTests.cs`) and `cs/local-not-disposed` (`ConsentGateTests.cs`); verify Release build
  and the Win32 and App tests pass.
- [ ] 2.3 Fix `cs/path-combine` (`SettingsStore.cs`, `SettingsStoreTests.cs`), `cs/useless-upcast`
  (`DuplicateOfferWindowTests.cs`) and `cs/linq/missed-where` (`SwitchSoundPlayer.cs`); verify the
  Core and App tests pass, with a Core test for the settings path if its value could change.
- [ ] 2.4 Replace the obsolete calls in `src/Navpaky.Win32/Updates/Authenticode.cs` and
  `tests/Navpaky.App.Tests/Updates/NavpakyPublisherTests.cs` with their documented successors;
  verify the signature tests pass.

## 3. Catches of all exceptions

- [ ] 3.1 For each of the 17 `cs/catch-of-all-exceptions` sites (`App.xaml.cs`, `Updates/**`,
  `MachineSetup.cs`), narrow the catch where the exception set is documented, with a test for the
  failing path; verify App and Setup tests pass.
- [ ] 3.2 For each remaining deliberate fail-safe, make sure a one-line why-comment sits on the
  catch and dismiss its alert as `won't fix` with that reason via the REST API; verify every
  dismissal is listed in the PR body with alert number, file, line and reason.

## 4. Verification

- [ ] 4.1 Run `dotnet build Navpaky.slnx -c Release` and `dotnet test Navpaky.slnx -c Release
  --no-build` at the head commit; verify both pass and record the SHA in the PR body.
- [ ] 4.2 List open alerts for the PR's merge ref; verify none remains except the ones fixed on
  `main` only by a run there, and record the counts in the PR body.

## Workflow follow-up

- After merge and the CodeQL run on `main`, list open alerts for `refs/heads/main`; expect 0.
- Archive the change on `chore/archive-fix-code-scanning-findings`.
