# VM checks: update-all-users-beside-own-install

The orchestrator runs these in the Hyper-V lab VM used for `resolve-duplicate-install` and `tidy-install-leftovers`, not on the owner's desktop. No `tools/Navpaky.DesktopChecks` set changes. Each check names its evidence; record counts and hashes, never paths inside a profile, words or window titles.

**Builds:** three versions of this branch, `0.2.0`, `0.3.0` and `0.4.0`, each with `NavpakySetup.exe` (wizard) and Velopack's `navpaky-app-win-Setup.exe`. Build each wizard with `-p:Version=<same version>` as `release.yml` does: the update mode compares the wizard's own version (design D1), and a local build without it reports `1.0.0`.

**Accounts:** `TU1` (administrator), `TU2` (standard user), and the approving administrator used in the I3 lab.

**State helper:** the I3 lab's state script (`c1`), plus: the all-users version (`%ProgramFiles%\Navpaky\current\sq.version`), the user's `Programs\Navpaky.lnk` target kind (per-user, all-users, none), the shared Start-menu shortcut (present), `%LOCALAPPDATA%\Navpaky\install-choices.json` (present), the Active Setup mark (present, hash).

**Undo:** restore the VM checkpoint taken before each check.

## 5.3 The wizard updates an older all-users install (design D1–D7)

Setup for each run: all-users `0.2.0` through the wizard; the account's per-user `0.3.0` through the wizard ("Just for me"), started once so its entry is saved. Run `c1`.

1. **Another approver.** As TU2, run the `0.4.0` wizard, choose "Use previous settings", reach the Folder page. **Pass:** "Just for me" is selected, "For all users" is enabled, and the text says both are possible (`FolderModeBoth`). Select "For all users": the folder is `%ProgramFiles%\Navpaky`, the step count drops by one and the button says Install. Press Install and approve with the other administrator. **Pass:** Done says the copy for all users was updated; "Start Navpaky now" is unchecked. `c1`: the all-users version is `0.4.0` and Installed apps lists it once; TU2's per-user folder, entry, data hashes, Run value, `StartupApproved` byte and Active Setup mark are unchanged; no `install-choices.json`; TU2's Start-menu shortcut still starts the per-user copy.
2. **Same person approves.** As TU1, repeat step 1 and approve as TU1. **Pass:** as step 1, except TU1's per-user Installed apps entry may be missing until the next start; TU1's `Programs\Navpaky.lnk` starts the per-user copy again (put back unelevated), and the shared shortcut also exists. Start the per-user copy: `c1` shows the entry back (I3 D9).
3. **Start fresh.** As TU2, choose "Start fresh" and confirm. **Pass:** on the Folder page "For all users" is disabled and the text says to go back and choose "Use previous settings" (`FolderModeFresh`). Go back, choose "Use previous settings": "For all users" is enabled again. Close the wizard; nothing changed (`c1`).
4. **Not older.** With all-users `0.4.0` and per-user `0.3.0`, run the `0.4.0` wizard as TU2. **Pass:** "For all users" is disabled and the page says Navpaky is already installed for this account, as before I4.
5. **Updated in the meantime.** As TU2, reach the Folder page with "For all users" selected. Meanwhile, as another administrator, update the all-users install to `0.4.0` with the wizard from an account without a per-user install. Then press Install as TU2 and approve. **Pass:** the install fails with "The install failed…", Retry and Close; the all-users version stays `0.4.0`; TU2's state is unchanged.
6. **Declined prompt.** Press Install in the update mode and decline UAC. **Pass:** the declined message, Retry and Close; nothing changed.
7. **Start Navpaky now.** After step 1 with the per-user copy running, check "Start Navpaky now" and Finish. **Pass:** the all-users copy starts and exits at once (one Navpaky per session); the per-user copy keeps running.

## 5.4 The window and then the removal offer (design D8)

Setup: as TU2, all-users `0.2.0`, per-user `0.3.0`, no wait set (`DuplicateOfferAfter` empty).

1. Start the per-user copy, type in Notepad for 40 s. **Pass:** after about 30 s the window "Navpaky is installed twice" appears with the older-copy text and "Get the new version" / "Not now"; every key still reaches Notepad; no removal is offered.
2. Press "Get the new version". **Pass:** the browser opens the releases page; the window closes; `DuplicateOfferAfter` stays empty. Restart Navpaky: the window comes back after 30 s.
3. Press "Not now". **Pass:** `DuplicateOfferAfter` is about 7 days ahead; restart: nothing appears. Move the clock 8 days ahead and restart: the window appears again. Move the clock back.
4. Do check 5.3 step 1 (update the all-users copy to `0.4.0`), clear the wait, update the per-user copy to `0.4.0` or leave it at `0.3.0`, and start the per-user copy. **Pass:** after 30 s the removal offer appears instead of the window; "Remove my copy" removes the per-user copy as in I3, keeping the data (hashes) and the sign-in choice.

## Results

Run in the lab VM on 2026-12-09 at dfcd0b0 (code as at a31ef1f), with no checkpoint restores. The lab builds were **unsigned**, because the lab's test signing certificate had expired: the wizard does no publisher check, and the updater, which checks signatures, isn't part of these checks. UAC showed "Unknown publisher". The older all-users copy was the `tidy-install-leftovers` build `0.2.0`; this branch was built as `0.3.0` and `0.4.0`. The test user's old wait from the I3 lab was cleared in its settings file before 5.4.

- 5.3 step 1: PASS, except that the self-approval part is deferred: the lab has no administrator who holds a per-user install, so another administrator approved. All-users `0.4.0`, listed once; the per-user copy, entry, saved copy, data hashes, Run value, `StartupApproved` and Active Setup mark were unchanged; no `install-choices.json`; the user's Start-menu shortcut still targets the per-user copy.
- 5.3 step 2: deferred to `deferred-by-hand.md` for the same reason.
- 5.3 step 3: PASS. Start fresh disables "For all users" with the go-back note; "Use previous settings" enables it again; nothing changed.
- 5.3 step 4: PASS. With all-users `0.4.0` the mode is locked as before I4.
- 5.3 step 5: PASS. Another account updated the all-users copy to `0.4.0` while the user waited on the Folder page; Install then showed "The install failed…" with Retry and Close, and the user's state was unchanged.
- 5.3 step 6: PASS. A declined prompt shows the failed page with Retry and Close, as for every elevated install since I2; nothing changed.
- 5.3 step 7: PASS. "Start Navpaky now" checked after the update: the all-users copy started and exited at once; the per-user copy kept running.
- 5.4 step 1: PASS. The window appeared about 30 s after the start without taking focus; typing went on in the other app; no removal was offered.
- 5.4 step 2: PASS. "Get the new version" opened the browser and closed the window, and set no wait; the window came back after a restart. The address wasn't readable under the browser's first-run screen.
- 5.4 step 3: PASS for "Not now" (the wait was exactly 7 days, and nothing appeared after a restart). The clock move is deferred to `deferred-by-hand.md`: the lab doesn't change the guest clock.
- 5.4 step 4: PASS. After the update, the per-user copy showed the removal offer; "Remove my copy" removed the per-user copy, the data and settings hashes were unchanged, and the Run value moved to the all-users copy.

## By hand

5.3 step 2 and the clock part of 5.4 step 3 are in `deferred-by-hand.md` under this change. Looks and wording of the new texts are covered by the deferred I3 checks of the same windows.
