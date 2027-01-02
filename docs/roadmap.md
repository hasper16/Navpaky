# Roadmap

Implementation order of the OpenSpec changes in `openspec/changes/`. Apply them in this order with `/opsx:apply <change>`; each one lists its dependencies in `proposal.md`.

| # | Change | Capability | Depends on |
|---|---|---|---|
| 1 | `bootstrap-solution` | app-lifecycle | — |
| 2 | `add-language-profiles` | language-profiles | 1 |
| 3 | `add-language-scorer` | wrong-layout-detection | 2 |
| 4 | `add-keyboard-capture-and-layouts` | keyboard-capture, layout-management | 1, 3 |
| 5 | `add-text-replacement` | text-replacement | 4 |
| 6 | `add-auto-correction` | auto-correction | 3, 4, 5 |
| 7 | `add-manual-correction` | manual-correction | 5 |
| 8 | `add-word-learning` | word-learning | 3, 5, 7 |
| 9 | `add-tray-and-settings-ui` | tray-and-settings | 6, 7, 8 |
| 10 | `add-statistics-and-diagnostics` | statistics-and-diagnostics | 6, 9 |
| 11 | `add-auto-update-and-installer` | auto-update | 1, 9 |
| 12 | `add-onboarding` | onboarding | 9, 11 |
| 13 | `add-telemetry` | telemetry | 10, 12 |
| 14 | `add-ui-localization` | localization | 9–13 |
| 15 | `add-final-acceptance` | — (by-hand acceptance and fixes) | 1–14 |

Changes 2–3 (pure logic) and 4 (Windows interop) can be built in parallel after 1. Changes 10 and 11 can run in parallel after 9. Onboarding comes after the installer because its "install properly" offer and its installed-location check need the Velopack install root.

Tooling changes sit outside the numbered order: they change how agents work on the repo, not the product, so the orchestrator may run them alongside the product changes.

| # | Change | Capability | Depends on |
|---|---|---|---|
| T1 | `add-agent-dev-tooling` | agent-dev-tooling (Graphify, ponytail, curated agent-skills, security-audit review step) | — |

Platform changes move the runtime or SDK. They run between product changes, when no other change is open, because they touch every project.

| # | Change | Capability | Depends on |
|---|---|---|---|
| P1 | `upgrade-to-dotnet-11` | keyboard-capture (input times survive sleep) | 1–15 |

Design changes reshape the look and feel after the product is complete.

| # | Change | Capability | Depends on |
|---|---|---|---|
| D1 | `redesign-visual-identity` | tray-and-settings, onboarding, app-lifecycle (new mark, palette, quick panel, one-page settings, splash) | 1–15, P1 |
| D2 | `fix-redesign-findings` | tray-and-settings (theme following, accent, fonts, licences, quick panel Language key) | D1 |

Installer changes replace Velopack's one-click setup with Navpaky's own wizard (owner decision, 2026-11-24; approved prototype v3.1). They run in order, one at a time.

