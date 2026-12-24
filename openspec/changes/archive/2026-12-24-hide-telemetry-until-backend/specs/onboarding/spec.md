# Spec Delta

## MODIFIED Requirements

### Requirement: Main choices up front
The welcome window's last step SHALL:
- let the user choose the Hotkey from the same options as Settings, drawn the same way (owner decision);
- when both report servers exist (spec `telemetry`), offer one switch, "Send anonymous usage counters and crash reports", off by default, which replaces the crash-report switch (owner decision). The switch reads on only when both crash reports and Usage Digests are on, so mixed consents set in Settings read off. Only turning the switch changes consent: on turns both on and off turns both off;
- show how to keep the tray icon visible.

The interface language, launch at sign-in and the desktop shortcut are chosen in the install wizard. When Navpaky was installed without the wizard, the welcome window SHALL ask them itself, so none goes unasked:
- the interface language on step 1;
- launch at sign-in, on by default (design decision), and the desktop shortcut, off by default, on step 3.

This covers the plain Velopack setup, for example.

#### Scenario: Installed with the wizard
- **WHEN** Navpaky was installed with the wizard and the welcome window opens
- **THEN** step 3 shows the Hotkey, the tray tip and, only when both report servers exist, the one telemetry switch; it shows no language, sign-in or shortcut choice

#### Scenario: Installed without the wizard
- **WHEN** Navpaky was installed with the plain Velopack setup and the welcome window opens
- **THEN** step 1 offers the interface language, and step 3 also offers launch at sign-in (on) and the desktop shortcut (off)

#### Scenario: Launch at sign-in default
- **WHEN** Navpaky was installed without the wizard and the user closes the welcome window without changing anything
- **THEN** launch at sign-in is on

#### Scenario: Mixed consents on reopening
- **WHEN** both report servers exist, crash reports are on and Usage Digests off in Settings, and the user reopens the welcome window and closes it without touching the switch
- **THEN** the switch reads off and both consents are as they were

#### Scenario: Hotkey from the welcome window
- **WHEN** the user picks Ctrl twice, or any other option Settings offers, on the last step
- **THEN** the Hotkey is that option, as if chosen in Settings

#### Scenario: No report server
- **WHEN** a report server is missing and the user reaches step 3
- **THEN** there is no telemetry switch and no gap in its place, and closing the window changes no consent
