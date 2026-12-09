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
When CodeRabbit replies that it is rate limited, the implementer SHALL comment `/review` on the PR and SHALL resolve each PR-Agent finding like a CodeRabbit finding, by a fix or a reply. When PR-Agent is also unavailable or fails, the PR MAY merge on the other gates.

#### Scenario: CodeRabbit rate limited
- **WHEN** CodeRabbit replies to `@coderabbitai review` that it is rate limited
- **THEN** the implementer comments `/review` and resolves each PR-Agent finding by a fix or a reply

#### Scenario: Both reviewers unavailable
- **WHEN** CodeRabbit is rate limited and the PR-Agent job fails or does not answer
- **THEN** the PR may merge once every other gate in `docs/agents/orchestration.md` step 3 holds
