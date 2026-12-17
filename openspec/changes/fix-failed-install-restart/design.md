# Design

## Context

See `proposal.md` (Why).

- "Just for me": `SetupRunner` runs Velopack 1.2.161's `Setup.exe --silent --installto <root>` unelevated. Before it changes files, the setup stops every `Navpaky.App.exe` it finds under the root. It then renames the root to keep a rollback copy and tries four times, one second apart. When all tries fail it logs that it could not remove the existing application directory and exits with an error; the root and its `current` folder stay as they were.
- "All users" and the all-users update: the elevated step (`MachineSetup`) closes every Navpaky of the all-users root in every session (`SessionCloser`) before the setup starts. Its log is in the elevated account's temp folder, which the unelevated wizard can't always read (over-the-shoulder approval by another account).
- `WizardViewModel.InstallAsync` runs the setup through `RunSetup` and settles the outcome in `Settle` (Start-fresh backup back, hand-off deleted). The failure page shows `FailureText`, the log path and Retry when `CanRetry`.
- The wizard can run elevated itself when the user starts `NavpakySetup.exe` with "Run as administrator". A process it starts then inherits its elevated token.

## Goals / Non-Goals

**Goals:** after a failed install or update, this user's Navpaky that the run stopped runs again; the failure page says what happened; Navpaky never starts elevated or as another user.

**Non-Goals:** starting other users' Navpaky after a failed all-users install (they start at their next sign-in, as after any all-users install); finding or waiting out the lock holder; changing Velopack's setup or its retries; an automatic retry of the setup (D3).

## Decisions

### D1. Know it was stopped from the state before the run

Right before `RunSetup`, the wizard asks `IRunningCopy.Runs(root)` whether a `Navpaky.App` process from that root runs in this session; after a failure it asks again. Navpaky is started again only when it ran before and runs no more.

The setup log's kill line would cover only "Just for me": the all-users stop is `SessionCloser`'s, and that log may not be readable. The state before the run covers every mode with one check, needs no Velopack log text, and never starts a Navpaky the user had not been running. A Navpaky the user quit during the run is started again; that is rare and harmless.

`RunningCopy.Runs` lists `Process.GetProcessesByName("Navpaky.App")` and keeps those in this process's session whose image path (`QueryFullProcessImageName` through the existing `ProcessFacts.ImagePath`, which also reads a process that has loaded nothing yet) lies under the root. It runs on the UI thread before and after the run, as the existing shortcut checks do; listing processes takes milliseconds. A process whose path can't be read doesn't count. The root is the install's folder in every mode (`Folder.Folder`): for the all-users update that is the all-users root, the one `SessionCloser` closed; the user's own copy is not touched by that run.

### D2. Start it unelevated as this user, or say why not

`RunningCopy.Start(root)` starts `<root>\current\Navpaky.App.exe` with `UseShellExecute = false` and no arguments, the same program the install's `Navpaky.exe` stub starts. It returns `false`, and starts nothing, when the wizard process is elevated (`Environment.IsPrivilegedProcess`), when the file doesn't exist, or when starting throws `Win32Exception`. An unelevated wizard runs as the user who signed in, so what it starts runs as that user, unelevated: in the all-users modes only the elevated step runs as an administrator, and it starts nothing.

When it ran before and runs no more, the page shows one more line below the failure text: `InstallRestarted` ("Navpaky was started again.") when `Start` returned `true`, else `InstallNotRestarted` ("Navpaky was closed for the install and could not be started again. Start it from the Start menu."). With no such line, the page is as today.

No start after `MayStillRun` (a setup that may still run would stop it again or find its files busy) or `DataNotRestored` (its text tells the user not to use Navpaky yet). `BackupLeft` starts no setup, so nothing was stopped. The start comes after `Settle`, so a Start-fresh backup is back in place before Navpaky reads its data. A Retry runs the same check again, so a Navpaky started after the first failure is noted as running before the second run.

### D3. No automatic retry of the setup

Evaluated: when the "Just for me" log shows the rollback rename failing with a sharing or access error, wait a few seconds and run the setup once more. Not done:

- The failure page already offers Retry for exactly this outcome, with the same effect, and now with Navpaky running in the meantime.
- In the field the lock outlasted Velopack's own four seconds of tries and cleared only after a restart; nothing shows that a fixed wait of a few more seconds would help.
- It would key behaviour on a Velopack log line and error text, run a second setup under the first's time budget, and mix two runs in one log, which the failure page names as the details.

If field logs later show locks that clear within seconds, a follow-up can add it in `SetupRunner`, before `Settle`, while the hand-off file is still in place.

## Risks / Trade-offs

- [The lock holder also blocks `current\Navpaky.App.exe` from starting] → `Start` reports `false` or the process exits at once; the page says to start it from the Start menu only in the first case. The next check of the running copy is the user's.
- [Another copy started between the run and the check] → It runs, so no second copy is started; the single-instance check in Navpaky would refuse it anyway.
- [Velopack stops Navpaky and then fails while it already replaced files] → `current\Navpaky.App.exe` is whatever the setup left; Velopack's rollback is what restores it, as before this change.
