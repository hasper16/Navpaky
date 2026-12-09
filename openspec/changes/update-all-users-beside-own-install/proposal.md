# Proposal

## Why

`resolve-duplicate-install` (I3) offers to remove a per-user install beside the all-users one only when the all-users copy is the same version or newer, so an older copy never takes over newer data. A per-user copy updates itself, while the all-users copy changes only through the wizard, so after a release or two the all-users copy is usually older and the offer is withheld (I3 design D10). The same user can't fix that: with both installs the wizard allows only "Just for me". The owner approved this change's direction on 2026-12-01 (I3 D10, option (b) with the (d) window); it must merge before the first release, so that every released wizard has the update mode.

## What Changes

- **Wizard update mode.** When the user's own install is found as today, an all-users install is registered, its version can be read, and this wizard's version is newer, the Folder page also allows "For all users", as an update of the all-users copy only. "Just for me" stays selected by default and keeps today's behavior. Otherwise the wizard works as today.
- "Start fresh" makes "For all users" unavailable in that state, with a reason: both copies share the user's data.
- "For all users" in this mode skips Options, writes no hand-off file and deletes a leftover one in the user's account first (nothing starts if it can't). The user's own copy, settings, data, sign-in entry and Active Setup mark are not written.
- The elevated step refuses this mode unless the all-users install is still registered and older than the wizard, checked again right before Velopack's setup starts. So no wizard can downgrade the all-users copy this way.
- When the same person approves, the wizard puts back their own Start-menu shortcut to the per-user copy after the elevated step, unelevated. If that fails, the Done page says so.
- The Done page says that the copy for all users was updated, and "Start Navpaky now" is off by default in this mode.
- **Window in Navpaky.** When both installs are detected as in I3 and the all-users copy is older, Navpaky shows a window, at I3's time and with its 7-day wait, that explains why the removal isn't offered yet and how to update the all-users copy. "Get the new version" opens the fixed releases page.
- New English and Ukrainian texts, from I3 design D10.
- Roadmap: row I4 after I3a.

No breaking changes. No released build exists.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `install-wizard`: "An existing install keeps its mode" changes for both installs with an older all-users copy; new requirements for the update mode, its elevated check, the Start-menu shortcut and its Done page.
- `auto-update`: the window for an older all-users install; "Versions that allow removal" points to it.

## Impact

- `src/Navpaky.Setup`: install lookup (versions of both installs), Folder page modes and reason texts, page flow (skip Options), hand-off file handling, the elevated step's arguments and checks, Start-menu shortcut put-back, Done page.
- `src/Navpaky.App`: the duplicate-install check gets an "older all-users" result and a window for it; two new texts.
- `src/Navpaky.Core`: a small SemVer precedence comparer, so the wizard compares versions without a Velopack reference (design D1).
- `src/Navpaky.Win32`: reads only, through the existing manifest reader and `MachineInstall`; no new elevated access.
- Security-sensitive: the installer's elevated step and process starts. The PR gets a `security-audit` review in guidance mode.
- No new dependencies, no settings changes (the window reuses `DuplicateOfferAfter`).
- VM checks in `docs/manual-tests/update-all-users-beside-own-install.md`, run by the orchestrator.
- Depends on I3 and I3a (merged).
