# Tasks

## 1. Data files (design D3)

- [x] 1.1 Failing tests first in `tests/Navpaky.DesktopChecks.Tests/AppDataBackupTests.cs`: a changed, a deleted and a new file come back as they were; a file not on the list is left alone; an unfinished copy does not count; a restore that failed can be repeated; access rights are kept. Then `AppDataBackup`. Verify: the tests pass
- [x] 1.2 Use it in the default set, `tray-and-settings` and `onboarding`, after the test app has exited; add `restore-data`; refuse to start the app while a copy waits. Verify: Debug and Release builds pass; the runs are the orchestrator's
- [x] 1.3 Save every file in the data folders instead of a list; say when a waiting copy was made and what it undoes; add `discard-data`. Verify: the tests for a file in a subfolder, a discarded copy and the time of the copy pass, and each fails when its code is broken

## 2. Honest lines (design D1, D2)

- [x] 2.1 Move the Undo last in `text-replacement` and `manual-correction`. Verify: no step that types the Word follows the Undo in any set
- [x] 2.2 Ask for the missing evidence in every line of the D2 table. Verify: each condition in the table is in the code; the runs are the orchestrator's

## 3. Keys not confirmed (design D4)

- [x] 3.1 Failing test first in `tests/Navpaky.DesktopChecks.Tests/KeyChecksTests.cs` for the line's text, then print it for each Word of 5.4 and use it in the typing-speed lines. Verify: the test passes; the expectation of 5.4 is unchanged
- [x] 3.2 Failing tests first in `AttemptTests.cs`: a dropped Word is typed again, bounded and with its cause printed; "no replacement" alone and a Word with a result are not; a fault before a dropped Word is not hidden. Then `Attempt`, used wherever a set types a Word and reads what it led to. Verify: the tests pass, and each fails when its rule is broken
- [x] 3.3 Failing tests first in `VsCodeWordsTests.cs` for the rule of 5.4, then use it. Verify: as in 3.2
- [x] 3.4 (design D5) Type one Word before 2.1 of `auto-correction`. Verify: its result is printed and not judged

## 4. Documents

- [x] 4.1 Correct the pages in `docs/manual-tests/` that say the files are not restored or describe the old order, and add `restore-data`. The recorded results stay. Verify: no page says that a set leaves these files changed, except the records of past runs
- [x] 4.2 Row N9 in `docs/roadmap.md`. Verify: it follows N8
- [x] 4.3 Record the runs at 499ee1d and the comparison with 1.0.0; add the proposal to warm up the engine to `docs/roadmap.md`. Verify: `auto-correction` reads as not passed

## 5. Verification

- [x] 5.1 Run `dotnet build Navpaky.slnx -c Release` and `dotnet test Navpaky.slnx -c Release --no-build`. Verify: both pass at the head commit
- [x] 5.2 The orchestrator runs the changed sets on the pinned head. Verify: the results are in `docs/manual-tests/` (all seven sets passed at cf5870b, 2027-01-01)
