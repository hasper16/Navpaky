# Proposal

## Why

Two review-tooling issues surfaced on PR #73 (`build(app): publish Navpaky as a self-contained folder`):

1. **PR-Agent `/review` failed on a transient 503 spike**: run `48509766214` (2026-12-10 08:58 UTC) received HTTP `503 UNAVAILABLE` ("currently experiencing high demand") from `gemini/gemini-3.8-flash` on all five retries, and `.github/workflows/pr-agent.yml` disabled all fallbacks (`config.fallback_models: '[]'`), so PR-Agent failed instead of trying another Gemini model.
2. **SonarQube Cloud failed the Quality Gate with `0.0% Coverage on New Code`**: `.github/workflows/sonar.yml` only ran `dotnet build` between `dotnet-sonarscanner begin` and `end`, ran no tests, and uploaded no coverage report (`Sensor Zero Coverage Sensor`). In addition, `Directory.Build.props` sets `<PathMap>$(MSBuildThisFileDirectory)=/_/</PathMap>`, which emits `/_/` paths in PDBs and coverage reports that SonarQube Cloud cannot match unless normalized back to the workspace root.

## What Changes

- Update `.github/workflows/pr-agent.yml`: configure `config.fallback_models` with active Google AI Studio Gemini models (`["gemini/gemini-3.6-flash","gemini/gemini-3.5-flash-lite"]`) so transient capacity spikes on the primary `gemini/gemini-3.8-flash` model fall back within the same `GEMINI_API_KEY` provider without ever falling back to OpenAI.
- Update `.github/workflows/sonar.yml`:
  - Install a pinned `dotnet-coverage` tool (`18.12.0`) alongside `dotnet-sonarscanner` in `$env:RUNNER_TEMP`.
  - Add a minimal coverage filter configuration (`.github/sonar-coverage.xml` or inline in `RUNNER_TEMP`) that instruments `Navpaky` product assemblies (`.*[\\/]Navpaky[^\\/]*\.dll$`, excluding `.*\.Tests\.dll$`) so third-party DLLs in the checkout directory and BCL assemblies are not instrumented, keeping overhead low and timing-sensitive tests deterministic.
  - Run `dotnet build Navpaky.slnx -c Release` (preserving `PathMap` so `PathMapTests` continues to pass), collect Visual Studio XML coverage via `dotnet-coverage collect` running `dotnet test Navpaky.slnx -c Release --no-build`, rewrite `/_/` `<source_file path="...">` prefixes in the generated XML to the checkout root so SonarQube Cloud resolves every source file, and pass `/d:sonar.cs.vscoveragexml.reportsPaths=...` to `dotnet-sonarscanner begin`.

No product code or runtime behavior changes.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `agent-dev-tooling`: configure Gemini-only fallback models for PR-Agent and collect/upload test coverage in the SonarQube Cloud CI workflow.

## Impact

- `.github/workflows/pr-agent.yml`
- `.github/workflows/sonar.yml`
- Sensitive area: CI workflows (`.github/workflows/**`). A `security-audit` review in guidance mode is required before `ready` and recorded in the PR body.
- `Directory.Packages.props` and `*.csproj` are unchanged because `dotnet-coverage` runs as a pinned CLI tool in CI without adding package references to test projects.
