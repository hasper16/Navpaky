# Proposal

## Why

The owner's test of pre-release v0.1.0-rc.2 (2026-12-17) ran `NavpakySetup.exe` over an existing per-user install. Velopack's setup stopped the running Navpaky, then could not rename the install root for its rollback copy: a short-lived lock (error 32, once error 5; the holder was not visible in Resource Monitor, likely an antivirus scan) outlasted its four tries one second apart. The setup failed and the wizard said that everything was as before, but the Navpaky that the setup had stopped was not started again. The user was left without Navpaky and was not told.

## What Changes

- Before a run, the wizard notes whether this user's Navpaky runs from the target install. When the install fails and that Navpaky no longer runs, the wizard starts it again, unelevated, as this user, from the install's `current\Navpaky.App.exe`.
- The failure page says that Navpaky was started again, or that it could not be and how to start it. An elevated wizard (started with "Run as administrator") never starts Navpaky and says so instead.
- No start after a failure that leaves the setup possibly running, or the kept data not back in place.
- No automatic retry of the setup: design D3 records why.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `install-wizard`: new requirement "Navpaky runs again after a failed install".

## Impact

- `src/Navpaky.Setup`: a new `RunningCopy` (find and start this user's Navpaky of an install root), `WizardViewModel` (note before the run, start after a failure, the note on the page), `WizardWindow.xaml(.cs)`, `App.xaml.cs`, `Strings.resx`, `Strings.uk.resx`.
- `src/Navpaky.Win32`: `ProcessFacts.ImagePath` becomes reachable from `Navpaky.Setup` (InternalsVisibleTo), unchanged.
- Tests: `tests/Navpaky.Setup.Tests` (view model with a fake running copy, `RunningCopy`).
- No new dependencies, no change to stored data or to Velopack's setup.
