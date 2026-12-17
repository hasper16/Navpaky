# Proposal

## Why

Before the first stable GitHub release (v0.1.0), earlier changes left four small follow-ups:

- Two tests fail now and then on a busy PC: `QueuedIncidentLogTests.IncidentsFromManyThreadsAreAllWrittenByDispose` (Core; PR #87) and `SoundOutputTests.SoundPlaysInsideTheOneOpenStream` (Win32; the "one flaky failure in `Navpaky.Win32.Tests`" of PR #83). Both measure against a fixed time budget that a busy PC exceeds.
- The Store copy's one-time import brings the GitHub copy's settings and word lists but drops its statistics, so a user who moves to the Store copy starts with empty counters (task "Workflow follow-up" of `add-store-package`).
- When the wizard updates an older all-users install, a failed Store copy lookup leaves no code in any log. The elevated step doesn't look during an update, and the unelevated wizard can't write into the elevated step's log. A per-user install logs the code.

## What Changes

- Test-only: the incident-queue test waits for the background writer with an explicit long `TryStop`, so the 2-second drain of `Dispose` (unchanged) no longer decides the result. The sound test counts real time from when the device actually opened, and its lower bound allows the audio engine's lag on a busy PC.
- The import also brings the GitHub copy's `stats.json` (from `%LOCALAPPDATA%\Navpaky`). It adds only the days the Store copy has no counters for, so the Store copy's own counters are never overwritten and a repeat import changes nothing. An unreadable or invalid file keeps the Store copy's statistics and says this part wasn't brought over; a failed write names the file like the other parts. The check box reads "Bring my settings, word lists and statistics".
- For an all-users update, the wizard passes its failed lookup code to the elevated step as one more argument, a number only. The elevated step writes it into that attempt's `setup.log` with the line a per-user install writes.
- Known limit, no code: GitHub builds released before `add-store-package` can't detect the Store copy (design D4).

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `store-package`: "Conflict window in the Store copy", "Removing the GitHub copy from the Store copy" and "One-time settings import" include the statistics and the rule for days both copies counted.
- `install-wizard`: "Store copy check limits" covers the all-users update.

## Impact

- `src/Navpaky.Core/Statistics`: `StatsStore.Peek`, `StatsDocument.WithDaysFrom`.
- `src/Navpaky.App/Updates/StoreImport.cs`, `StoreConflictTexts.cs`, `App.xaml.cs` (import read/write call sites), `Strings.resx`, `Strings.uk.resx`.
- `src/Navpaky.Setup/Install/MachineSetup.cs`, `SetupRunner.cs`, `Program.cs`, `App.xaml.cs`: the update argument and its log line.
- Tests in `Navpaky.Core.Tests`, `Navpaky.App.Tests`, `Navpaky.Setup.Tests`, `Navpaky.Win32.Tests`.
- No new dependencies. The stored formats are unchanged.
