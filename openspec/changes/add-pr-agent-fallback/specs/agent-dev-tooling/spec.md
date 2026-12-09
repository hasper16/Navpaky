## ADDED Requirements

### Requirement: Fallback PR reviewer
The repository SHALL provide PR-Agent as a fallback reviewer for when CodeRabbit replies that it is rate limited. It SHALL run only when an owner, member or collaborator who is not a bot comments `/review`, `/improve` or `/ask` on a pull request, SHALL run a release image pinned by digest, SHALL run with read access to contents and write access only to pull requests and issues, SHALL NOT check out PR code, and SHALL take its model key from the repository secret `GEMINI_API_KEY`.

#### Scenario: Trusted comment triggers a review
- **WHEN** a collaborator comments `/review` on a pull request
- **THEN** the PR-Agent job runs and posts its review on that pull request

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
The repository SHALL run SonarQube Cloud CI-based analysis with a version-pinned SonarScanner for .NET on pull requests and on pushes to `main`, with read-only contents permission and the token from the repository secret `SONAR_TOKEN`. When the secret is not available, the analysis SHALL be skipped without failing the workflow. The analysis SHALL NOT be a required check until the owner makes it one.

#### Scenario: Token present
- **WHEN** a PR from a branch of this repository is opened and `SONAR_TOKEN` is set
- **THEN** the workflow builds the solution between the scanner's begin and end steps and sends the analysis to SonarQube Cloud

#### Scenario: Token missing
- **WHEN** a fork PR is opened, or `SONAR_TOKEN` is not set
- **THEN** the analysis job is skipped and the workflow does not fail

