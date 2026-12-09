# VM checks: tidy-install-leftovers

The orchestrator runs these in the Hyper-V lab VM used for `resolve-duplicate-install`, not on the owner's desktop. No `tools/Navpaky.DesktopChecks` set changes. Each check names its evidence; record counts and hashes, never paths inside a profile, words or window titles.

**Builds:** two versions of this branch, as in the I3 lab (`0.1.0` and `0.2.0`), each with `NavpakySetup.exe` (wizard) and Velopack's `navpaky-app-win-Setup.exe`.

**Accounts:** `TU1` (administrator), `TU2` (standard user), and the approving administrator used in the I3 lab.

**State helper:** the I3 lab's state script (`c1`), which records: per-user folder (exists, launcher, app, updater, packages), HKCU `navpaky-app` entry (present, hash), saved copy `HKCU\Software\Navpaky\SavedInstallEntry` (present, hash), HKLM `Navpaky` entry, Run value (target kind: per-user, all-users, none; hash), `StartupApproved` byte, desktop shortcut target kind, data folders (hashes).

**Undo:** restore the VM checkpoint taken before each check.

## 5.3 Orphan per-user entry (design D1)

1. As TU1: all-users install `0.2.0` through the wizard, and a per-user install `0.2.0` through Velopack's setup. Start the per-user copy once, so its entry is saved. Run `c1`.
2. Start the removal from the offer ("Remove my copy") and turn the VM off while Velopack's uninstall is running, as in I3's check 6.7. Turn it on and sign in as TU1. Before any Navpaky starts, run `c1`.
3. Start the all-users copy. Wait 30 s. Run `c1`, and open Settings > Apps > Installed apps.

**Pass:** after step 2, the entry and the saved copy are present and the folder holds no launcher and no `current`. After step 3, the entry and the saved copy are gone, Installed apps lists only the all-users row, and the folder and any `Update.exe` in it are unchanged.

4. Control: as TU2, with a working per-user install beside the all-users one, start each copy twice, and let the per-user copy apply an in-app update from `0.1.0` to `0.2.0`. Run `c1` after each start.

**Pass:** the per-user entry and saved copy stay present throughout (hashes change only with the update).

## 5.4 All-users uninstall beside a per-user install (design D3, D5)

