# Tasks

Every task with logic starts with its failing test. Commit per group.

## 1. Consent

- [x] 1.1 Save the consent as `reportConsent` and never read `diagnosticsConsent` (D3). Verify: tests that a 1.0.0 file with both consents on gives none and keeps its other settings, that the new field round-trips, that the old name is not written, and that the Store import brings no old consent.

## 2. Offer only what has a server

- [x] 2.1 `TelemetryEndpoints` as a value with `Shipped` and what it offers (D1); `TelemetryHost` receives it. Verify: tests for none, each endpoint alone, both report endpoints.
- [x] 2.2 Diagnostics page: collapse cards and rows, note at the foot of its card (D1, D2). Verify: tests of the shown page's UI Automation tree and tab stops with none, crash reports only, sign-up only and all; `SettingsAutomationTests` and `WindowFitTests` in both states.
- [x] 2.3 Welcome step 3 without the switch (D1, D2). Verify: view-model and window tests in both states; fit tests in both states.

## 3. Documents

- [ ] 3.1 `docs/privacy.md`: what this version sends and doesn't, near the top. Verify: every claim about traffic checked against the code; `PrivacyDocumentTests` pass.
- [ ] 3.2 User guide, 13 READMEs, `docs/manual-tests/deferred-by-hand.md`, roadmap N7a and the backend under "After 1.1.0". Verify: no user-facing document names a hidden control as present.

## 4. Finish

- [ ] 4.1 Every interface and wizard text that mentions sending is still true with the controls hidden. Verify: search of both `Strings.resx`; findings in the PR.
- [ ] 4.2 Release build without warnings, all tests, `openspec validate --strict`, `security-audit` review in guidance mode recorded in the PR.
