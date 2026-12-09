# Tasks

## 1. Workflow and config

- [x] 1.1 Add `.github/workflows/pr-agent.yml` per design D1–D4 (trusted-comment guard, minimal permissions, no checkout, release image pinned by the v0.51.0 digest, Gemini model, missing-secret step). Verify: GitHub parses the workflow on every push with no invalid-workflow run, and CodeQL `Analyze (actions)` passes on this PR (actionlint not available locally).
- [x] 1.2 Add `.pr_agent.toml` per design D5. Verify: it parses as TOML and every key it sets is a PR-Agent setting named in the v0.51.0 `configuration.toml`.

## 2. Docs

- [x] 2.1 Update `docs/agents/orchestration.md` step 3 (CodeRabbit gate) and the Implementer section: on "rate limited" comment `/review`, handle PR-Agent's findings like CodeRabbit's, and merge on the other gates when PR-Agent is also unavailable or fails. Verify: both places say so and name the secret `GEMINI_API_KEY`.

## 3. Sonar

- [x] 3.1 Add the pre-PR gate (design D7) to the Implementer section of `docs/agents/orchestration.md`. Verify: the section names both commands, says the PR body records the result and SHA, and explains why `sonarlint-cli` isn't used.
- [x] 3.2 Add `.github/workflows/sonar.yml` per design D8. Verify: GitHub parses the workflow on every push with no invalid-workflow run, CodeQL `Analyze (actions)` passes, and the SonarQube Cloud run on this PR passes (4.2).
- [x] 3.3 Run the gate on this branch. Verify: `dotnet build Navpaky.slnx -c Release` and `dotnet test Navpaky.slnx -c Release --no-build` pass at the head, recorded in the PR body.

## 4. Post-merge checks (the orchestrator, after merge)

- [x] 4.1 PR-Agent live run: the owner added `GEMINI_API_KEY` on 2026-12-09. After merge, the orchestrator comments `/review` on an open PR. Verify: the PR-Agent job succeeds and posts a review. Can't run before merge: `issue_comment` runs the workflow from `main`. Done 2026-12-09: the orchestrator's `/review` comment on PR #71 ran the PR-Agent workflow, which posted a review ("PR Reviewer Guide", no major issues). Earlier tries on PR #69 failed only because Gemini was overloaded (503, read timeouts).
- [x] 4.2 SonarQube Cloud live run: after the owner's one-time steps (design D8), a PR or a push to `main` runs `analyze`. Verify: the job succeeds and the project shows an analysis on sonarcloud.io. Done before merge: the owner added `SONAR_TOKEN` and imported the project on 2026-12-09, and this PR's run 48262881408 at 7afdba9 succeeded with Quality Gate passed for `hasper16_Navpaky`.
