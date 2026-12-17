# Design

## Context

All four items are follow-ups to `add-store-package`, `release-unsigned` and earlier changes. File I/O stays on the threads that already do it: the import runs on the App's UI thread (design D8 of `add-store-package`), and the elevated wizard step runs on its main thread before any WPF object exists. No new Win32 or UIA API is called.

## Decisions

### D1. Incident queue test: wait explicitly

Diagnosis: under a 2× CPU overload (40 busy loops on 20 logical CPUs, 16 test hosts at once) the old test failed in 9 of 16 runs. Each failing run lasted about 2.5 s and logged 90 of 100 Incidents. `Dispose` waits at most 2 seconds for the queue to drain, by design: shutdown must not hang. The test read the file as soon as `Dispose` returned, while the writer was still appending.

The code is right and the test was wrong. The test (renamed `IncidentsFromManyThreadsAreAllWrittenByStop`) calls `TryStop(1 minute)`, asserts that it returned `true`, then counts. With the same load it passed 16 of 16. `Dispose` and its 2-second bound are unchanged.

### D2. Sound stream test: count from the open

Diagnosis: the old test opened the device, waited a fixed 500 ms, then expected 20 to 40 buffers over the next 800 ms. Under load it failed with 15 or 16 buffers, and in 2 of 8 runs it skipped itself as "No audio output device" because the device took longer than 500 ms to open. The open time was taken out of the window being counted.

The test now polls until the device is open (up to 3 seconds, then skips as before), takes the buffer count at that point, plays for 1 second, and compares the buffers queued since then with the measured time: one per 40 ms. With the whole `Navpaky.Win32.Tests` project running six times at once under the same overload, the audio engine still fell to 0.44–0.5 of real time (for example 15 buffers where 30 were due). Raising the stream thread to `AboveNormal` priority didn't change that (16 of 34), so the lag is in the audio engine, not in Navpaky's thread, and the priority change was dropped. The lower bound is a third of real time: a stream that stopped gives 3 to 6. The upper bound allows the three buffers queued as the device opens. The project passed 6 of 6 under the same overload.

On build servers with no audio device the test now waits 3 seconds before it skips, not 500 ms.

### D3. Other load-only failures

The same overloaded runs once failed `AnalysisLogWriterTests.WorkAfterTryStopIsDroppedWithoutCreatingFiles`: an idle writer thread didn't end within the test's 10-second `TryStop`. That is a 2× overload starving a new thread, not a defect, and 10 seconds is already generous; it stays as is. No other `Navpaky.Win32.Tests` test failed in those runs.

### D4. Known limit: older GitHub builds

GitHub builds released before `add-store-package` can't detect the Store copy: they have no lookup. They were all pre-releases, and they update themselves to a release that has the lookup. The Store copy's own check finds them anyway. Nothing is changed in code.

### D5. Statistics in the import

The GitHub copy keeps `stats.json` in `%LOCALAPPDATA%\Navpaky` (design D7 of `rename-to-navpaky`). `StoreImport.Read` gets that folder beside the roaming one and reads the file with a new `StatsStore.Peek`. Like `SettingsStore.Peek` and `WordListsStore.Peek`, it parses without writing: `Load` would rename an unreadable file to `.bak`, which would change the GitHub copy's files. The result is the same `Imported`, `Missing` or `Invalid` code; logs carry only these codes.

The Store copy has counters of its own since its install, and the conflict window can come back, so the user may import more than once. Replacing the file would lose the Store copy's days; summing would count a day twice on a repeat import. So `StatsDocument.WithDaysFrom(other)` keeps every day of the Store copy's document and adds the days of `other` that it lacks, oldest first. A day both copies counted keeps the Store copy's counters: the GitHub copy's counts of that day are not brought over. Usually that is only the day the user installed the Store copy, but after "Not now" both copies stay installed, and every day the user ran both before importing is such a day. A repeat import adds nothing.

`StoreImport.WriteTo(settings, local)` loads the Store copy's own `stats.json`, merges, and saves it atomically, on its own like the other two files. `App` saves the statistics once more after the worker stops and before the merge, as it does for the word lists, so counts made after the pre-import save are kept; when that save fails it names `stats.json`, writes nothing and keeps the GitHub copy. A failure names `stats.json` in the existing message. Statistics count as imported only when the file was valid, and they count toward the restart, because the running worker holds the old counters and its next save would overwrite the merge.

With statistics turned off in the settings the Store copy starts with, its next start deletes the stored counters, imported ones included (spec `statistics-and-diagnostics`); the import doesn't check this itself. The counters hold no typed text.

### D6. Failed lookup code during an all-users update

The unelevated wizard looks for the current user's Store copy at start. For an all-users install the elevated step looks again for all users and logs its own failure. For an all-users update it doesn't look: an update keeps the install that is there. The unelevated wizard can't write the elevated step's log, which sits in an administrators-only folder (`AdminFolder`). So the code was lost.

`MachineSetup.UpdateArguments(attempt, storeLookupFailure)` appends the code as a fourth argument when there is one. `Parse` accepts it only for `update`, only as an integer in invariant culture, and rejects anything else as before. In the update path `RunAsync` takes that code as the lookup result (`StorePackageLookup.Failed(code)`), so the existing `finally` writes `Store copy lookup failed: <code>` into the attempt's `setup.log`. The elevated side still derives every path itself; the new argument reaches only that log line. `SetupRunner` gets the code from the wizard's start-up through an `init` property.

*Alternative:* let the elevated update run the all-users lookup itself. That was rejected because it would run `Get-AppxPackage -AllUsers`, which can take up to 60 seconds, during every update, only to log a code about a different check.

## Risks

- Every day both copies counted keeps only the Store copy's counts (D5): usually the install day, more when the user ran both copies after "Not now". Accepted: the alternative double-counts on a repeat import.
- The sound test's lower bound is loose (D2). It still catches a stream that stops or reopens, which is what fix 2.7 of `add-final-acceptance` needs.
