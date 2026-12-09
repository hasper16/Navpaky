# Design

## Context

PR-Agent (`the-pr-agent/pr-agent`, Apache-2.0) ships a Docker-based GitHub Action and release images on Docker Hub (`pragent/pr-agent`). On an `issue_comment` event it reads the PR through the GitHub API with `GITHUB_TOKEN`, sends the diff to the configured model and posts its answer as a comment. Settings come from `env` (section and key joined by a dot) and from a `.pr_agent.toml` that it reads through the API from the default branch. The repository is public, so anyone can comment on a PR.

## Decisions

### D1. Trigger only on a trusted comment

`on: issue_comment` with `types: [created]`, and a job `if` that needs all of: `github.event.issue.pull_request` set; the comment starts with `/review`, `/improve` or `/ask`; `author_association` is `OWNER`, `MEMBER` or `COLLABORATOR`; `github.event.sender.type != 'Bot'`. No `pull_request` or `pull_request_target` trigger and auto_review, auto_describe and auto_improve are `"false"`, so nothing runs unless a trusted person asks. Strangers cannot spend the key or the free quota.

`issue_comment` workflows run the workflow file from the default branch, so a PR cannot change the job that holds the secret.

### D2. No checkout, minimal token

The job has no `actions/checkout`: PR-Agent reads the diff through the API, so no PR code runs on the runner. Permissions: `contents: read`, `pull-requests: write`, `issues: write` (PR-Agent posts on the PR conversation, which is an issue).

### D3. Pin the release image by digest

The action at a commit SHA (`the-pr-agent/pr-agent@e34269a5faca6de7c5ef29b0a8eee417ee3019d0`, v0.51.0) is only a wrapper whose Dockerfile pulls the rolling tag `pragent/pr-agent:github_action`, so a commit pin still runs whatever image that tag names. Following upstream `SECURITY.md`, the step uses `docker://pragent/pr-agent@sha256:94c7134dc1d6addde4e3d62738d6076996e3cf0ef561fc5e15eb72d46667e2dd`, the digest of `0.51.0-github_action` (latest release on 2026-12-09), with a comment naming the version. `gh attestation verify` against `The-PR-Agent/pr-agent` passed for that digest. An update changes the digest and the comment in one commit.

### D4. Model and missing secret

`config.model: gemini/gemini-3.8-flash` (the Gemini Flash model the PR-Agent docs name for Google AI Studio), `config.fallback_models: '[]'` so it never falls back to an OpenAI model it has no key for. `GOOGLE_AI_STUDIO.GEMINI_API_KEY` comes from `secrets.GEMINI_API_KEY`. A first step fails the job with a fixed message when the secret is empty; the key never appears in `run:` text, only in `env`, where GitHub masks it.

### D5. Terse output through `.pr_agent.toml`

PR-Agent obeys a repository-level `.pr_agent.toml` read from the default branch. It caps review findings at 3, turns off the effort estimate, the score, the "relevant tests" and the security-review sections of the summary that duplicate our own gates, and asks for short comments in `extra_instructions`. It takes effect once merged into `main`. Provider endpoints and auth cannot be set there (PR-Agent ignores them in repo-local files).

### D6. Not in `versions.json`

`tools/agent-dev-tooling/versions.json` pins tools installed on the developer machine and checked by `Test-AgentDevTooling.ps1`. PR-Agent runs only in CI; its pin (an image digest) lives in the workflow, like `snyk/actions` in `snyk.yml`.

### D7. Local Sonar gate before a PR

`sonarlint-cli` is archived (2017) and never supported C#. The Release build already runs SonarAnalyzer.CSharp with warnings as errors, so the local Sonar check is `dotnet build Navpaky.slnx -c Release` followed by `dotnet test Navpaky.slnx -c Release --no-build`, run at the head before a PR is opened or marked ready, with the result and SHA in the PR body. It is a documented implementer step in `docs/agents/orchestration.md`, not a hook: the pre-commit hook already runs format and Core tests, and a full build per commit is too slow.

### D8. SonarQube Cloud through CI-based analysis

Automatic analysis does not cover C#, so `.github/workflows/sonar.yml` runs SonarScanner for .NET (the setup from the SonarQube Cloud docs for GitHub Actions):

- Triggers: `pull_request` and `push` to `main`. Not a required check yet.
- A `token` job on ubuntu reads whether `SONAR_TOKEN` is set (secrets can't be used in a job `if`); the `analyze` job runs only when it is. Fork PRs have no secrets, so their analysis is skipped, not failed.
- `analyze` on `windows-latest` (WPF): checkout with full history and `persist-credentials: false`, `actions/setup-java@v6` (Temurin 21, the scanner's JVM), `actions/setup-dotnet@v6` with `global.json`, `dotnet-sonarscanner` installed at a pinned version (12.1.0) into `RUNNER_TEMP`, then begin, `dotnet build -c Release`, end. Actions use major-version tags as in `ci.yml`.
- Keys: organization and project come from repository variables `SONAR_ORGANIZATION` and `SONAR_PROJECT_KEY`, defaulting to `hasper16` and `hasper16_Navpaky` (SonarQube Cloud's defaults for a GitHub import). The token reaches the scanner only from `env`, never from expression text in the script.
- Permissions: `contents: read`. PR decoration comes from the SonarQube Cloud GitHub App, not the workflow token.

Owner's one-time steps: sign in at sonarcloud.io with GitHub, import `hasper16/Navpaky`, turn off Automatic Analysis, note the organization and project keys (set the two variables if they differ from the defaults), create a token and add it as the repository secret `SONAR_TOKEN`.

## Risks

- **Prompt injection from the diff.** A PR's text could steer the model. The token can only comment and read; the trigger needs a trusted commenter, who reads the output as advice. Accepted.
- **PR code runs with `SONAR_TOKEN`.** `pull_request` from a branch in this repository builds PR code with the token in the step env. Only collaborators can push branches here; fork PRs get no secrets. The token can only submit analyses. Accepted.
- **Free-tier limits and data use.** Google may use free-tier inputs. The repository is public, so the diff is public already; no secrets or typed text are in diffs (privacy guardrails).
