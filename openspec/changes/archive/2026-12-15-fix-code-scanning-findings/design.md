# Design

## Context

`.github/workflows/codeql.yml` runs `github/codeql-action` v4 with `queries: security-and-quality`
for `csharp` (`build-mode: manual`, `dotnet build -c Release`) and `actions` (`build-mode: none`).
For compiled languages built with `autobuild` or `manual`, CodeQL analyzes all code the build
compiled, and the config keys `paths` and `paths-ignore` have no effect (GitHub Docs, "Alerts found
in generated code" and "Workflow configuration options", fetched 2026-12-15). The generated files
(XAML `*.g.cs`, regex source generator, CsWin32, xUnit entry points) all sit under the projects'
`obj/` folders and must be compiled, so they cannot be left out of the build.

Alert counts on 2026-12-15 (open, `refs/heads/main`, 720 in all): 595 classified `generated`;
75 `cs/call-to-unmanaged-code` in hand-written code; 50 other hand-written findings, listed in
`tasks.md` groups 2–4.

No Win32 or UIA API is added or moved; no threading changes.

## Goals / Non-Goals

**Goals:** close every open alert on `main` by a fix, a config change with a written reason, or a
dismissal with a written reason; keep every security query running on hand-written code.

**Non-Goals:** changing runtime behavior; adding a third-party action; changing the Sonar setup.

## Decisions

### D1. Drop generated-code results from the SARIF before upload

`analyze` runs with `upload: failure-only` and `output: sarif-results`. A PowerShell step removes
every result whose first location's `artifactLocation.uri` matches `^(src|tests|tools)/[^/]+/obj/`
(a project's build output only), then
`github/codeql-action/upload-sarif@v4` uploads the filtered files with the same category
(`/language:<lang>`), so the analysis keeps matching the existing alerts and the dropped ones close
as fixed. `failure-only` still uploads debugging data when the job fails, which `never` would not.

Alternatives: `paths-ignore` (ignored for manual C# builds); not building generated code
(impossible: the app needs it); `advanced-security/filter-sarif` (a third-party action for a
ten-line filter); dismissing 595 alerts by hand (they reopen on each new generated file).

### D2. Exclude the two interop queries in a config file

`.github/codeql/codeql-config.yml` keeps `security-and-quality` and adds `query-filters` that
exclude `cs/unmanaged-code` and `cs/call-to-unmanaged-code`, with a comment: P/Invoke through
CsWin32 is the chosen design (ADR 0001, `NativeMethods.txt`). Both are maintainability
recommendations with no security severity; each new P/Invoke would otherwise open an alert.
The workflow points `init` at the file with `config-file` and drops its `queries` input.

### D3. Fix findings in place; keep a broad catch only as a fail-safe

Each finding is fixed in the smallest behavior-preserving way (ub-mode). For
`cs/catch-of-all-exceptions`: when the guarded call is concrete and its exceptions are documented
(for example starting a process), the catch is narrowed to them. When it guards an injected step or
a third-party call whose failure set is open, and the step is best effort (Navpaky or the setup
must keep running, or must refuse to remove anything), the catch stays, gets a one-line
why-comment, and its alert is dismissed via the REST API with reason `won't fix` and that comment.
The PR body lists each dismissal (alert number, file, line, reason).

### D4. Dismiss a finding the rule cannot model as `false positive`

Some findings describe a pattern the rewrite cannot apply to, and the code is right as it is:
`using` for app-lifetime fields disposed in `OnExit`, for a local whose ownership is handed over
on success (hook handles, the child process), for a list of processes, or for an object created
inside a lambda; an upcast that calls `Window.Close` past `MessageBox`'s own `Close`; a response
returned from a test `HttpMessageHandler` (the caller owns it); `GetLastPInvokeError`, which only
reads a thread-local value. These are dismissed as `false positive` with that reason. The
obsolete `X509Certificate.CreateFromSignedFile` has no successor for the signer of a signed file
(`X509CertificateLoader` reads certificate files only), so its two calls stay behind their
`SYSLIB0057` suppression and are dismissed as `won't fix`. The `foreach` in `SwitchSoundPlayer`
reads each clip once inside its filter; a `Where` would read it twice or need a tuple, so it is
dismissed as `won't fix`.

## Risks / Trade-offs

- [A hand-written file placed under an `obj/` folder would be hidden] → the filter matches only a
  project's own `obj/` folder, which `.gitignore` excludes; a force-added file there shows in the
  PR diff.
- [Filtered SARIF changes the upload path] → the first run on the PR shows the generated alerts as
  fixed in the PR's code-scanning check; the dropped count is printed in the job log.
- [Alerts stay open until CodeQL runs on `main`] → after merge the push run closes them; the
  orchestrator checks the open-alert count is 0 then.
- [Narrowing a catch could let a crash through] → narrow only where the exception set is
  documented, with a test for the failing path.

## Migration Plan

Merge, let the CodeQL push run on `main` finish, then list open alerts for `refs/heads/main`:
expect 0. Rollback is a revert of the workflow and config commit.

## Lesson

Dismiss an alert only after the comment it cites is on `main`: adding the why-comments changed
the code around eight catches, so the first `main` run after the merge opened them as new alerts
(1602–1609) and they had to be dismissed again.