For each sign-in state of TU1's per-user install (on; off in Navpaky; off in Task Manager), with TU1's desktop shortcut pointing into `%ProgramFiles%\Navpaky` (as I3's removal leaves it, or by passing it on):

1. Run `c1`. As TU1, uninstall Navpaky (all users) from Installed apps and approve the prompt as TU1.
2. Run `c1`. Sign out and sign in as TU1.

**Pass:** no data question appears; the data hashes are unchanged; the Run value names the per-user launcher when it was on before, and is missing or still disabled in `StartupApproved` otherwise (byte unchanged); the desktop shortcut starts the per-user launcher; after the sign-in, the per-user copy runs only when sign-in was on.

3. Entry lost: install the all-users build again as TU1 (this deletes TU1's per-user entry), do not start the per-user copy, then repeat steps 1–2. **Pass:** as above; the saved copy found the install.
4. No per-user install: as an administrator without one, uninstall the all-users install. **Pass:** the Run value is gone, the shortcut is removed and the data question appears, as before.
5. Another approver: TU2 has a per-user install whose Run value names the all-users launcher (sign-in on). As TU2, uninstall the all-users install and approve with the other administrator's credentials. Run `c1` as TU2. Start the per-user copy by hand once, run `c1`, then sign out and in.

**Pass:** before the start by hand, TU2's Run value still names a program of the removed all-users install (its launcher, or its app when sign-in was turned on in Navpaky's settings); after it, the value names TU2's per-user launcher, `StartupApproved` is unchanged, and the next sign-in starts the per-user copy.

## 5.5 Updater-only folder in the wizard (design D2)

1. Start from a checkpoint with **no all-users install** (otherwise the wizard locks to "For all users"). As TU2, install `0.1.0` through Velopack's setup into `%LOCALAPPDATA%\navpaky-app`, quit it, then delete its `current` folder and `Navpaky.exe` by hand, keeping `Update.exe`, `packages` and the HKCU entry. Run `c1`: the folder holds only the updater and packages, the entry names it, and no HKLM `Navpaky` entry exists.
2. Run the `0.2.0` wizard.

**Pass:** "For all users" is not disabled because of a per-user install; the Folder page doesn't say Navpaky is already installed and lets the folder change. Choosing that folder with "Just for me" shows no "not empty" message and no extra files; the install finishes and Navpaky starts from it; `c1` shows a complete install with its entry.

3. Add a file `notes.txt` to an updater-only folder and pick it in the wizard; then repeat with a file named `packages` instead of the folder. **Pass:** in both cases Next is disabled and the page says the folder is not empty.

## Results

Run in the lab VM on 2026-12-08. Restores used: none (0 of 8); no checkpoint was created or changed. The VM was turned off hard twice, both for 5.3 step 2 (the first turn-off landed before the uninstall had changed anything, so the step was repeated with a later turn-off). Running `0.2.0`'s Velopack setup over the `0.1.0` per-user install stood in for the in-app update.

Builds: 5.3, 5.4 step 4 and 5.5 ran on builds of `398df79`. 5.4 step 5 failed there and was re-run on builds of `a8e76cd`, whose only change is the sign-in repair (design D5).

Re-run on builds of `d5862a1` on 2026-12-08/09, because that commit changes the saved-copy delete, the profile check and the sign-in repair: 5.3 steps 1–4, 5.4 step 5 and 5.5 step 2 (the mode check) all pass. Restores: none (0 of 8). The VM was turned off hard twice more, both for 5.3 step 2 (again the first turn-off landed before the uninstall started). In 5.4 step 5 a start by hand repaired the Run value, and the next sign-in started the per-user copy.

| Check | Step | Result |
| --- | --- | --- |
| 5.3 | 1: both installs, per-user copy started once, entry saved | pass |
| 5.3 | 2: turned off inside the removal | pass: entry and saved copy present, folder gone |
| 5.3 | 3: all-users copy started | pass: entry and saved copy gone, Installed apps lists 1 row, no file removed |
| 5.3 | 4: control, 2 starts of each copy and an update | pass: entry and saved copy kept; hash changed only with the update, and the copy followed |
| 5.4 | 1–3: administrator with a per-user install | not runnable in the lab (no administrator account there may hold a per-user install); covered by unit tests, listed in `deferred-by-hand.md` |
| 5.4 | 4: all-users uninstall approved by an administrator | pass: the data question appears (the hook runs in the approver's account, which has no per-user install) |
| 5.4 | 5: another approver, at `398df79` | fail: the Run value still named the all-users app after the start by hand |
| 5.4 | 5: re-run at `a8e76cd` | pass: Run value names the per-user launcher, `StartupApproved` unchanged, the per-user copy starts at sign-in |
| 5.5 | 1: updater-only folder with its entry | pass |
| 5.5 | 2: wizard over it | pass: mode not locked, no "already installed", install into that folder works and the app starts |
| 5.5 | 3: extra file; file named `packages` | pass: both refused, Next disabled |

Notes:

- 5.4 step 5 failure: Navpaky's settings switch writes the running app's path (`MachineRoot\current\Navpaky.App.exe`), while the repair matched only the launcher the installers write. Design D5 and the `auto-update` spec were revised, then fixed test first (task 3.5).
- In the re-run, the start that repaired the Run value was the one Velopack's setup makes at its end (a Repair over the per-user install), not a start by hand; the next sign-in started the per-user copy.
- 5.3 step 3: after the all-users start the per-user folder holds `Update.exe` again. Velopack's startup of the all-users copy copies its updater there when its own folder isn't writable; Navpaky removed nothing.
- Observation: twice, the first start right after an install (by Velopack's setup or by the wizard) neither saved the entry copy nor repaired the Run value; a start by hand did. Not reproduced in two later installs. No change made.
