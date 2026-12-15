# Spec Delta

## ADDED Requirements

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
