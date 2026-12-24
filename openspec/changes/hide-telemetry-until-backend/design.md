# Design

## Context

- `TelemetryEndpoints` holds four constants (Sentry DSN, Usage Digest, setup signal, sign-up), all `null`. The senders already do nothing without an endpoint; only the interface doesn't know.
- Consent is `Settings.DiagnosticsConsent`, two booleans under `diagnosticsConsent` in `settings.json`. Version 1.0.0 may have saved `true` there.
- Settings reach a version in four ways: its own file, a file kept over an uninstall or reinstall, the Store copy's import of the GitHub copy's `settings.json`, and a file from an older version, 1.0.0 included. All go through `SettingsStore`.
- Version 1.0.0 skips fields it doesn't know and gives missing ones their default.

## Goals / Non-Goals

**Goals:**

- No control without a server behind it; each comes back when its endpoint is set.
- No consent given before a server existed can ever start a request.

**Non-Goals:**

- The server itself, and whether the version that introduces it opens the welcome window again or only shows the switches as off. That belongs to the change that adds the server.
- Removing code, schemas or texts.

## Decisions

### D1. Endpoints become a value that says what it offers

`TelemetryEndpoints` turns from a static class into a record with the four endpoints, each `null` by default, and `Shipped`, the instance built into the app. It answers what the interface may offer:

| Control | Offered when |
|---|---|
| Crash and freeze reports switch | Sentry DSN is set |
| Daily usage counts switch | Usage Digest endpoint is set |
| "Show what was sent" and the note about reports | either of the two is set |
| Email sign-up | sign-up endpoint is set |
| Welcome switch | Sentry DSN and Usage Digest endpoint are both set |

The welcome switch names both kinds of report and turns both on, so with one server its text would be untrue, and it would record a consent for a server that doesn't exist yet. With one server, Settings offers that one switch.

The setup signal has no control of its own and follows the Usage Digest consent, as before; its endpoint alone brings nothing back.

`TelemetryHost`, the Diagnostics page and the welcome view model receive the value, so tests can use both states. No setting, build flag or file switches it. *Alternative:* a flag "telemetry on" beside the endpoints: rejected, two facts that can disagree.

### D2. Hidden means collapsed

WPF leaves a collapsed element out of layout, the tab order and the UI Automation tree. The cards collapse as a whole, so no heading or gap stays. The note about what reports carry moves from the usage row to the foot of its card: with crash reports alone it must still be shown. All of it runs on the UI thread; no Win32 or UIA call is added.

### D3. Consent moves to a new field in `settings.json`

The C# property stays; its JSON name becomes `reportConsent`. The old `diagnosticsConsent` is never read, and disappears at the next save. In a version without a server nothing can turn `reportConsent` on, since the switches are hidden, so any `true` in it was given with a server behind it.

This holds for all four ways settings arrive, with no code on any of them, and for a user who goes from 1.0.0 straight to the version with the server. Version 1.0.0 reads the file and finds no consent, which is its default.

Options weighed:

| Option | Why not |
|---|---|
| Reset the consent at start while no endpoint is set | Misses the user who skips from 1.0.0 to the version with the server |
| A consent version or date beside the two booleans | A second field, a comparison on every read, and a rule to raise it; the new name says the same with nothing to compare |
| Raise the settings `Version` and migrate | No migration exists yet; it would be written for this one case |
| Reset in the import and at start separately | Two places to keep right, and a kept file is a third |
| Ignore consent unless its endpoint is set | It is what happens today: the old consent starts sending on the day the endpoint appears |

## Risks / Trade-offs

- [Someone later gives a setting the old name `diagnosticsConsent`] → a comment at the property and a test that a 1.0.0 file consents to nothing.
- [A user who goes back to 1.0.0 loses the consent they gave there] → it had no effect; 1.0.0 has no server either.
- [`LastDigestDay` and `SetupSignalSent` can carry marks from 1.0.0, where nothing was really sent] → at worst a report is not sent; left alone.
- [The interface returns untested when a server appears] → tests build the pages with endpoints set, in every language.
