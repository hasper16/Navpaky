# Tasks

## 1. PR-Agent fallback models

- [x] 1.1 Update `.github/workflows/pr-agent.yml` per design D1 so `config.fallback_models` is `'["gemini/gemini-3.6-flash","gemini/gemini-3.5-flash-lite"]'` instead of `'[]'`. Verify: YAML parses cleanly, `config.fallback_models` is valid JSON listing only `gemini/` models, and CodeQL `Analyze (actions)` passes on the PR.

## 2. SonarQube Cloud test coverage

- [x] 2.1 Update `.github/workflows/sonar.yml` per design D2–D4: install pinned `dotnet-coverage` (`18.12.0`) into `$env:RUNNER_TEMP/coverage`, write the `.*[\\/]Navpaky[^\\/]*\.dll$` (excluding `.*\.Tests\.dll$`) module filter XML, pass `/d:sonar.cs.vscoveragexml.reportsPaths=...` to `dotnet-sonarscanner begin`, run `dotnet-coverage collect` wrapping `dotnet test Navpaky.slnx -c Release --no-build -- --filter-not-class Navpaky.Core.Tests.Detection.DecisionSpeedTests` (excluding the wall-clock `p99 < 5 ms` benchmark that `ci.yml` already runs uninstrumented) after `dotnet build Navpaky.slnx -c Release`, normalize `/_/` `<source_file path="...">` prefixes in the generated XML back to the checkout directory, and run `dotnet-sonarscanner end`. Verify: running the collection and path-normalization logic locally passes `tests/Navpaky.Core.Tests` (`631/631` with `--filter-not-class`) and produces an XML report with workspace-rooted `<source_file>` paths for product assemblies only, and `SonarQube Cloud` + `CodeQL` pass on the PR.

## 3. Pre-PR verification

- [x] 3.1 Run `dotnet build Navpaky.slnx -c Release` and `dotnet test Navpaky.slnx -c Release --no-build` at the head commit and perform the guidance-mode `security-audit` review over `git diff origin/main...HEAD`. Verify: `dotnet build` succeeds with 0 warnings/errors, test results and head SHA are recorded in the PR body alongside `## Security review`.

## Workflow follow-up

- Post-merge check: once merged to `main`, commenting `/review` on an open PR exercises the updated `.github/workflows/pr-agent.yml` with Gemini fallback models (`issue_comment` workflows always run from the default branch).
- Archive the change after review and merge gates are satisfied.
