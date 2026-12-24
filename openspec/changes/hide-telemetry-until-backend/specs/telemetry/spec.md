# Spec Delta

## ADDED Requirements

### Requirement: Report controls only with a server
Navpaky SHALL show a report control only when the server it needs is fixed in the app: the crash-report switch, the Usage Digest switch and the email sign-up each with its own server; "Show what was sent" and the note about what reports carry with either report server; the welcome window's switch only with both. A control that is not shown SHALL be out of the tab order and the UI Automation tree, and SHALL leave no empty card, heading or gap (owner decision, 2026-12-24).

#### Scenario: No server
- **WHEN** no server is fixed in the app and the user opens Settings → Diagnostics and privacy
- **THEN** there is no report switch, no "Show what was sent" and no email sign-up
- **AND** statistics, the word-analysis log, the diagnostics export and the keyboard switches are there as before

#### Scenario: Sign-up server only
- **WHEN** only the sign-up server is fixed in the app
- **THEN** Settings shows the email sign-up and no report switch, and the welcome window shows no telemetry switch

#### Scenario: Crash-report server only
- **WHEN** only the crash-report server is fixed in the app
- **THEN** Settings shows the crash-report switch, the note about what reports carry and "Show what was sent", but no Usage Digest switch
- **AND** the welcome window shows no telemetry switch

### Requirement: Consent from before a server does not count
A consent saved by a version that had no server SHALL NOT allow any report, however the settings reached the running version: updated step by step or straight from version 1.0.0, kept over a reinstall, or imported by the Store copy. The switches SHALL read off until the user turns them on. Version 1.0.0 SHALL still be able to read the settings, with every other setting kept.

#### Scenario: From 1.0.0 straight to a version with a server
- **WHEN** the user turned both kinds of report on in version 1.0.0 and then starts a version that has servers
- **THEN** both switches read off and Navpaky sends no report until the user turns one on

#### Scenario: Old consent through the Store import
- **WHEN** the Store copy imports the settings of a GitHub copy 1.0.0 in which reports were on
- **THEN** the Store copy's report consents are off, and the other settings came over

#### Scenario: Back to version 1.0.0
- **WHEN** version 1.0.0 starts with settings saved by this version
- **THEN** it reads them, with its report switches off

## MODIFIED Requirements

### Requirement: Nothing is sent without consent
Navpaky MUST NOT send crash reports, freeze reports, Usage Digests or the setup signal until the user has agreed. When both report servers exist, the welcome window SHALL offer one switch, off by default: "Send anonymous usage counters and crash reports". It covers crash and freeze reports, Usage Digests and the setup signal together (owner decision; the setup signal has always followed the Usage Digest consent). Settings SHALL keep crash reports and Usage Digests as separate switches, which the user can change at any time.

#### Scenario: Fresh install, no answer
- **WHEN** Navpaky is installed and the user closes the welcome window without turning the switch on
- **THEN** Navpaky makes no telemetry network request

#### Scenario: Crash reports from the welcome window
- **WHEN** both report servers exist and the user turns on "Send anonymous usage counters and crash reports" in the welcome window
- **THEN** crash and freeze reports, Usage Digests and the setup signal may be sent
- **AND** Settings shows both crash reports and Usage Digests as on

#### Scenario: Consent withdrawn
- **WHEN** the user turns diagnostics off in settings
- **THEN** no further telemetry is sent and any unsent reports are deleted

### Requirement: Optional email sign-up
When the sign-up server exists, Navpaky SHALL offer an optional field where the user can enter an email address to hear about new versions or about problems they reported. Navpaky SHALL send the address only when the user submits it, only for the ticked purposes, and SHALL NOT link it to any report.

#### Scenario: Sign up
- **WHEN** the sign-up server exists and the user enters an email, ticks "New versions" and submits
- **THEN** one request with the email and that purpose is sent
- **AND** no crash report or digest contains the email

### Requirement: Show what was sent
When a report server exists, Settings SHALL show the content of the last 10 telemetry requests (design decision) exactly as sent.

#### Scenario: Inspect last digest
- **WHEN** a Usage Digest was sent and the user opens "Show what was sent"
- **THEN** the last Usage Digest is shown in full
