# Proposal

## Why

CodeRabbit is the PR reviewer the orchestrated flow waits for, and its free tier often answers "rate limited". Since 2026-12-09 the owner's rule is to skip it then and merge on the other gates, so those PRs get no automated review at all. The owner wants a second reviewer for that case: Qodo's open-source PR-Agent, run as a GitHub Action in this repository, with Gemini through a free Google AI Studio key.

## What Changes

- New workflow `.github/workflows/pr-agent.yml`: runs PR-Agent only when a repository owner, member or collaborator (not a bot) comments `/review`, `/improve` or `/ask` on a pull request. The PR-Agent v0.51.0 release image is pinned by digest; the job has `contents: read`, `pull-requests: write` and `issues: write`, checks out nothing, and stops with a plain error when the secret is missing. Automatic review, describe and improve on PR events stay off.
- New `.pr_agent.toml` at the repository root: terse reviews (few findings, no extra sections), read by PR-Agent from the default branch.
- `docs/agents/orchestration.md`: when CodeRabbit replies "rate limited", comment `/review`; handle PR-Agent's findings like CodeRabbit's; when PR-Agent is also unavailable or fails, the PR may merge on the other gates.
- The owner adds the repository secret `GEMINI_API_KEY` themself.

No product behavior changes.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `agent-dev-tooling`: a fallback PR reviewer that runs on a trusted comment and is used when CodeRabbit is rate limited.

## Impact

- `.github/workflows/pr-agent.yml`, `.pr_agent.toml`, `docs/agents/orchestration.md`.
- Sensitive area: CI workflows (a workflow that uses a secret on comment events). A `security-audit` review in guidance mode goes into the PR body before `ready`.
- `tools/agent-dev-tooling/versions.json` is unchanged: it pins tools installed on the developer machine and checked by `Test-AgentDevTooling.ps1`; GitHub Actions are pinned by SHA in their workflow, as `snyk.yml` does.
- The live run needs the secret, so it is verified only after the owner adds `GEMINI_API_KEY`.
