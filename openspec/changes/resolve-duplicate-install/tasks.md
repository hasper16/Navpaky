# Tasks

## 1. Settings and detection (design D1, D6)

- [x] 1.1 Test first: the optional `DuplicateOfferAfter` setting is null when missing, survives a save and keeps the schema version. Verify: `dotnet test tests/Navpaky.Core.Tests --filter "FullyQualifiedName~Settings"` passes, with new tests for these cases.
- [x] 1.2 Test first: `MachineInstall.IsUsable()` for an unregistered install, each missing file and a complete install. Verify: `dotnet test tests/Navpaky.Win32.Tests --filter "FullyQualifiedName~MachineInstall"` passes.
- [x] 1.3 Test first: move `PackageManifest` and its tests from Setup to `Navpaky.Win32`, and make it return the id and the version. Cover a missing, locked or malformed file, a missing id or version, and a valid file. Setup uses the shared reader and handles a missing id, a missing version and errors as before. In App, cover a wrong id and a version that `SemanticVersion` can't parse. Verify: `dotnet test tests/Navpaky.Win32.Tests --filter "FullyQualifiedName~PackageManifest"`, `dotnet test tests/Navpaky.Setup.Tests --filter "FullyQualifiedName~MachineSetup|FullyQualifiedName~SetupRunner"` and `dotnet test tests/Navpaky.App.Tests --filter "FullyQualifiedName~InstallManifest"` pass.
- [x] 1.4 Test first: the per-user install. Cover:
  - a missing, stale, relative or portable entry, the all-users root, and each missing file;
  - a custom folder inside the profile, one outside it, one whose path only starts like the profile's, and a folder link at each level;
  - the fallback folder with only `Update.exe` and packages.

  Verify: `dotnet test tests/Navpaky.App.Tests --filter "FullyQualifiedName~PersonalInstall"` passes.
- [x] 1.5 Test first: `DuplicateInstalls` started from each install, from a development folder, from an unregistered copy and elevated. Cover an all-users version that is the same, newer, older or unreadable. Verify: `dotnet test tests/Navpaky.App.Tests --filter "FullyQualifiedName~DuplicateInstalls"` passes.

## 2. Sign-in choice, shortcuts and uninstall (design D4, D5)

- [x] 2.1 Test first: `SignInLaunch.PassTo` changes only an existing Run value. Cover on, missing and off in Task Manager, old values that start the launcher, the app or the all-users install, and a second call. `StartupApproved` stays the same byte for byte. Verify: `dotnet test tests/Navpaky.Win32.Tests --filter "FullyQualifiedName~SignInLaunch"` passes.
- [x] 2.2 Test first: `MachineInstall.IsLeft()` for every mix of an entry that names `MachineRoot`, is missing or names another folder, and a component that is there or missing. Cover missing files, only files, and an error in either or both checks. An install found by one check counts even if the other throws. Also test that the current user's Active Setup mark can be cleared, also when there is none. Verify: `dotnet test tests/Navpaky.Win32.Tests --filter "FullyQualifiedName~MachineInstall"` passes.
- [x] 2.3 Test first: `PassOn` writes the mark, then passes on sign-in, then a desktop shortcut into the per-user root. Cover no shortcut, one that starts something else, a missing all-users launcher, an error at each step and a second call. Verify: `dotnet test tests/Navpaky.App.Tests --filter "FullyQualifiedName~PassOn"` passes.
- [x] 2.4 Test first: a per-user install records sign-in off in its install hook, after the first-start defaults, and when it's turned off in Navpaky. Cover on, off in Task Manager, off and then on again, an install outside the profile (which also records it), a portable copy and a development run. The all-users install behaves as before. Verify: `dotnet test tests/Navpaky.App.Tests --filter "FullyQualifiedName~InstallHook|FullyQualifiedName~SignInChoice"` passes.
- [x] 2.5 Test first: every row and state in D5, each with the flag set and not set, and with and without data. The mark is cleared only when both checks work and find nothing. If `PassOn` fails, sign-in isn't turned off, no question appears and the mark isn't cleared. The all-users hook behaves as before. Verify: `dotnet test tests/Navpaky.App.Tests --filter "FullyQualifiedName~Uninstaller|FullyQualifiedName~MachineHooks"` passes.

