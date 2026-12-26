## MODIFIED Requirements

### Requirement: Main choices up front
The welcome window's last step SHALL do three things:
- let the user choose the Hotkey from the same options as Settings, drawn the same way (owner decision);
- offer one switch, "Send anonymous usage counters and crash reports", off by default, which replaces the crash-report switch (owner decision). The switch reads on only when both crash reports and Usage Digests are on, so mixed consents set in Settings read off. Only turning the switch changes consent: on turns both on and off turns both off;
- show how to keep the tray icon visible.

The interface language, launch at sign-in, the desktop shortcut and automatic update checks are chosen in the install wizard. When Navpaky was installed without the wizard, the welcome window SHALL ask them itself, so none goes unasked:
- the interface language on step 1;
- launch at sign-in, on by default (design decision), the desktop shortcut, off by default, and "Check for updates automatically", on by default (owner decision, 2026-12-15), on step 3.

This covers the plain Velopack setup, for example.

#### Scenario: Installed with the wizard
- **WHEN** Navpaky was installed with the wizard and the welcome window opens
- **THEN** step 3 shows the Hotkey, the one telemetry switch and the tray tip, and no language, sign-in, shortcut or update-check choice

#### Scenario: Installed without the wizard
- **WHEN** Navpaky was installed with the plain Velopack setup and the welcome window opens
- **THEN** step 1 offers the interface language, and step 3 also offers launch at sign-in (on), the desktop shortcut (off) and automatic update checks (on)

#### Scenario: Launch at sign-in default
- **WHEN** Navpaky was installed without the wizard and the user closes the welcome window without changing anything
- **THEN** launch at sign-in is on

#### Scenario: Update checks turned off on the welcome window
- **WHEN** Navpaky was installed without the wizard and the user turns "Check for updates automatically" off on step 3 and closes the welcome window
- **THEN** Navpaky makes no automatic update check, and Settings shows automatic update checks as off

#### Scenario: Mixed consents on reopening
- **WHEN** crash reports are on and Usage Digests off in Settings, and the user reopens the welcome window and closes it without touching the switch
- **THEN** the switch reads off and both consents are as they were

#### Scenario: Hotkey from the welcome window
- **WHEN** the user picks Ctrl twice, or any other option Settings offers, on the last step
- **THEN** the Hotkey is that option, as if chosen in Settings

## ADDED Requirements

### Requirement: Privacy policy next to the telemetry switch
The welcome window SHALL show a "Privacy policy" link on every step, from the first one, and again next to the switch "Send anonymous usage counters and crash reports" on the last step. The link SHALL open Navpaky's privacy policy in the default browser, SHALL NOT be required to continue, and SHALL change no consent. This covers installs without the wizard, such as the portable zip, where no Licence page shows the link and the user may close the welcome window on its first step.

#### Scenario: Shown on the first step
- **WHEN** the portable Navpaky starts for the first time and the welcome window opens on step 1
- **THEN** step 1 shows the "Privacy policy" link

#### Scenario: Open from the welcome window
- **WHEN** the user selects "Privacy policy" on the welcome window's last step
- **THEN** the privacy policy opens in the default browser
- **AND** the telemetry switch keeps its state
