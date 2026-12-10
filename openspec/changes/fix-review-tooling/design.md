# Design

## Context

See `proposal.md` for motivation. Both `.github/workflows/pr-agent.yml` and `.github/workflows/sonar.yml` were introduced by `add-pr-agent-fallback`.

- **PR-Agent (`48509766214` on PR #73)**: `GEMINI_API_KEY` is valid (`48426855046` on PR #72 succeeded earlier with `gemini/gemini-3.8-flash`), and the PR #73 diff (43,886 tokens) fit well under the 256,000-token limit. The run failed solely because Google AI Studio returned HTTP `503 UNAVAILABLE` ("currently experiencing high demand") on all five retries against `gemini/gemini-3.8-flash`, while `.github/workflows/pr-agent.yml` had `config.fallback_models: '[]'`.
- **SonarQube Cloud (`48510387054` on PR #73)**: `sonar.yml` only ran `dotnet build Navpaky.slnx -c Release` between `dotnet-sonarscanner begin` and `end`, so `Sensor Zero Coverage Sensor` ran and SonarQube Cloud reported `0.0% Coverage on New Code`. The solution uses Microsoft Testing Platform (`global.json`: `Microsoft.Testing.Platform`, `xunit.v3.mtp-v2`), which rejects VSTest's `--collect "XPlat Code Coverage"`, and `Directory.Build.props` sets `<PathMap>$(MSBuildThisFileDirectory)=/_/</PathMap>` (verified by `PathMapTests.StackTraceShowsRepositoryRelativePaths`).

## Goals / Non-Goals

**Goals:**
- Allow PR-Agent to fall back to secondary Google AI Studio Gemini models on transient 503 spikes without ever falling back to OpenAI models.
- Collect Visual Studio XML code coverage for all `Navpaky` product assemblies in `.github/workflows/sonar.yml` during the SonarScanner begin/end window and pass it via `sonar.cs.vscoveragexml.reportsPaths`.
- Keep `Directory.Build.props`, `Directory.Packages.props`, and all `*.csproj` files untouched so local builds, `PathMapTests`, and Snyk dependency graphs do not change.

**Non-Goals:**
- No product code changes, no new NuGet packages in test projects, and no changes to `ci.yml` or `release.yml`.
- No Win32 or UIA APIs are called (CI workflow change only).

## Decisions

### D1. Gemini-only fallback models in `pr-agent.yml`
Replace `config.fallback_models: '[]'` with `config.fallback_models: '["gemini/gemini-3.6-flash","gemini/gemini-3.5-flash-lite"]'`.
- Both `gemini-3.6-flash` and `gemini-3.5-flash-lite` are active, non-deprecated Google AI Studio models that use the existing `GOOGLE_AI_STUDIO.GEMINI_API_KEY` secret.
- Keeping an explicit `gemini/` list preserves the original guarantee from `add-pr-agent-fallback` D4 (never falling back to an OpenAI model PR-Agent has no key for) while surviving transient capacity spikes on `gemini/gemini-3.8-flash`.
- Alternative considered: switching the primary model to `gemini/gemini-3.5-flash-lite`. Rejected because `gemini/gemini-3.8-flash` provides stronger review quality when available.

### D2. `dotnet-coverage` CLI tool in `RUNNER_TEMP` (no `.csproj` package changes)
Install `dotnet-coverage` at a pinned version (`18.12.0`) into `$env:RUNNER_TEMP/coverage` in `.github/workflows/sonar.yml`, matching how `dotnet-sonarscanner` (`12.1.0`) is installed into `$env:RUNNER_TEMP/sonar`.
- Why over `Microsoft.Testing.Extensions.CodeCoverage` NuGet package: adding a package reference to all 7 test `.csproj` files and `Directory.Packages.props` enlarges the build/restore surface and Snyk dependency graph, whereas `dotnet-coverage` wraps `dotnet test Navpaky.slnx -c Release --no-build` externally with zero project file changes and natively outputs Visual Studio XML (`-f xml`) for `sonar.cs.vscoveragexml.reportsPaths` (per SonarSource docs).
- Note: `tools/agent-dev-tooling/versions.json` tracks local developer tools only (`add-pr-agent-fallback` D6); CI tool pins live in `.github/workflows/sonar.yml`.

### D3. Module filter for `dotnet-coverage`
Write a minimal settings XML in `$env:RUNNER_TEMP/coverage/settings.xml` with:
- `<Include><ModulePath>.*[\\/]Navpaky[^\\/]*\.dll$</ModulePath></Include>` (matches `Navpaky.*.dll` and `NavpakySetup.dll` in `src/` and `tools/` by filename only, so third-party DLLs inside a `Navpaky` checkout folder do not match)
- `<Exclude><ModulePath>.*\.Tests\.dll$</ModulePath></Exclude>`
Why: without module filtering, `dotnet-coverage` instruments BCL/framework assemblies too, which slowed `QueuedIncidentLogTests.IncidentsFromManyThreadsAreAllWrittenByDispose` past `QueuedIncidentLog`'s 2-second drain timeout (94/100 written in local testing). With `<ModulePaths>` filtering to `Navpaky` product assemblies only, `Navpaky.Core.Tests` ran in 44.2s (matching the 44.3s uninstrumented baseline) with 632/632 passing.

### D4. Normalize `/_/` `PathMap` paths in `coverage.xml` instead of disabling `PathMap`
`Directory.Build.props` sets `<PathMap>$(MSBuildThisFileDirectory)=/_/</PathMap>`, causing `dotnet-coverage` to emit `<source_file path="/_/src/..." />`. SonarScanner for .NET does not support `PathMap`-remapped paths when matching coverage XML to indexed files.
- Why normalize `coverage.xml` rather than passing `-p:PathMap=""` to `dotnet build`: `PathMapTests.StackTraceShowsRepositoryRelativePaths` asserts `/_/src/Navpaky.Core/ExcludedAppList.cs` in Release builds, so disabling `PathMap` would fail the test run.
- Instead, after `dotnet-coverage collect` produces `$env:RUNNER_TEMP/coverage/coverage.xml` and before `dotnet-sonarscanner end`, a PowerShell step replaces `path="/_/` with `path="$workspacePrefix` (where `$workspacePrefix` is the checkout path normalized with `/` -> `\` or native Windows separator, matching `GITHUB_WORKSPACE` / `$PWD`) and normalizes `/` to `\` inside those matched `path="..."` attributes. No XML paths outside `<source_file ... path="/_/...">` are altered.

## Risks / Trade-offs

- **Google AI Studio total outage or quota exhaustion** → If all three Gemini models return 503/429 simultaneously, PR-Agent will still fail; `orchestration.md` already allows merging on the other gates when PR-Agent finishes with a failure.
- **Timing-sensitive tests under `dotnet-coverage` on busy CI runners** → Module filtering (`.*[\\/]Navpaky[^\\/]*\.dll$` excluding `.*\.Tests\.dll$`) eliminates BCL and third-party DLL instrumentation overhead. In addition, `DecisionSpeedTests` asserts a wall-clock `p99 < 5 ms` microbenchmark that reached `6.2587 ms` under coverage instrumentation on `windows-latest` (run `48541794086`); `sonar.yml` excludes `Navpaky.Core.Tests.Detection.DecisionSpeedTests` via `--filter-not-class` because `ci.yml` already runs it uninstrumented on every PR.
- **SonarQube Cloud check verification** → `sonar.yml` runs on `pull_request`, so the PR for `fix-review-tooling` itself will execute the updated `sonar.yml` workflow end-to-end and prove coverage appears on SonarQube Cloud. (Note: `pr-agent.yml` on `issue_comment` always runs from `main`, so live verification of `pr-agent.yml` happens post-merge.)