## 3. Saved Installed apps entry (design D9)

- [x] 3.1 Test first: `Register` writes the fixed `DisplayName`, `DisplayIcon` and `Publisher`. Cover a first install and an update with other HKLM details, each with no HKCU entry, a Velopack one and a per-user one. Compare the name, publisher, main program and package id with `release.yml`. Replace the tests that expect values from HKCU. The HKCU entry is still deleted before HKLM `InstallLocation` is written. Verify: `dotnet test tests/Navpaky.Win32.Tests --filter "FullyQualifiedName~MachineInstall"` passes.
- [x] 3.2 Test first: the saved copy is one value with every supported type. Cover the exact round trip, unexpanded and empty values, an unsupported type, an unchanged copy, and a missing, malformed or incomplete one. A failed write keeps the last complete copy, and overlapping saves leave one complete copy. Verify: `dotnet test tests/Navpaky.Win32.Tests --filter "FullyQualifiedName~SavedInstallEntry"` passes.
- [x] 3.3 Test first: saving and the entry form. Cover each start folder, an elevated run, D1's checks, an entry for another folder, each changed or missing command or icon, and entries that mix the per-user install with the all-users install or with another per-user install. Verify: `dotnet test tests/Navpaky.App.Tests --filter "FullyQualifiedName~InstallEntryKeeper"` passes.
- [x] 3.4 Test first: putting the entry back. Cover:
  - a missing or incomplete entry, one that names `MachineRoot` in each checked value, a newer one, and read errors;
  - an invalid copy, an elevated run, and each failed check of the saved install;
  - a change to the entry, the copy or the install before the write, a write that stops after each value (also for a mixed entry) and is tried again, and two put-backs at once;
  - an uninstall that finishes during the write, also with a newer entry, and a delete or check that fails;
  - no path from the copy being run.

  Verify: `dotnet test tests/Navpaky.App.Tests --filter "FullyQualifiedName~InstallEntryKeeper"` and `dotnet test tests/Navpaky.Win32.Tests --filter "FullyQualifiedName~SavedInstallEntry"` pass.
- [x] 3.5 Test first: the per-user uninstall hook deletes only a copy that names its own root, and only unelevated. An error doesn't stop the hook. Then cover a successful uninstall with the copy left, and a reinstall into the same folder and another one. Verify: `dotnet test tests/Navpaky.App.Tests --filter "FullyQualifiedName~Uninstaller|FullyQualifiedName~InstallEntryKeeper"` passes.
- [x] 3.6 Test first: at each start, put back, save and D1 run once and in this order. Cover both start folders, an elevated run, a development run, and errors. D6's check and D3 after a takeover wait for them. Connect this in `App`, with no work before the claim and no put-back during a removal. Verify: `dotnet test tests/Navpaky.App.Tests --filter "FullyQualifiedName~InstallEntryStartup"` passes.

## 4. Offer and texts (design D6, D7)

- [x] 4.1 Test first: the rules for the offer. Cover:
  - 30 seconds after a start;
  - the Welcome window due or open, also when it opens during the check;
  - an exit before, during and after the check, and an offer that is already open;
  - "Not now", closing the window, and just before and just after 7 days;
  - a failed removal and an offer still open when Navpaky exits, neither of which starts the 7 days.

  Verify: `dotnet test tests/Navpaky.App.Tests --filter "FullyQualifiedName~DuplicateOffer"` passes.
- [x] 4.2 Test first: add the D7 texts and a message for each result. Check the exact English and Ukrainian texts and that they have no placeholders. Check that an error whose text has a made-up profile path adds that path to no message or log. Verify: `dotnet test tests/Navpaky.App.Tests --filter "FullyQualifiedName~DuplicateTexts|FullyQualifiedName~Localization"` passes.
- [x] 4.3 Test first: the window doesn't activate, isn't topmost or modal, and has a taskbar button. Connect its timer and the answers to `App`. "Remove my copy" does nothing yet. Verify: `dotnet test tests/Navpaky.App.Tests --filter "FullyQualifiedName~DuplicateOffer"` passes. Task 6.4 checks focus in the VM.
- [x] 4.4 Test first: with WPF UI's styles loaded, a shown offer is not a tool window, so it gets a taskbar button without being activated. The VM showed no button for an offer that was never activated. The removal messages use the same window. Verify: `dotnet test tests/Navpaky.App.Tests --filter "FullyQualifiedName~DuplicateOfferWindow"` passes. Task 6.4 checks the button in the VM.

