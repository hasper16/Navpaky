## MODIFIED Requirements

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

### Requirement: SonarQube Cloud analysis in CI
The repository SHALL run SonarQube Cloud CI-based analysis with a version-pinned SonarScanner for .NET on pull requests and on pushes to `main`, with read-only contents permission and the token from the repository secret `SONAR_TOKEN`. During the analysis window, it SHALL run the solution test suite with code coverage collection, normalize deterministic source paths back to the repository checkout root, and supply the resulting Visual Studio XML coverage report to SonarScanner so SonarQube Cloud measures coverage on new code. When the secret is not available, the analysis SHALL be skipped without failing the workflow. The analysis SHALL NOT be a required check until the owner makes it one.

#### Scenario: Token present
- **WHEN** a PR from a branch of this repository is opened and `SONAR_TOKEN` is set
- **THEN** the workflow builds the solution and runs its tests with coverage between the scanner's begin and end steps, normalizes `/_/` source paths to the checkout directory, and sends both analysis and coverage to SonarQube Cloud

#### Scenario: Token missing
- **WHEN** a fork PR is opened, or `SONAR_TOKEN` is not set
- **THEN** the analysis job is skipped and the workflow does not fail
