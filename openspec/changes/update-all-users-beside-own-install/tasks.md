# Tasks

## 1. Versions and lookup (design D1)

- [x] 1.1 Test first: a SemVer 2.0 precedence comparer in `Navpaky.Core` (core numbers, pre-release identifiers, build metadata ignored, malformed input doesn't parse). Add a test in `tests/Navpaky.App.Tests` that orders a fixed list the same way as Velopack's `SemanticVersion`. Also check that the Setup labels for "Start fresh" and "Use previous settings" match the names quoted in D9's texts. Verify: the new tests in `tests/Navpaky.Core.Tests` and `tests/Navpaky.App.Tests` pass.
- [x] 1.2 Test first: the wizard's own version (`SetupVersion.Own`) from `AssemblyInformationalVersion`; build metadata is ignored by the comparer (1.1). Verify: the new test in `tests/Navpaky.Setup.Tests` passes.
- [x] 1.3 Test first: `InstallLookup.CanUpdateAllUsers` is true only for the user's own install beside an all-users version that parses and is older than the wizard's; the wizard reads that version only from a usable all-users install and passes the result in `WizardFolders`. Without a per-user install, the result is as today. Verify: the new tests in `tests/Navpaky.Setup.Tests` pass and the existing lookup tests still pass.

## 2. Wizard flow (design D2, D3, D7)

- [x] 2.1 Test first: `WizardViewModel` in update mode: "Just for me" default, "For all users" enabled with `FolderModeBoth`; disabled with `FolderModeFresh` after Start fresh and enabled again after "Use previous settings"; same or newer all-users version keeps today's lock. Verify: the new tests in `tests/Navpaky.Setup.Tests` pass.
- [x] 2.2 Test first: in update mode with "For all users", `Pages` leaves out Options, Next on Folder starts the install with the fixed `MachineRoot` folder; with "Just for me" the pages are as today. Wire the Folder page texts in `WizardWindow`. Verify: the new tests pass and `dotnet build` passes.
- [x] 2.3 Test first: replace the wizard's `forAllUsers` flag with `InstallMode`; `SetupRunner` in `AllUsersUpdate` deletes `install-choices.json` instead of writing it, returns "failed" without starting a process when an existing file can't be deleted, passes `--all-users-setup <attempt> update`, and `Finish` doesn't run the hook again. Verify: the new tests in `tests/Navpaky.Setup.Tests` pass.
- [x] 2.4 Test first: Done page in update mode: `StartNow` off by default, `DoneAllUsersUpdated` (or `DoneShortcutNotBack` from 3.2), Finish starts `MachineRoot\Navpaky.exe` only when checked. Add the four Setup texts in English and Ukrainian (design D9). Verify: the new tests pass and both resx files hold the keys.

## 3. Elevated check and shortcut (design D4, D6)

- [x] 3.1 Test first: `MachineSetup` parses `update`; in that mode it refuses with exit code 6 when the install isn't registered, its version can't be read, or it isn't older, checked after closing and before `Setup.exe` starts; it sets up no sign-in; `on|off` behave as today. The wizard maps 6 to `InstallFailed` with Retry and Close. Verify: the new tests in `tests/Navpaky.Setup.Tests` pass.
- [x] 3.2 Test first: before the elevated step in update mode, the wizard records whether `Programs\Navpaky.lnk` targets `<per-user root>\Navpaky.exe`; afterwards, on success or failure, it recreates it when it was recorded and no longer targets it, and reports a failure as in D6. Verify: the new tests with a temp Programs folder pass.

## 4. The window in Navpaky (design D8)

- [x] 4.1 Test first: `DuplicateInstalls.Find` also returns a pair whose all-users version is older, with `InstallPair.MayTakeOver` false; nothing when a version can't be read; `InstallEntryStartup.FindAsync` (takeover and removal) still returns only a pair that may take over, `FindBothAsync` (offer) any. Verify: the new and existing tests in `tests/Navpaky.App.Tests` pass.
- [x] 4.2 Show the window for a pair that may not take over from the existing offer timing in `App` (`QuietMessage`, D8 buttons): "Get the new version" opens `InstallSource.ReleasesPage`, closes the window, sets no wait, and leaves it open if the page can't be opened; "Not now" and closing set `DuplicateOfferAfter`. Add the two App texts in English and Ukrainian. Test first for the button outcomes on the offer's decision logic. Verify: the new tests pass and `dotnet build` passes; that the window takes no focus is checked in 5.4.

## 5. Integration checks

- [x] 5.1 Run the full checks. Verify: `dotnet format Navpaky.slnx --verify-no-changes`, `dotnet build Navpaky.slnx -c Release` and `dotnet test Navpaky.slnx -c Release --no-build` pass.
- [x] 5.2 Write `docs/manual-tests/update-all-users-beside-own-install.md` with the VM checks 5.3–5.4 (build of two versions with matching wizard and package versions, steps, evidence as counts and hashes, undo). Verify: the file exists and names each check; the orchestrator runs them.
- [x] 5.3 (lab run 2026-12-09, unsigned builds; the self-approval part of 5.3 step 2 is deferred to `deferred-by-hand.md`) VM, wizard: a standard user with a per-user 0.3.0 beside an all-users 0.2.0 runs the 0.4.0 wizard, with another administrator approving; then an administrator with both installs approves themself. Also: Start fresh blocks the mode; a same-version all-users install keeps today's lock; declining UAC; the refusal when the all-users copy is updated to 0.4.0 between the Folder page and Install. Verify: the all-users copy is 0.4.0 and listed once; the user's data (hashes), Run value, `StartupApproved` and Active Setup mark are unchanged; no `install-choices.json` is left; the user's Start-menu shortcut starts the per-user copy; the Done page and "Start Navpaky now" behave as specified; the refusal installs nothing.
- [x] 5.4 (lab run 2026-12-09; the 8-day clock move is deferred to `deferred-by-hand.md`) VM, window to removal: with the per-user copy newer, start it and wait 30 s. Verify: the window appears without focus while typing in another app; "Get the new version" opens the releases page; "Not now" holds it for 7 days (clock moved); after the 5.3 update, the next start puts back the per-user entry (same approver) and shows the removal offer, and the removal succeeds as in I3.
- [x] 5.5 Record any check that needs a person in `docs/manual-tests/deferred-by-hand.md` under this change. Verify: the section exists or the PR says none was needed.

## 6. Review

- [x] 6.1 Run `/ponytail-review branch`. Fix each must-fix finding, or say in the PR why it stays. Repeat 5.1 and any VM check a fix could affect. Verify: the PR lists how each finding was handled.
- [x] 6.2 After the last code commit, run `security-audit` in guidance mode on the branch diff, covering D3's hand-off deletion, D4's elevated argument and check, D6's shortcut write and D8's URL start. Record it in the PR body as `docs/agents/orchestration.md` requires. Verify: the PR body has the four template lines.

## Workflow follow-up

- Archive on `chore/archive-update-all-users-beside-own-install` after merge.
