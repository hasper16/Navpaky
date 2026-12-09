# Tasks

## 1. Workflow and config

- [ ] 1.1 Add `.github/workflows/pr-agent.yml` per design D1–D4 (trusted-comment guard, minimal permissions, no checkout, release image pinned by the v0.51.0 digest, Gemini model, missing-secret step). Verify: actionlint reports no errors.
- [x] 1.2 Add `.pr_agent.toml` per design D5. Verify: it parses as TOML and every key it sets is a PR-Agent setting named in the v0.51.0 `configuration.toml`.

## 2. Docs

- [x] 2.1 Update `docs/agents/orchestration.md` step 3 (CodeRabbit gate) and the Implementer section: on "rate limited" comment `/review`, handle PR-Agent's findings like CodeRabbit's, and merge on the other gates when PR-Agent is also unavailable or fails. Verify: both places say so and name the secret `GEMINI_API_KEY`.

## 3. Live run (after the owner adds the secret)

- [ ] 3.1 After the owner adds the repository secret `GEMINI_API_KEY` and this change is merged, comment `/review` on an open PR. Verify: the PR-Agent job succeeds and posts a review. Not run in this PR: the secret does not exist yet, and `issue_comment` runs the workflow from `main`.
