# What Navpaky sends

**This version sends no reports and has no email sign-up.** No server for them exists, so there is nothing to agree to, and Settings and the welcome window show no switch for it. What you type never leaves your PC.

The only network traffic of Navpaky's own is the update check, and only in a copy from GitHub, installed or portable:

- At start and every 24 hours, it asks GitHub over HTTPS for the list of Navpaky's releases. When there is a newer one, it downloads that release and its signature from there; a copy installed for all users only checks and downloads nothing.
- The request says nothing about you, your settings or what you type. Like any website, GitHub sees the address it came from (your IP address).
- Turn it off with "Check for updates automatically" in Settings → General. "Check for updates" in the tray menu still checks when you choose it.
- The Microsoft Store copy doesn't do this; Windows updates it through the Store. Neither does a portable copy in a folder it can't write to.

A link or a page Navpaky offers opens in your browser only when you choose it.

## If reports ever return

Reports and the sign-up may come in a later version, once a server exists. They would then be off until you turn them on in that version; a switch turned on in version 1.0.0 doesn't count. The rest of this section and the tables further down say what would be sent, and nothing else would be.

Navpaky sees every keystroke, so nothing about the user leaves the computer unless they agreed, and what leaves is limited to the fields below (spec `telemetry`). Typed text, Words, Renderings, Protected and Learned Words, clipboard content, window titles, the Windows user name, file paths inside the user profile and memory dumps are never sent.

Consent lives in `DiagnosticsConsent`: both parts are off by default. They are saved as `reportConsent` in `settings.json`; the `diagnosticsConsent` that version 1.0.0 saved is never read. The welcome window's one switch, shown only when both report servers exist, sets both; Settings → Diagnostics and privacy sets them separately, each shown only with its server. Turning a part off stops it at once and drops what was not sent yet. The last 10 requests are kept in `sent.jsonl` in the data folder and shown under "Show what was sent" exactly as sent; the email sign-up is never kept.

The endpoints are fixed in `src/Navpaky.App/Telemetry/TelemetryEndpoints.cs`, HTTPS only with standard certificate validation. All are unset in this version. Whoever sets one updates the top of this page, the user guide and the READMEs in the same change.

## Words that stay on the PC

- The last Word typed is kept in memory for at most 2 minutes, so that the quick panel can offer to never correct it again (spec `keyboard-capture`). It is dropped at once in a Password Field or an elevated window, is not written to disk or a log for this, and is shown only after the user chose the offer; choosing it makes the Word a Protected Word.
- Only when "Fix the previous word" is chosen in Settings → Hotkey (it is not by default), the last 10 Words of the current line are kept in memory for at most 10 seconds after the last key or correction, so that pressing the Hotkey again can correct them (spec `keyboard-capture`). They are dropped at once on a click, a focus change and a Layout Switch by the user, and also by the first key typed after a pause of more than 2 seconds; they are never kept in a Password Field or an elevated window. They are never written to disk, a log, telemetry or the clipboard.
- Only when a typo switch in Settings → Correction is on (all are off by default), Navpaky remembers whether the last Word was a common one: a yes or a no, never the Word. It is forgotten with the next Word and on anything that breaks the line of text, such as Enter, a click or another window (spec `keyboard-capture`). Undoing a typo correction makes the typed Word a Protected Word, as with any automatic correction, and Protected Words are kept in `words.json`.
- **Export…** in Settings → Apps and words writes the Protected and Learned Words as readable text to a file the user picks. Nothing else writes such a file, and Navpaky sends it nowhere.

## Microsoft Store copy

Like a GitHub copy, the Store copy sends no reports, and it doesn't check GitHub for updates either. It keeps its settings, word lists, statistics, Incidents, `sent.jsonl` and the word-analysis log in its package folder, `%LOCALAPPDATA%\Packages\<package family>\RoamingState` and `LocalState`, instead of `%APPDATA%\Navpaky` and `%LOCALAPPDATA%\Navpaky`. Windows deletes that folder when the Store copy is uninstalled. Bringing settings over from a GitHub copy copies only `settings.json`, `words.json` and the statistics (`stats.json`), on the PC; a report switch turned on in version 1.0.0 doesn't come along.

## Crash and freeze reports

Consent: `CrashReports`. Sent through Sentry for unhandled exceptions and for freezes of the UI or engine thread longer than 2 seconds. Each report is rebuilt from this list before it is sent (`ReportAllowlist`):

| Field | Content |
|---|---|
| Exception type | .NET type name, or `Navpaky.Freeze.Ui` / `Navpaky.Freeze.Engine` for a freeze |
| Mechanism | how it was caught (type, handled) |
| Stack frames | module (assembly name), function, line, whether it is Navpaky's code; no local variables, no file paths |
| Release | Navpaky version |
| OS | "Windows" and its version |
| `incidents` tag | Incident types of the last 10 minutes, such as `InputFrozen` |
| Level, event id, time | set by Sentry |

Exception messages, user, request, extra data, breadcrumbs, device and server names, loaded modules and attachments are dropped. Freeze stacks are read from an in-memory snapshot of the process; the snapshot is never written or sent. "Show what was sent" lists a report when it is handed to Sentry, in the form above; Sentry keeps no offline copy, so a report that fails to arrive is dropped but still listed.

## Usage Digest

Consent: `UsageDigest`. At most once a day, an hour or so after Navpaky starts, covering the day before. A digest that could not be sent is not retried; the next day sends that day's counters.

| Field | Content |
|---|---|
| `schemaVersion` | 1 |
| `requestId` | random UUID of this request only, for server de-duplication; it identifies nothing across days |
| `day` | the local date the counters cover |
| `environment` | see below |
| `settings` | see below |
| `counters` | `analysed`, `autoCorrections`, `manualCorrections`, `undos`, `correctDecisions`, `deferDecisions`, `keepDecisions`, `protectedDecisions`: counts of that day |

`environment`: `appVersion` (Navpaky version), `osVersion` (Windows version), `uiLanguage` (UI culture name such as en-US), `layoutLanguages` (two-letter codes of the installed Layouts' languages).

`settings` (on/off): `autoCorrection`, `launchAtSignIn`, `cursorIndicator`, `switchSound`, `statistics`, `autoCheckForUpdates`.

## Setup signal

Consent: `UsageDigest`. Once, when the welcome window closes.

| Field | Content |
|---|---|
| `schemaVersion`, `requestId`, `environment`, `settings` | as in the Usage Digest |
| `layoutCount` | number of installed Layouts |
| `coveredLanguageCount` | number of their languages Navpaky has a profile for |
| `progress` | `triedCorrection` (a Correction happened in the try-it field), `closedWithDone` (closed with Done rather than the window's X) |

## Email sign-up

Sent only when the user presses Sign up, on its own request and never linked to a report. Navpaky forgets the address once the server accepted it.

| Field | Content |
|---|---|
| `schemaVersion` | 1 |
| `email` | the address the user entered |
| `newVersions` | the user wants news of new versions |
| `reportedProblems` | the user wants news about problems they reported |

## Review checklist for changes to telemetry

- A new field goes into a record in `src/Navpaky.Core/Telemetry/Schemas` and into this document; the schema and document tests fail until both agree.
- No field name or value may carry text the user typed or saw: the schema test rejects names like text, word, title, path, user, name, window.
- No identifier may outlive one request.
- A new crash-report field is added to `ReportAllowlist` on purpose, never by passing Sentry's event through.
- The change gets a `security-audit` review (docs/agents/orchestration.md).
