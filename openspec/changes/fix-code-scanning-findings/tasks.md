# Tasks

## 1. CodeQL configuration

- [x] 1.1 Add `.github/codeql/codeql-config.yml` (keeps `security-and-quality`, excludes
  `cs/unmanaged-code` and `cs/call-to-unmanaged-code` with a one-line reason naming ADR 0001) and
  point `init` at it; verify the PR's CodeQL C# run passes and its SARIF has no result for either
  rule.
- [x] 1.2 Analyze with `upload: failure-only` and `output: sarif-results`, drop results under any
  `obj/` folder with a PowerShell step that logs kept and dropped counts, upload the rest with
  `upload-sarif` under the same category; verify the PR's CodeQL job log shows dropped > 0 and the
  PR's code-scanning check lists no alert in an `obj/` path.

## 2. Code fixes

- [x] 2.1 Use `Path.Join` in `SettingsStore.cs` and `SettingsStoreTests.cs` (`cs/path-combine`);
  verify the Core tests pass.
- [x] 2.2 Declare the guard in `SingleInstanceGuardTests.ReleasedNameCanBeAcquiredAgain` and the
  flow in `TakeoverFlowTests.AnExitStopsARemovalThatHasNotStartedAndShowsNothing` with `using`
  (`cs/dispose-not-called-on-throw`; both `Dispose` calls are idempotent); verify the Win32 and
  App tests pass.

## 3. Reasoned dismissals

- [x] 3.1 Put a one-line why-comment on every deliberate `catch (Exception)` in `App.xaml.cs`,
  `Updates/**` and `MachineSetup.cs` that lacks one; verify Release build passes.
- [x] 3.2 Dismiss the 17 `cs/catch-of-all-exceptions` alerts as `won't fix` and the findings of
  design D4 as `false positive` or `won't fix`, each with its reason, via the REST API; verify
  every dismissal is listed in the PR body with alert number, file, line and reason.

## 4. Verification

- [x] 4.1 Run `dotnet build Navpaky.slnx -c Release` and `dotnet test Navpaky.slnx -c Release
  --no-build` at the head commit; verify both pass and record the SHA in the PR body.
- [ ] 4.2 List open alerts for the PR's merge ref; verify none remains except the ones fixed on
  `main` only by a run there, and record the counts in the PR body.

## Workflow follow-up

- After merge and the CodeQL run on `main`, list open alerts for `refs/heads/main`; expect 0.
- Archive the change on `chore/archive-fix-code-scanning-findings`.