## 5. Takeover and removal (design D2, D3, D8)

- [x] 5.1 Test first: the takeover argument counts only from the all-users root and with exactly one positive process id. Cover a wait that runs out, and a claim that can't be taken, which shows `DuplicateNotSwitched` and not `AlreadyRunning`. Other second starts behave as before. Verify: `dotnet test tests/Navpaky.App.Tests --filter "FullyQualifiedName~Takeover|FullyQualifiedName~SecondLaunch"` passes.
- [x] 5.2 Test first: after the user agrees, the per-user Navpaky checks again, then starts only the fixed all-users app in its own folder. It shuts down only if that start succeeds. Cover changed installs, an elevated run and a failed start. Verify: `dotnet test tests/Navpaky.App.Tests --filter "FullyQualifiedName~Takeover"` passes.
- [x] 5.3 Test first: a public wait for Navpaky processes under a root, which never stops one. Cover a process created suspended, one outside the root, none and the time limit. Task 5.4 covers an error, because the list of real processes can't be made to fail safely. Correct the comment in `OtherSessions`. Verify: `dotnet test tests/Navpaky.Win32.Tests --filter "FullyQualifiedName~OtherSessions"` passes.
- [x] 5.4 Test first: `PersonalRemoval` before the uninstall. Cover each failed check, installs that change during the wait, a process that keeps running, an elevated run, and a failed `PassOn` with the per-user install still usable or not. None of these starts `Update.exe`. Verify: `dotnet test tests/Navpaky.App.Tests --filter "FullyQualifiedName~PersonalRemoval"` passes.
- [x] 5.5 Test first: `PersonalRemoval` starts exactly the command in D3 with its environment and working directory, unelevated. Cover every row of the result table, and:
  - `Update.exe` missing or blocked;
  - exit code 0 with files left, and only the entry gone;
  - only `Update.exe` and packages left;
  - 2 minutes passing without the updater being stopped, and an error while waiting or checking.

  Verify: `dotnet test tests/Navpaky.App.Tests --filter "FullyQualifiedName~PersonalRemoval"` passes.
- [x] 5.6 Test first: in both start orders, the removal starts only after a normal start of the all-users Navpaky, with its keyboard hooks installed. One result is shown, and none after exit. Connect "Remove my copy" to the takeover and the removal. Verify: `dotnet test tests/Navpaky.App.Tests --filter "FullyQualifiedName~Takeover|FullyQualifiedName~PersonalRemoval"` and a Release build pass.
- [x] 5.7 Test first: the all-users entry has its own key name (design D11). With test hives, `Register` writes the HKLM entry under `Navpaky`, not under the user entry's `navpaky-app`, and still deletes the user's `navpaky-app` entry. `IsRegistered`, `IsLeft` and `Unregister` use the new name. Setup reads the per-user entry from HKCU `navpaky-app` and the all-users one from HKLM `Navpaky`. Verify: `dotnet test tests/Navpaky.Win32.Tests --filter "FullyQualifiedName~MachineInstall"` and `dotnet test tests/Navpaky.Setup.Tests` pass.

## 6. Integration checks

Rules for the `NavpakyLab` checks:
- Use the existing accounts and checkpoints. Don't create or delete checkpoints.
- No step may need a typed password or weaker Windows security. If one does, stop and report it.
- Put no lab paths, accounts or passwords in tracked files. Use only invented words.
- Use builds that all include this change, with different versions where needed. Record the commit.

