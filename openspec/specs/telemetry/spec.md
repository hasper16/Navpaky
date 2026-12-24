# telemetry Specification

## Purpose
Defines what Navpaky may send over the network about crashes and usage, the consent required before anything is sent, and the data that must never leave the user's computer.

## Requirements

### Requirement: Nothing is sent without consent
Navpaky MUST NOT send crash reports, freeze reports, Usage Digests or the setup signal until the user has agreed. When both report servers exist, the welcome window SHALL offer one switch for all of them, off by default: "Send anonymous usage counters and crash reports". The setup signal follows the Usage Digest consent (owner decision). Settings SHALL keep crash reports and Usage Digests as separate switches, each shown only with its server; the user can change a shown switch at any time.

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

### Requirement: Typed text never leaves the computer
No network request made by Navpaky SHALL contain typed text, Words, Renderings, Protected Words, Learned Words, clipboard content, window titles, the Windows user name, file paths inside the user profile, or memory dumps. The one exception is the email address the user types into the opt-in sign-up form and explicitly submits, sent only in that sign-up request; keystroke-derived text, such as Words and Renderings, is never sent.

#### Scenario: Crash while a Word is buffered
- **WHEN** Navpaky crashes while the current Word is "secret"
- **THEN** the crash report contains no "secret" and no memory dump

### Requirement: Crash and freeze reports
With consent, Navpaky SHALL report unhandled exceptions and freezes of its UI or engine lasting longer than 2 seconds, including exception type, stack trace, Navpaky version, Windows version and the Incident types of the last 10 minutes (both periods are design decisions).

#### Scenario: Engine freeze
- **WHEN** consent is given and the engine thread does not respond for 3 seconds
- **THEN** a freeze report with the engine stack and versions is sent

### Requirement: Daily Usage Digest
With consent, Navpaky SHALL send at most one Usage Digest per day containing only counters, Navpaky and Windows versions, the UI language, the Language codes of installed Layouts, and on/off states of main settings. It SHALL carry no stable identifier of the user or device.

#### Scenario: Digest content
- **WHEN** a Usage Digest is sent
- **THEN** it contains counts such as Words analysed and Corrections, and no field that identifies the device across days

#### Scenario: Offline
- **WHEN** the digest cannot be sent today
- **THEN** Navpaky discards the unsent digest and makes no more Usage Digest attempts that day; the next day's attempt, if made, carries only the counters of the day before it

### Requirement: One-time setup signal
With consent, Navpaky SHALL send one anonymous setup signal when the welcome window closes, containing versions, UI language, number of installed Layouts and covered Languages, the main settings chosen, and how far the user got in the welcome window.

#### Scenario: Sent once
- **WHEN** the user closes the welcome window with consent and later reopens and closes it again
- **THEN** only one setup signal has been sent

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

### Requirement: Secure transport
Telemetry SHALL be sent only over HTTPS with standard certificate validation to endpoints fixed in the app.

#### Scenario: Invalid certificate
- **WHEN** the telemetry endpoint presents an invalid certificate
- **THEN** nothing is sent and the report is retried later or discarded per its rules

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
A consent saved by a version that had no server SHALL NOT allow any report, however the settings reached the running version: updated step by step or straight from version 1.0.0, kept over a reinstall, or imported by the Store copy. The switches SHALL read off until the user turns them on. Version 1.0.0 SHALL still be able to read the settings, with every other setting kept. The report consent is the only setting that is not kept between versions this way.

#### Scenario: From 1.0.0 straight to a version with a server
- **WHEN** the user turned both kinds of report on in version 1.0.0 and then starts a version that has servers
- **THEN** both switches read off and Navpaky sends no report until the user turns one on

#### Scenario: Old consent through the Store import
- **WHEN** the Store copy imports the settings of a GitHub copy 1.0.0 in which reports were on
- **THEN** the Store copy's report consents are off, and the other settings came over

#### Scenario: Back to version 1.0.0
- **WHEN** version 1.0.0 starts with settings saved by this version
- **THEN** it reads them, with its report switches off
