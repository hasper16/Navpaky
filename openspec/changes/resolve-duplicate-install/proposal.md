# Proposal

## Why

One Windows account can end up with both a per-user ("Just for me") install and the all-users install. An all-users install made from another account doesn't look at this user's install. The administrator who approves it can be one of these users. Their own install then also loses its Installed apps entry, so it isn't listed and can't be detected. Velopack's own setup, `navpaky-app-win-Setup.exe`, doesn't look for an all-users install. The two share this user's data and launch at sign-in but update separately. Uninstalling the per-user one today turns off launch at sign-in for both and can delete the data that both use.

The owner chose that Navpaky detects this and offers to remove the per-user install or postpone. They approved the four decisions in the design and option B for D9 on 2026-12-01.

## What Changes

- Navpaky detects both installs from the current user's Installed apps entry and the machine-wide one. It never looks in other users' profiles.
- Whichever install starts first, it offers to remove the per-user one or postpone. The window doesn't take focus. It waits for the Welcome window and comes back after 7 days at the earliest.
- After the user agrees, the all-users install takes over. Only once it runs does it start the per-user uninstall, without elevation. It then checks the result, because Velopack's exit code doesn't show whether the files are gone.
- Removal is offered only when the all-users install is the same version or newer, so an older version never takes over newer data this way. Where the per-user install runs and updates itself, this can block the offer most of the time (design D10). A separate wizard change (I4) is approved as a direction and merges before the first release. It needs its own proposal.
- An all-users install or update can still remove the approving administrator's own Installed apps entry. Each unelevated start of a usable per-user install saves its entry if it passes the checks. After a setup, the next unelevated start of either copy can put it back, also after those checks. Until then, the install may not be listed, and no removal is offered. An install that this code never saved, or one that fails the checks, isn't put back (owner decision, design D9).
- The all-users Installed apps entry gets fixed details, not details from a user's entry.
- This flow keeps the data and asks no data question. Launch at sign-in, on or off, and an existing desktop shortcut pass to the all-users install.
- An ordinary uninstall of the per-user install also keeps the data and passes on launch at sign-in while an all-users install is left. This includes one that is registered but damaged, or whose registration didn't finish. An existing desktop shortcut also passes on if the all-users launcher exists.
- A user who turned launch at sign-in off in their per-user install keeps it off when someone installs Navpaky for all users. The record of that choice is cleared only when no all-users install is left.
- Clear English and Ukrainian messages say when nothing was removed or the removal can't be confirmed.

Both installs can still appear, and they stay if the user postpones. Velopack's own setup stays published. Nothing in this change adds an elevated process.

## Capabilities

### New Capabilities
None.

### Modified Capabilities
- `auto-update`: finding both installs, the offer, the removal and its failures. Changes what a per-user uninstall does while an all-users install is left, which users get launch at sign-in, saving a per-user entry and putting it back, and the fixed details in the all-users entry.
- `app-lifecycle`: a takeover that can't start has its own message, not the one for a second launch with arguments.
- `install-wizard`: corrects the reason why an existing install keeps its mode. The modes don't change. I4 is planned to add an update mode (design D10). The rules for saving an entry and putting it back are in `auto-update`.

## Impact

- `src/Navpaky.App`: detection, saving the entry and putting it back at start, the offer and takeover in `App`, the removal and its checks, the uninstall and install hooks, one new setting (when to offer again), and new English and Ukrainian texts.
- `src/Navpaky.Win32`: `SignInLaunch` can change only the program it starts. `MachineInstall` checks whether the all-users install can be used and whether one is left. It can clear the user's Active Setup mark, and no longer takes the all-users entry's details from HKCU. `SavedInstallEntry` is new, and the manifest reader moves here from Setup. The check for running Navpaky processes is also available to unelevated code.
- `src/Navpaky.Setup`: uses the shared manifest reader, with the same behavior, exit codes and messages. The elevated step gets no new HKCU access. Its only change is that the all-users entry gets fixed details. There is no new elevated process.
- Security-sensitive: the installer's elevated step, the uninstall, process starts and `src/Navpaky.Win32`. The PR gets a `security-audit` review.
- No new dependencies. The settings file gets one optional value and keeps its schema version.
- Roadmap: this would be I3, after `add-machine-wide-install`. The implementation adds the row. `update-all-users-beside-own-install` is I4. The owner approved its direction on 2026-12-01, after this change and before the first release. It needs its own proposal and approval.
