# Proposal

## Why

No server for reports or the email sign-up exists, and the endpoints built into Navpaky are unset, in 1.0.0 too. So Settings and the welcome window offer report switches that do nothing, and an email sign-up that always ends in an error. The owner decided on 2026-12-24 to hide them in 1.1.0 until a server exists (roadmap N7a).

## What Changes

- Settings → Diagnostics and privacy shows each report control only when its server is known to this version: crash and freeze reports, daily usage counts, "Show what was sent", the email sign-up. In 1.1.0 none is known, so all four are gone, with their cards.
- The welcome window's last step shows the switch "Send anonymous usage counters and crash reports" only when both of its servers are known. In 1.1.0 it is gone.
- A consent given in 1.0.0, before any server existed, no longer counts. The first version with a server starts with every report off, however the settings reached it.
- `docs/privacy.md` says near the top that this version sends no reports and has no sign-up, and which network traffic does exist. The user guide and the READMEs follow.
- Nothing is removed: the code, the schemas and the texts in 13 languages stay, and setting an endpoint brings its controls back.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `telemetry`: controls are offered only with a server; which consent counts; the sign-up and "Show what was sent" depend on their servers.
- `onboarding`: the welcome window's last step without the telemetry switch.

## Impact

- `Navpaky.Core`: the name of the consent field in `settings.json`. Version 1.0.0 still reads the file; it shows its report switches as off.
- `Navpaky.App`: `TelemetryEndpoints`, `TelemetryHost`, the Diagnostics page, the welcome window.
- `docs/`: privacy, user guide, by-hand checks, roadmap; 13 READMEs.
- No new dependency, network call, telemetry field or setting the user sees.
- Unchanged: the update check, local statistics, logs and Incidents, the diagnostics export and the word-analysis log.
