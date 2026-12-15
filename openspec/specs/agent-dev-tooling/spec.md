# agent-dev-tooling Specification

## Purpose

Defines the third-party agent tools and skills the development workflow relies on (Graphify, ponytail, agent-skills, security-audit): their sources, install scope, role in the orchestrated flow, the repo rules they yield to, and how their presence is verified; also the review and analysis gates around a PR (the PR-Agent fallback reviewer, the local Release build and tests, SonarQube Cloud, CodeQL).

## Requirements

### Requirement: Tools come from pinned official sources
Each tool SHALL be installed only from its official source (PyPI package `graphifyy`, GitHub `DietrichGebert/ponytail`, GitHub `addyosmani/agent-skills`) at a version or commit recorded in `tools/agent-dev-tooling/versions.json`. The already-installed `security-audit` skill SHALL be pinned there by a content hash of its folder. An update SHALL change that file in the same commit.

#### Scenario: Look-alike package is rejected
- **WHEN** an install step names a package or repository other than the official one (for example PyPI `graphify`)
- **THEN** the check script reports the tool as failed

#### Scenario: Installed version matches the pin
- **WHEN** the check script runs
- **THEN** it reports each tool's installed version or commit next to the pinned one and fails on a mismatch

### Requirement: Tools are installed globally
Each tool SHALL be installed at the user level. Skills SHALL live in the canonical store `C:\Users\Haspe\.ai-global\skills\` and reach tools through the existing junctions. No tool SHALL write skills, hooks or MCP entries into the repository, unless the owner says "local" or "project-only" for that tool.

#### Scenario: Skill visible through junction
- **WHEN** a curated skill is installed
- **THEN** its folder exists in `C:\Users\Haspe\.ai-global\skills\` and the same folder is visible under `C:\Users\Haspe\.claude\skills\`

#### Scenario: No tool files in the repository
- **WHEN** the tools are installed and `git status` runs in the repository
- **THEN** no file under `.claude/skills/`, `.agents/skills/` or `graphify-out/` is listed as untracked or modified

### Requirement: Repo rules take precedence over tool guidance
When a tool's guidance conflicts with `AGENTS.md`, the `ub-mode` skill, an OpenSpec artifact or an analyzer rule, the repo rule SHALL win. No tool SHALL be a reason to disable an analyzer rule, skip a failing test or remove a privacy guardrail.

#### Scenario: Minimal-code advice versus a failing test first
- **WHEN** ponytail advises skipping a test that `ub-mode` requires
- **THEN** the implementer writes the failing test first, as `ub-mode` requires

#### Scenario: Analyzer warning stays an error
- **WHEN** a tool suggests code that an analyzer flags
- **THEN** the implementer fixes the code instead of suppressing the rule

### Requirement: Code graph stays local
The code graph SHALL be built from code only, with no LLM backend, and SHALL NOT be committed. It SHALL exclude `.private/` and `.claude/worktrees/`. Graph query logging SHALL be off.

#### Scenario: Owner notes are not indexed
- **WHEN** the graph is built in a checkout that contains `.private/`
- **THEN** no node in the graph refers to a file under `.private/`

#### Scenario: No backend is called
- **WHEN** the graph is built or updated
- **THEN** no request goes to an LLM provider and the build output names no backend

### Requirement: Implementers orient with the code graph
At the start of a change, the implementer SHALL build or update the code graph in its worktree and SHALL prefer graph queries over broad file searches when locating code.

#### Scenario: Fresh worktree
- **WHEN** an implementer starts in a new worktree
- **THEN** it runs the graph update before reading code and the graph reflects that worktree's commit

### Requirement: Implementers self-review before reporting ready
Before reporting `ready` to the orchestrator, the implementer SHALL run the ponytail review on its branch and SHALL either fix each must-fix finding or note in the PR description why it stays.

#### Scenario: Must-fix finding
- **WHEN** the self-review reports a must-fix finding
- **THEN** the PR either contains the fix or its description states why the finding stays

### Requirement: Security review before ready for sensitive changes
Before reporting `ready`, the implementer SHALL run the `security-audit` skill in guidance mode over its branch's diff when the diff touches a security-sensitive area: keyboard capture, key injection or text replacement, typed-text handling, logs and diagnostics, telemetry, auto-update and installer, network I/O, CI workflows or dependency manifests.

#### Scenario: Sensitive change
- **WHEN** a branch changes the keyboard capture code
- **THEN** the implementer runs the guidance-mode security review before reporting `ready`

#### Scenario: Change outside sensitive areas
- **WHEN** a branch changes only OpenSpec artifacts or UI text resources
- **THEN** no security review is required and the PR body states "Security review: not required"

#### Scenario: Full audit only on request
- **WHEN** the implementer runs the security review
- **THEN** it uses guidance mode and writes no audit output directory; full audit mode runs only when the owner asks for it

### Requirement: Security findings are resolved in the PR
Each security finding SHALL be fixed in the same PR or listed in the PR body's `Security review` section with a reason for deferring it. That section SHALL name the skill mode, the commit reviewed and the sensitive areas touched. Findings SHALL carry no typed text, Words or window titles.

#### Scenario: Finding fixed
- **WHEN** the review reports a confirmed finding and the implementer fixes it
- **THEN** the PR contains the fix and the section lists the finding as fixed

#### Scenario: Finding deferred
- **WHEN** a finding is not fixed in the PR
- **THEN** the section lists it with the reason and, where follow-up work is needed, the follow-up's name

### Requirement: Orchestrator verifies the security review
Before merging a PR whose diff touches a security-sensitive area, the orchestrator SHALL confirm that the PR body has a complete `Security review` section (guidance mode, a reviewed commit that is the PR head or an ancestor of it, every touched sensitive area, and findings) and SHALL return the PR to the implementer otherwise. Sensitivity is judged from changed paths and from added network or process calls. The review is stale, and SHALL be redone, when a commit after the reviewed one changes a file in a sensitive area, adds a network or process call, or changes a helper that a reviewed file relies on for a signature, path, input or redaction check.

#### Scenario: Incomplete section
- **WHEN** the section names only a reviewed commit
- **THEN** the orchestrator sends the PR back and does not merge

#### Scenario: Section missing
- **WHEN** a PR touches the auto-update code and its body has no `Security review` section
- **THEN** the orchestrator sends the PR back to the same implementer and does not merge

#### Scenario: Head moved after the review
- **WHEN** commits after the reviewed one change files in a sensitive area
- **THEN** the orchestrator asks the implementer to review again before merging

#### Scenario: Security helper changed after the review
- **WHEN** a commit after the reviewed one changes a helper outside every sensitive area that a reviewed file relies on for a signature, path, input or redaction check
- **THEN** the orchestrator asks the implementer to review again before merging

### Requirement: Curated skills do not compete with OpenSpec
Only the curated agent-skills set SHALL be installed. Lifecycle commands that drive specs, plans, builds or releases outside OpenSpec SHALL NOT be installed. Where a curated skill overlaps an existing project skill, the existing skill SHALL be used.

#### Scenario: Lifecycle command absent
- **WHEN** an agent session lists its commands
- **THEN** no `/spec`, `/plan`, `/build` or `/ship` command from agent-skills is present

#### Scenario: Overlap resolved to the existing skill
- **WHEN** a task is bug diagnosis
- **THEN** the implementer uses `diagnosing-bugs`, not `debugging-and-error-recovery`

### Requirement: Tool presence is verified by one command
A single check script SHALL report, per tool, pass or fail with a reason, and SHALL exit non-zero when any tool fails. Its output SHALL carry only tool names, versions, paths and status codes.

#### Scenario: All tools present
- **WHEN** the check script runs on a configured machine
- **THEN** it reports pass for Graphify, ponytail, agent-skills and security-audit and exits with code 0

#### Scenario: Missing tool
- **WHEN** one tool is not installed
- **THEN** the script reports that tool as failed with a reason and exits with a non-zero code

### Requirement: Fallback PR reviewer
The repository SHALL provide PR-Agent as a fallback reviewer for when CodeRabbit replies that it is rate limited. It SHALL run only when an owner, member or collaborator who is not a bot comments `/review`, `/improve` or `/ask` on a pull request, SHALL run a release image pinned by digest, SHALL run with read access to contents and write access only to pull requests and issues, SHALL NOT check out PR code, SHALL take its model key from the repository secret `GEMINI_API_KEY`, and SHALL configure Gemini-only fallback models under the same provider key so transient capacity errors on the primary model do not immediately fail the review.

#### Scenario: Trusted comment triggers a review
- **WHEN** a collaborator comments `/review` on a pull request
- **THEN** the PR-Agent job runs and posts its review on that pull request

#### Scenario: Primary model temporarily unavailable
- **WHEN** the primary Gemini model returns a transient 503 unavailability error on `/review`
- **THEN** PR-Agent falls back to the configured secondary Gemini model(s) using `GEMINI_API_KEY` without falling back to an OpenAI model

#### Scenario: Stranger's comment is ignored
- **WHEN** a user without owner, member or collaborator association, or a bot, comments `/review` on a pull request
- **THEN** the PR-Agent job is skipped and the secret is not used

#### Scenario: Comment on an issue is ignored
- **WHEN** a collaborator comments `/review` on an issue that is not a pull request
- **THEN** the PR-Agent job is skipped

#### Scenario: Secret missing
- **WHEN** the job runs and `GEMINI_API_KEY` is not set
- **THEN** the job fails with a message naming the missing secret and prints no key value

### Requirement: Fallback review when CodeRabbit is rate limited
When CodeRabbit replies that it is rate limited, the implementer SHALL comment `/review` on the PR and SHALL resolve each PR-Agent finding like a CodeRabbit finding, by a fix or a reply. When PR-Agent is also unavailable, that is, its job has finished and either failed or posted no review, the PR MAY merge on the other gates.

#### Scenario: CodeRabbit rate limited
- **WHEN** CodeRabbit replies to `@coderabbitai review` that it is rate limited
- **THEN** the implementer comments `/review` and resolves each PR-Agent finding by a fix or a reply

#### Scenario: Both reviewers unavailable
- **WHEN** CodeRabbit is rate limited and the PR-Agent job has finished and either failed or posted no review (a queued or running job does not qualify)
- **THEN** the PR may merge once every other gate in `docs/agents/orchestration.md` step 3 holds

### Requirement: Local Release build and tests before a PR
Before opening a PR or marking it ready, the implementer SHALL run the full Release build of the solution, with SonarAnalyzer.CSharp and warnings as errors, and every test at the head commit, and SHALL state in the PR body that both passed and at which SHA.

#### Scenario: Gate passed
- **WHEN** the Release build and all tests pass at the head commit
- **THEN** the PR body names that SHA and says both passed

#### Scenario: Analyzer finding
- **WHEN** the Release build fails on a Sonar rule
- **THEN** the implementer fixes the code before opening the PR or marking it ready

### Requirement: SonarQube Cloud analysis in CI
The repository SHALL run SonarQube Cloud CI-based analysis with a version-pinned SonarScanner for .NET on pull requests and on pushes to `main`, with read-only contents permission and the token from the repository secret `SONAR_TOKEN`. During the analysis window, it SHALL run the solution test suite with code coverage collection, normalize deterministic source paths back to the repository checkout root, and supply the resulting Visual Studio XML coverage report to SonarScanner so SonarQube Cloud measures coverage on new code. When the secret is not available, the analysis SHALL be skipped without failing the workflow. The analysis SHALL NOT be a required check until the owner makes it one.

#### Scenario: Token present
- **WHEN** a PR from a branch of this repository is opened and `SONAR_TOKEN` is set
- **THEN** the workflow builds the solution and runs its tests with coverage between the scanner's begin and end steps, normalizes `/_/` source paths to the checkout directory, and sends both analysis and coverage to SonarQube Cloud

#### Scenario: Token missing
- **WHEN** a fork PR is opened, or `SONAR_TOKEN` is not set
- **THEN** the analysis job is skipped and the workflow does not fail

### Requirement: CodeQL reports only hand-written code
The CodeQL workflow SHALL upload no result whose location is a generated file, that is, a file
in a project's `obj/` build-output folder under `src`, `tests` or `tools`. Results in
hand-written files SHALL be uploaded unchanged.

#### Scenario: Result in generated code
- **WHEN** CodeQL finds an issue in a file under `src/Navpaky.Core/obj/`
- **THEN** the uploaded analysis does not contain it and its existing alert closes as fixed

#### Scenario: Result in hand-written code
- **WHEN** CodeQL finds an issue in `src/Navpaky.App/App.xaml.cs`
- **THEN** the uploaded analysis contains it and an alert is open for it

### Requirement: Excluded CodeQL queries carry a reason
A CodeQL query SHALL be excluded only in the repository's CodeQL config file, with a one-line
reason next to the exclusion. Queries with a security severity SHALL NOT be excluded.

#### Scenario: Interop query excluded
- **WHEN** a reader opens the CodeQL config file
- **THEN** it excludes `cs/unmanaged-code` and `cs/call-to-unmanaged-code` with a reason that
  names ADR 0001

#### Scenario: Security query stays
- **WHEN** the config file is reviewed
- **THEN** it excludes no query that has a security severity

### Requirement: No open code-scanning alert before a release
`main` SHALL have no open code-scanning alert when a release is published. An alert closes by a
code fix, or by a dismissal whose comment states the reason.

#### Scenario: Deliberate broad catch
- **WHEN** a catch of all exceptions guards a best-effort step that must never stop Navpaky
- **THEN** the catch carries a one-line why-comment and its alert is dismissed as `won't fix`
  with that reason

#### Scenario: Release check
- **WHEN** the owner prepares a release
- **THEN** the open-alert list for `refs/heads/main` is empty