| # | Change | Capability | Depends on |
|---|---|---|---|
| I1 | `add-install-wizard` | install-wizard (new), auto-update, onboarding, telemetry: branded per-user wizard (language, licence, folder, shortcut, sign-in, Welcome back / Start fresh), hand-off of choices to the install hook, slimmer Welcome with one telemetry consent, single signed `NavpakySetup.exe` | D2 |
| I2 | `add-machine-wide-install` | install-wizard, auto-update: "All users" into Program Files, with the 2026-11-24 live-run workarounds (HKLM entry and elevating uninstall, shared Start-menu link, per-user autostart through Active Setup, no apply-on-start, closing Navpaky in every session before an update, cleanup of the per-admin Installed apps entry) | I1 |
| I3 | `resolve-duplicate-install` | auto-update: a per-user install beside the all-users one is found and offered for removal, keeping the user's data and sign-in choice; the approver's per-user Installed apps entry is saved and put back; fixed display values and its own key name for the all-users entry. Merges before the first release | I2 |
| I3a | `tidy-install-leftovers` | auto-update, install-wizard: I3's follow-ups. An orphan per-user Installed apps entry and saved copy are removed at start once their folder is provably gone; the wizard ignores a stale entry on the updater-only fallback folder and can install there; the all-users uninstall keeps the same account's per-user sign-in entry, shortcut and data; a manifest read error leaves a type-only trace. Merges before I4 and the first release | I3 |
| I4 | `update-all-users-beside-own-install` | install-wizard, auto-update: with a per-user install beside an older all-users one, the wizard can also update the all-users copy ("For all users" as an update only: no choices applied, the user's own copy, data and sign-in left as they are, their Start-menu shortcut put back); Navpaky explains in a window why removal isn't offered yet and links to the releases page. Merges before the first release | I3a |

Initiative after I2 (owner, 2026-11-24): **Portable and use without admin rights**. The goal: a user can run Navpaky on a PC they don't administer, such as a corporate PC, without asking IT. The owner chose V2 first and decided V1's data location on 2026-12-10 (asks the user on first start, falling back to the profile on read-only folders). V3 is deferred: there is no certificate yet (owner decision, 2026-12-15), so the first release ships unsigned through V5, and V3 resumes after it.

| # | Item | Scope | Depends on |
|---|---|---|---|
| V1 | `add-portable-zip` | app-lifecycle, auto-update, onboarding, tray-and-settings: `Navpaky-Portable.zip` built from the V2 folder layout; first-start data-location prompt (`In my profile` / `Next to Navpaky`, or profile fallback with a one-time notice if read-only), no Installed apps or autostart entry by default, verified in-place updates when writable (disabled with explanation in Settings when read-only), and "Remove data from this PC" | I1, V2 |
| V2 | `publish-as-folder` | app-lifecycle, install-wizard, auto-update: the app publishes as a self-contained folder, so nothing is extracted to `%TEMP%` at start; a second wizard download `NavpakySetup.zip` (the wizard as a folder, Velopack's setup beside it) runs nothing from `%TEMP%`; the update signature check accepts runtime and library files signed by a fixed list of third-party publishers | — |
| V3 | `add-code-signing` (deferred) | A real code-signing certificate for every executable, including the wizard. SignPath Foundation declined for now; reapply after the first release. The design is parked in draft PR #80; reviving it adds Authenticode on top of V5's release signature | V5, first release |
| V4 | Blocked by policy | A clear "blocked by your organization's policy, contact IT" message where Navpaky can detect it, and an IT page explaining how to allow Navpaky by publisher. Waits for V3: without a certificate there is no publisher to allow | V3 |
| V5 | `release-without-code-signing` | auto-update, install-wizard: the first release ships without Authenticode; every update carries an ECDSA release signature checked against a key built into the app, releases list SHA-256 hashes and explain SmartScreen's "More info → Run anyway". Merges before the first release | V1, I4 |
| V6 | `add-store-package` | store-package, install-wizard, app-lifecycle, tray-and-settings: an unsigned MSIX package for the Microsoft Store, which signs it, as a second channel beside GitHub Releases; packaged mode (data in the package folder, Store updates, sign-in through a startup task); one installed copy per user across both channels, with a one-time import into the Store copy. Partner Center steps are the owner's | V5 |
| V7 | `move-update-key-to-p384` | auto-update: the release key moves to ECDSA P-384 (SHA-384); v0.2.3+ trusts only it, and every release also carries a legacy P-256 line so v0.1.0–v0.2.2 copies keep updating until the owner drops it. Merges before v0.2.3 | V5 |
| V8 | `drop-legacy-update-signature` | auto-update: releases sign with the P-384 key only and the legacy P-256 line, key file and signing code are removed (owner decision 2026-12-21, overriding V7's 6-month rule: v0.1.0–v0.2.2 copies exist only on the owner's machines, which move to v0.2.3 first). Merges before v1.0.0 | V7 |
| V9 | `add-store-badge` | auto-update: every release's notes open with Microsoft's "Get it from Microsoft" badge linked to the Store listing; the README is rewritten for users (install, set up, everyday use, links to the docs) and its build steps move to `docs/development.md`; the v1.0.0 body gets the badge after merge (owner request 2026-12-21) | V6 |

Out of scope: any workaround that bypasses application control (AppLocker/WDAC), removable-media blocking or EDR/antivirus, and IT deployment tooling (Intune/SCCM/GPO, ADMX policies, silent IT installs).

Version 1.1.0 (owner decision, 2026-12-22) follows the v1.0.0 release. Its changes run in order, one at a time. There will be no Russian or Belarusian interface.

| # | Change | Capability | Depends on |
|---|---|---|---|
| N1 | `close-1-0-followups` | auto-update, store-package: the offer to remove a second install waits for Welcome to close instead of for the next start; every kind of partly failed import into the Store copy has a tested message | V6 |
| N2 | `add-interface-languages` | localization, install-wizard: the interface in German, Polish, Spanish, French, Kazakh, Czech, Italian, Portuguese, Turkish, Greek and Bulgarian, with a README translation for each | N1 |
| N3 | `improve-quick-panel-and-word-lists` | tray-and-settings, word-learning, statistics-and-diagnostics: the word lists can be exported, imported and searched; the quick panel can leave the current Word alone from now on, switch straight to a chosen Layout, show the week's total and the time saved, and pause Navpaky for a day | N2 |
| N4 | `fix-earlier-words-by-hotkey` | manual-correction, text-replacement, keyboard-capture, word-learning, tray-and-settings: a setting for what the Hotkey does when pressed again after a Manual Correction: undo the Correction (default) or fix the previous Word, one Word further back with each press. After an Auto Correction it still undoes, and Ctrl+Z undoes with either choice. The earlier Words are kept in memory only, for a short time | N3 |
| N5 | `add-typing-languages` | language-profiles, wrong-layout-detection: the first batch of further languages that Navpaky corrects while typing: Belarusian, Bulgarian, Kazakh, Georgian, Armenian and Hebrew | N4 |
| N6 | `support-altgr-and-dead-keys` | keyboard-capture, wrong-layout-detection, language-profiles: Words typed with AltGr or dead keys get a Rendering in each Layout | N5 |
| N7 | `add-more-typing-languages` | language-profiles, wrong-layout-detection: the second batch of languages that Navpaky corrects while typing: Polish, Czech, Greek, German, Spanish, French, Italian, Portuguese, Turkish, Slovak, Hungarian, Romanian and Lithuanian. A rare word that would wait for the next one is learned when the user corrects it by Hotkey. Thai and Korean are not in 1.1.0 | N6 |
| N7a | `hide-telemetry-until-backend` | telemetry, onboarding: the report switches, "Show what was sent" and the email sign-up are hidden until the server each one needs exists, and a consent given before that does not count (owner decision, 2026-12-24) | N7 |
| N8 | `correct-typos` | auto-correction, tray-and-settings: Navpaky can also correct typos in a Word, without a Layout Switch: swapped neighbouring letters (every Language but Hebrew and Georgian) and two kinds marked experimental: a neighbouring key (Ukrainian and English) and the Ukrainian е/и mix-up. The missing space moved to P3 (owner decision, 2026-12-25). Each kind has its own switch, all off by default; decisions use only the word data shipped with Navpaky, and typed Words are not recorded | N7a |
| N9 | `close-1-1-findings` | none (tools and documents): the desktop-check sets undo last, pass a line only when its subject happened, put back every data file of Navpaky they change, and say why a key was not confirmed in VS Code. No product fix joins it: 1.0.0 and 1.1.0 behaved the same in the comparison | N8 |

macOS and Linux (owner decision, 2027-01-01): a macOS app in Swift and a Linux app in Rust with GTK 4, both on the engine of `Navpaky.Core` as a native library (ADR 0007). Each change is a short branch with its own PR into `main`. E1 comes first; after it the two systems go on side by side, each in its own order. Work has started on E1 and on the proposals of M1 and L1; the rows after them are the planned order and get their scope when they are proposed.

| # | Change | Capability | Depends on |
|---|---|---|---|
| E1 | `add-engine-library` | engine-library (new): `Navpaky.Core` as a shared library with a C interface for Windows, Linux and macOS, with messages in JSON, a key table for each system, and CI on all three | N9 |
| M1 | `add-macos-typing-prototype` | A Swift program under `macos/` that reads keys, retypes a Word and switches the Layout, with the permissions each step needs. It shows what works on a real Mac before any app is built | E1 |
| M2 | macOS app (no change name yet) | Menu bar app with Auto Correction, Manual Correction and Undo, Password Fields, Excluded Apps, settings and word lists | M1 |
| M3 | macOS release (no change name yet) | Signing, notarization, packaging and updates; needs the owner's Apple Developer account | M2 |
| L1 | `study-linux-input` | linux-typing (new): a study and a prototype in Rust under `linux/` that reads keys, retypes a Word and switches the Layout on GNOME and KDE under Wayland, with evidence from virtual machines. X11 is left out: GNOME 50 and Plasma 6.8 have no X11 session | E1, only for the check that loads the engine library |
| L2 | Linux app (no change name yet) | GTK 4 app with the same functions as M2 | L1 |
| L3 | Linux release (no change name yet) | Packages and updates | L2 |

After 1.1.0 (proposals, not scheduled):

| # | Change | Capability | Depends on |
|---|---|---|---|
| P2 | telemetry backend (no change name yet) | telemetry, onboarding: a server for crash reports, Usage Digests, the setup signal and the email sign-up. Setting its endpoints brings the hidden controls back; the change also decides how existing users are asked, updates `docs/privacy.md`, the user guide and the READMEs, and runs the by-hand checks of `add-telemetry` | N7a; a service chosen by the owner |
| P3 | missing space between Words (no change name yet) | typo-correction: "ofthe" becomes "of the". Held back from N8: the shipped word lists lack many compounds and prefixed verbs, so right words would be split. It needs a dictionary that knows them, chosen with its licence and size | a dictionary approved by the owner |
| P4 | warm up the engine at start (no change name yet) | wrong-layout-detection: the first Word of a process takes 20 to 25 ms in the engine (13 to 22 ms in 1.0.0), against the 5 ms of the spec; from the second Word on it takes about 1 ms. It was still corrected in 5 of 5 runs of each version. Navpaky could decide one invented Word when it starts, before the user types | 1.1.0 released |

T1 can run in parallel with changes 12–15: it touches no file under `src/`, `tests/` or `tools/Navpaky.DesktopChecks/`. Its global installs reach only sessions started after them, so implementers already at work keep their tools until their change ends.

By-hand checks are not a merge gate for changes 1–14: each change appends them to `docs/manual-tests/deferred-by-hand.md`, and change 15 is the owner's single pass over that file plus the fixes for what fails (owner decision, 2026-11-14).

Sources: the owner's reverse-engineering notes (kept outside the repository), `GLOSSARY.md` (terms), `docs/adr/` (decisions).