- [x] 6.1 Run the full checks. Verify: `dotnet format Navpaky.slnx --verify-no-changes`, `dotnet build Navpaky.slnx -c Release` and `dotnet test Navpaky.slnx -c Release --no-build` pass.
- [x] 6.2 All three ways to get two installs: (a) another account installs for all users, approved by an account other than this user's; (b) this user runs Velopack's own setup after an all-users install; (c) another account's all-users install is approved by an administrator who has a per-user install. Task 6.9 checks the details of (c). Verify: each way offers the removal when the versions allow it. In (c), the per-user copy has run unelevated with this build before the setup, and the offer is checked after an unelevated start that follows it. (b) is in `%LOCALAPPDATA%\navpaky-app`. When `%LOCALAPPDATA%
avpaky-app` holds only the all-users install's `Update.exe` and packages, nothing is offered.
  - Result: (a) and (b) passed in the VM, and an updater-only per-user folder offered nothing. (c) is recorded as by hand in `docs/manual-tests/deferred-by-hand.md`.
- [x] 6.3 When the offer appears: for each start order, start by hand and at a real sign-in. Cover a second start while one copy runs, the Welcome window, an older all-users install, "Not now" and closing the window. For the 7 days, change only the saved test date. Verify: the offer appears or stays away as in D6, and after "Not now" both installs are unchanged.
  - Result: Passed in the VM for every listed case in both start orders and at sign-in. The 7-day snooze is recorded in `docs/manual-tests/deferred-by-hand.md` as covered by unit tests only.
- [x] 6.4 Focus: type in another app while the offer and a failure message appear, and open Settings while the offer is open. Then select the offer from the taskbar, and use its buttons with the keyboard. Verify: focus doesn't move by itself, no Keystroke is lost, a Correction still happens, Settings works, and both buttons can be used with the keyboard. List a screen-reader check in `docs/manual-tests/deferred-by-hand.md`.
  - Result: Passed in the VM for typing, a Correction, Settings, the taskbar button and the keyboard. A failure message while typing (unit tests only) and the screen reader (by hand) are recorded in `docs/manual-tests/deferred-by-hand.md`.
- [x] 6.5 Agreeing: in both start orders, for (a), (b) and (c), with the same version and with a newer all-users one. Record all process starts with a method that also records short processes. Verify:
  - the all-users Navpaky is running before the expected `Update.exe` command starts, and there is no Velopack window, administrator prompt or elevated process;
  - success is shown only when the final state in D3 is true;
  - after the delayed deletion, the all-users Navpaky still runs, checks for updates and has its shared Start-menu shortcut.
  - Result: Passed in 6 VM runs: (a) and (b), same and newer version, both start orders. (c) is recorded as by hand in `docs/manual-tests/deferred-by-hand.md`.
- [x] 6.6 Sign-in: on, off in the wizard, off in Navpaky, off in Task Manager, and the unknown case in D4. For each, run the Active Setup stub before the removal, and in a separate run let a real sign-in follow the removal. Repeat with an uninstall from Installed apps. Verify:
  - the Run value, the `StartupApproved` bytes and the mark are as in D4's table, and the next real sign-in starts the all-users Navpaky only if it's on;
  - a desktop shortcut into the per-user install moves, one that starts something else stays, and none is created;
  - an uninstall with no all-users install left clears the mark, and a later all-users install then turns sign-in on;
  - with sign-in off in the per-user install, uninstall it while the all-users one is damaged but still registered, then in a separate run with only its Active Setup component registered. The data, missing sign-in entry and mark stay, and no question appears. After a real sign-in, and after another once it's repaired or reinstalled over, sign-in is still off;
  - repeat the damaged case with sign-in on and off in Task Manager. The entry names the all-users launcher and its `StartupApproved` state is unchanged. If it was on, it works after the repair;
  - with the all-users launcher missing, no desktop shortcut to it is created.
  - Result: Passed in the VM for all four sign-in states with a real sign-in, the stub, Installed apps and desktop shortcuts. The other cases are recorded in `docs/manual-tests/deferred-by-hand.md` as covered by unit tests only.
- [x] 6.6a Installed apps with both installs, after 5.7: install a new all-users build and a new per-user build in one standard account. Verify: Settings lists two Navpaky rows. The per-user row uninstalls in that account with no administrator prompt, and the all-users install stays registered and usable. Then repeat 6.6's Installed apps case this way.
- [x] 6.7 Failures:
  - the all-users install removed or replaced by an older version, before and after agreement, and removed after `Update.exe` starts;
  - the all-users app that can't start, or stops during startup;
  - a per-user process that keeps running, a missing `Update.exe`, a locked file, an updater that is stopped, and one that runs past 2 minutes;
  - Navpaky, and then the VM, stopped during the removal;
  - Navpaky stopped while it saves the entry and, in a separate run, while it puts it back, followed by another start. Use unit tests for a moment that can't be hit reliably.

  Verify: every message shown is true, no data question appears, and no data is lost. Unless the all-users install was removed or its Navpaky was stopped on purpose, the copy that D2 and D3 say should be running still runs. After a failed start, the per-user install can still be started. Record the cases that only unit tests cover.
  - Result: Passed in the VM for 6 failure cases. The power loss (by hand) and the cases covered by unit tests only are recorded in `docs/manual-tests/deferred-by-hand.md`.
- [x] 6.8 Data: after 6.5, 6.7 and an uninstall from Installed apps, compare the settings, word lists, statistics and logs with known test data. Allow for changes that a normal start or save makes. Give a second user an install, data and a sign-in entry. Then uninstall the per-user install with no all-users install left. Verify: the first user's test data is all there, and nothing of the second user's has changed. With no all-users install left, the data question appears as before.
- [x] 6.9 The approver's own install, (c) in 6.2, after its per-user copy has saved its entry: a first all-users install, an update through the wizard, a failed or interrupted setup, and a start during a setup. Start each copy first in separate runs. Record the approver's entry and saved copy (every value and its type), Run value, `StartupApproved` bytes, Active Setup mark, data and Start-menu shortcuts, and the HKLM entry, at each step. Verify:
  - after a setup, the next unelevated start of either copy that follows it puts the same entry back and can detect both installs. An entry put back during a setup may be lost again, but not the copy;
  - in every run that registers the install, the HKLM name, publisher and icon are the fixed values. Unit tests cover the exact moment of the race;
  - with no saved copy, an elevated start or an install outside the profile, nothing is put back;
  - after a D3 removal and an ordinary uninstall, the copy is gone. With the copy restored by hand as if its deletion failed, two later starts don't put the entry back. After a reinstall into the same folder and another one, the new entry wins and the copy is replaced;
  - with a second session of the same user, if the lab supports one, the saved copy is complete. Otherwise, unit tests cover this;
  - the Run value, `StartupApproved` and mark are as in D4 after each sign-in, only the marker in the data folders changes before Navpaky starts, and the shared shortcut works.
  - Result: Passed in the VM for the fixed HKLM values, the lost entry put back by either copy, and the copy gone after removal. The approver's own install (by hand) and the cases covered by unit tests only are recorded in `docs/manual-tests/deferred-by-hand.md`.
- [x] 6.10 Record the results of 6.2–6.9 and any check that needs a person in `docs/manual-tests/deferred-by-hand.md`. Add this change to `docs/roadmap.md` as I3, after I2 and before the first release. Verify: each check has a result or a reason why it wasn't run, and `openspec validate resolve-duplicate-install --strict` passes.

## 7. Review

- [x] 7.1 Run `/ponytail-review branch`. Fix each must-fix finding, or say in the PR why it stays. Repeat 6.1 and every VM check that a fix could affect, and update the results. Verify: the PR lists how each finding was handled.
- [x] 7.2 After the last code commit, run `security-audit` in guidance mode on the branch diff, including each security point in D8 and D9. If a fix changes code, repeat 6.1 and every VM check it could affect, then review again. Verify: the PR has the complete security review section for the last code commit, and its findings contain no typed text or profile paths.
- [x] 7.3 CodeRabbit's review of b6e9394, test first: an HKLM entry with no or an empty `InstallLocation` counts as left (D5); the wait for running copies lists them again until none is found or the time is up (D3); `PassTo` replaces only a string Run value (D4); the put-back interruption test counts its steps from its own starting state. Verify: the new tests fail before each fix and pass after it, 6.1 passes, and the PR's security review section names the new head.
  - Result: On edf106b CI's `dotnet test -c Release --no-build` ran 2,117 tests with 0 failed, after format and the Release build passed. Locally, 5 `KeycapTests` (tray icon pixel colours, a project edf106b doesn't touch) failed the same way on b6e9394, so the local failure comes from the host's rendering.
