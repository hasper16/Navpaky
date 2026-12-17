# Tasks

## 1. Flaky tests (design D1–D3)

- [x] 1.1 `QueuedIncidentLogTests`: rename to `IncidentsFromManyThreadsAreAllWrittenByStop`, wait with `TryStop(1 minute)` and assert it returned `true` before counting; verify the old test fails and the new one passes 16 of 16 under the overload of design D1 (40 busy loops, 16 concurrent `dotnet test --filter` runs), and `dotnet test tests/Navpaky.Core.Tests` passes
- [x] 1.2 `SoundOutputTests`: poll until the device opens (3 s, then skip), count buffers from that point against the measured time with the bounds of design D2; verify the old test fails and the whole `Navpaky.Win32.Tests` project passes 6 of 6 concurrent runs under the same overload
- [x] 1.3 Record the other load-only failure and the known limit of older GitHub builds in design D3 and D4; verify both sections name the test or builds and say why nothing changes in code

## 2. Statistics in the import (design D5)

- [x] 2.1 `StatsStore.Peek` returns the parsed counters or null, and leaves an unreadable file where it is; failing tests first in `tests/Navpaky.Core.Tests/Statistics/StatsStoreTests.cs`; verify `dotnet test tests/Navpaky.Core.Tests` passes
- [x] 2.2 `StatsDocument.WithDaysFrom` keeps every own day and adds the other document's missing days, oldest first; failing tests first (overlap day keeps own counters; repeat merge equals one merge); verify `dotnet test tests/Navpaky.Core.Tests` passes
- [x] 2.3 `StoreImport` reads `stats.json` from the GitHub copy's local folder and merges it into the Store copy's local folder on write, on its own like the other files; `StoreConflictTexts` names invalid statistics; App passes both folders and logs the result code; English and Ukrainian strings, check box text "Bring my settings, word lists and statistics"; failing tests first in `tests/Navpaky.App.Tests/Updates/StoreImportTests.cs` (merge, invalid file left unchanged, failed write named, missing file imports nothing) and the translation completeness tests; verify `dotnet test tests/Navpaky.App.Tests` passes
- [x] 2.4 Update the by-hand check 7.4 in `docs/manual-tests/deferred-by-hand.md` to include statistics and add the case under `## close-release-followups`; verify the checklist names the scenarios "Import succeeds" and "Days both copies counted" (by-hand run deferred to `deferred-by-hand.md`)

## 3. Lookup failure during an all-users update (design D6)

- [x] 3.1 `MachineSetup.UpdateArguments` takes the optional code and `Parse` accepts it only for `update` and only as an integer; failing tests first in `tests/Navpaky.Setup.Tests/MachineSetupTests.cs` (round trip, rejected non-numbers and codes with other modes); verify `dotnet test tests/Navpaky.Setup.Tests` passes
- [x] 3.2 The elevated update writes the passed code into the attempt's `setup.log`, `SetupRunner` passes the wizard's code, and `Program` and the wizard's start-up wire it; failing tests first in `MachineSetupTests` and `SetupRunnerTests`; verify `dotnet test tests/Navpaky.Setup.Tests` passes

## 4. Verification

- [ ] 4.1 Run `dotnet build Navpaky.slnx -c Release` and `dotnet test Navpaky.slnx -c Release --no-build` at the final head and record the SHA and results in the PR body
- [ ] 4.2 Run `/ponytail-review branch` and a `security-audit` guidance-mode review of `git diff origin/main...HEAD` (installer area: the elevated step's arguments); record the `## Security review` block in the PR body
