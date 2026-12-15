# Proposal

## Why

The owner requires zero open code-scanning alerts on `main` before the first public release. On
2026-12-15 CodeQL reports 720 open alerts on `main`: 590 come from generated code (`obj/**`:
XAML `*.g.cs`, `RegexGenerator.g.cs`, CsWin32 output, xUnit entry points), 75 flag P/Invoke calls
that are the chosen design (ADR 0001, CsWin32), and 50 are real code-quality findings in
hand-written code. None carries a security severity. The noise hides any future real finding.

## What Changes

- CodeQL results for generated files (anything under an `obj/` folder) are removed from the SARIF
  before upload, so their alerts close as fixed. `paths-ignore` does not apply to C# built with
  `build-mode: manual`, so the workflow uploads a filtered SARIF itself.
- A CodeQL config file excludes the two informational interop queries `cs/unmanaged-code` and
  `cs/call-to-unmanaged-code` with a reason that points to ADR 0001. No security query is excluded.
- The real findings in `src/**`, `tests/**` and `tools/**` are fixed without behavior change where
  a fix applies (`Path.Combine` with a rooted part, objects not disposed on throw). A finding the
  rule cannot model (a `using` for a field or a handed-over handle, a needed upcast, an obsolete
  call with no successor) is dismissed with its reason.
- A catch of all exceptions that is a deliberate fail-safe (a best-effort step that must never stop
  Navpaky or the setup) stays, gets a one-line why-comment, and its alert is dismissed as
  `won't fix` with that reason. Every dismissal is listed in the PR body.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `agent-dev-tooling`: adds the CodeQL analysis gate: generated code is out of the results, the
  interop queries are excluded with a recorded reason, and `main` has no open alert before a release.

## Impact

- `.github/workflows/codeql.yml`, new `.github/codeql/codeql-config.yml`.
- Code fixes in `src/Navpaky.App` (`App.xaml.cs`, `Updates/**`, `Feedback/SwitchSoundPlayer.cs`),
  `src/Navpaky.Setup/Install/MachineSetup.cs`, `src/Navpaky.Core/SettingsStore.cs`,
  `src/Navpaky.Win32` (`SingleInstanceGuard.cs`, `OtherSessions.cs`, `Keyboard/InputHook.cs`,
  `Updates/Authenticode.cs`), `tools/Navpaky.DesktopChecks/HostWindow.cs` and the tests named by the
  alerts. `Updates/**` waits for the release-without-code-signing change to merge.
- No runtime behavior, dependency or user-visible text changes.
