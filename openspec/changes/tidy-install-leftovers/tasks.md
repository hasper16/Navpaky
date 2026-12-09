# Tasks

## 1. Orphan per-user entry (design D1)

- [x] 1.1 Test first: a "gone" check for a per-user root (design D1 rules 1–3). With temp folders under a fake profile, cover: missing root; root with only `Update.exe` and `packages`; root with the launcher only; root with `current` only; a root outside the profile; `MachineRoot`; the profile itself; a junction on the path; an ancestor that can't be read. Verify: the new tests in `tests/Navpaky.App.Tests` pass, and only the first two count as gone.
- [x] 1.2 Test first: `InstallEntryKeeper.Tidy` with test hives. Removes an expected-form entry whose root is gone; leaves a working entry, a lost or mixed entry, an entry outside the profile, and one that changes between the check and the delete; deletes a saved copy whose root is gone and keeps one whose root is usable; does nothing elevated or outside the put-back gate. Verify: the new tests pass.
- [x] 1.3 Test first: `InstallEntryStartup` runs tidy, put back, save, in that order, and an error in tidy doesn't stop the others (type-only trace). Wire it in `ThisPc.InstallEntryStartup`. Verify: the new tests pass.

## 2. Updater-only folder in the wizard (design D2)

- [x] 2.1 Read Velopack 1.2.161's locator and logging source and record in design D2 the exact names it writes into the fallback folder: `Update.exe` and `packages` (its logs go to `%LOCALAPPDATA%\velopack`). Verify: D2 names them, with the source files.
- [x] 2.2 Test first: `InstallLookup.Existing` ignores the user's entry when its folder holds `Update.exe` but not `current\Navpaky.App.exe`, then falls through to the all-users entry and the remembered folder; the all-users rule is unchanged. Share the "holds Navpaky" check with `InstallTarget`. Verify: the new tests in `tests/Navpaky.Setup.Tests` pass.
- [x] 2.3 Test first: `InstallTarget.Check` accepts a folder that holds only the names from 2.1 (no extras listed, verdict as for an empty folder) and still refuses one with any other entry. Verify: the new tests pass.

## 3. All-users uninstall beside a per-user install (design D3)

- [x] 3.1 Test first: `AllUsersLeaving` for each row of D3's table: found from the entry, found from the saved copy only, none, and an error. With a found install it passes sign-in and the shortcut on and asks nothing; with none it cleans up and asks; on an error it does neither. Verify: the new tests in `tests/Navpaky.App.Tests` pass.
- [x] 3.3 Test first: `SignInLaunch.PassFrom(fromExe, toExe)` with test hives replaces a string value naming `fromExe` (quoted or not, any case) and leaves a missing value, another program's value, a non-string value and `StartupApproved` alone. Verify: the new tests in `tests/Navpaky.Win32.Tests` pass.
- [x] 3.4 Test first: the start-time sign-in repair (design D5) runs only from a usable per-user install, unelevated, and only when the all-users launcher is missing; it is its own step in `InstallEntryStartup` after save. Verify: the new tests in `tests/Navpaky.App.Tests` pass.
- [x] 3.5 Test first: the sign-in repair (design D5) also takes over an entry naming the all-users app (`MachineRoot\current\Navpaky.App.exe`, as Navpaky's settings switch writes it) when that file is missing, and leaves it while it exists. Verify: the new tests in `tests/Navpaky.App.Tests` pass and the VM check 5.4 step 5 passes.
- [x] 3.2 Wire it into `Program.Uninstall` for `machine: true`, after `MachineHooks.BeforeUninstall`, in place of `uninstaller.Run()`. Verify: `dotnet build` passes and the VM check 5.4 covers the wiring.

## 4. Manifest read errors (design D4)

- [x] 4.1 `PackageManifest.Read` writes a type-only trace line on each caught error and still returns `null`. Test first with a malformed manifest and a trace listener. Verify: the new test in `tests/Navpaky.Win32.Tests` passes and the line holds no path.

## 5. Integration checks

- [x] 5.1 Run the full checks. Verify: `dotnet format Navpaky.slnx --verify-no-changes`, `dotnet build Navpaky.slnx -c Release` and `dotnet test Navpaky.slnx -c Release --no-build` pass.
- [x] 5.2 Write `docs/manual-tests/tidy-install-leftovers.md` with the VM checks 5.3–5.5 (steps, evidence as counts and hashes, undo). Verify: the file exists and names each check; the orchestrator runs them.
- [x] 5.3 VM, orphan: power off the VM inside a D3 removal (as I3's 6.7), then start the all-users copy. Verify: the per-user row is gone from Installed apps, the saved copy is gone, the folder with only the updater stays; a working per-user install beside it keeps its entry across a start and an in-app update.
- [x] 5.4 VM, all-users uninstall: an administrator with a per-user install (sign-in on, off, off in Task Manager; desktop shortcut into `MachineRoot`) uninstalls the all-users install, also with their per-user entry lost after an all-users setup; then an administrator without one; then a standard user with a per-user install whose uninstall another administrator approves. Verify: D3's table, no data question in the first case, the data unchanged (hashes), the per-user copy starts at the next sign-in when it was on; for the standard user, after one start by hand of the per-user copy (D5), its Run value names the per-user launcher and the next sign-in starts it. Steps 1–3 (an administrator with a per-user install) can't run in the lab; they are deferred to `docs/manual-tests/deferred-by-hand.md` and covered by unit tests.
- [x] 5.5 VM, wizard: with a stale entry and the updater-only fallback folder, run the wizard. Verify: the mode isn't locked, the install into that folder succeeds and the app starts; a folder with an extra file is refused.
- [x] 5.6 Record any check that needs a person in `docs/manual-tests/deferred-by-hand.md` under this change. Verify: the section exists or the PR says none was needed. Added: 5.4 steps 1–3, which the lab can't run.

## 6. Review

- [x] 6.1 Run `/ponytail-review branch`. Fix each must-fix finding, or say in the PR why it stays. Repeat 5.1 and any VM check a fix could affect. Verify: the PR lists how each finding was handled.
- [x] 6.2 After the last code commit, run `security-audit` in guidance mode on the branch diff, covering D1's delete conditions and D3's elevated reads and Run-value write. Record it in the PR body as `docs/agents/orchestration.md` requires. Verify: the PR body has the four template lines.
