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

**Pass:** before the start by hand, TU2's Run value still names the removed all-users launcher; after it, the value names TU2's per-user launcher, `StartupApproved` is unchanged, and the next sign-in starts the per-user copy.

## 5.5 Updater-only folder in the wizard (design D2)

1. Start from a checkpoint with **no all-users install** (otherwise the wizard locks to "For all users"). As TU2, install `0.1.0` through Velopack's setup into `%LOCALAPPDATA%\navpaky-app`, quit it, then delete its `current` folder and `Navpaky.exe` by hand, keeping `Update.exe`, `packages` and the HKCU entry. Run `c1`: the folder holds only the updater and packages, the entry names it, and no HKLM `Navpaky` entry exists.
2. Run the `0.2.0` wizard.

**Pass:** "For all users" is not disabled because of a per-user install; the Folder page doesn't say Navpaky is already installed and lets the folder change. Choosing that folder with "Just for me" shows no "not empty" message and no extra files; the install finishes and Navpaky starts from it; `c1` shows a complete install with its entry.

3. Add a file `notes.txt` to an updater-only folder and pick it in the wizard; then repeat with a file named `packages` instead of the folder. **Pass:** in both cases Next is disabled and the page says the folder is not empty.

## Results

Not run yet.
