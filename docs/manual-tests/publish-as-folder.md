# VM checks: publish-as-folder

The orchestrator runs these in the Hyper-V lab VM used for the installer changes, not on the owner's desktop. No `tools/Navpaky.DesktopChecks` set changes. Each check names its evidence; record counts, versions and pass/fail, never paths inside a profile, words or window titles.

**Builds** (built on the host from this branch with `release.yml`'s commands, or taken from a `workflow_dispatch` dry run of `release.yml`):

- **Folder `0.3.0`:** the app packed from a folder publish; `NavpakySetup.exe` (one file) and `NavpakySetup.zip` (folder wizard) around it.
- **Folder `0.4.0`:** the same at `0.4.0`, for the update check.
- **Single-file `0.2.0`:** `main` before this change (any commit before `c4b4a52`), packed and wrapped as the release did then.

To check updates in the app, sign each package with the lab's test certificate and start Navpaky with `--update-feed <feed> --update-pin "<test subject>" <test CA thumbprint>` (Debug builds only; `docs/release.md`, Local test build). If the lab certificate has expired, skip checks 4a and 4c.

**Accounts:** `TU1` (administrator), `TU2` (standard user).

**Probes** (run as the account under test; elevated ones as the approver too):

- `t0`/`t1`: every `.exe` and `.dll` under `%TEMP%`, recursively, with its last-write time. `t1 − t0` lists what the step created.
  `Get-ChildItem $env:TEMP -Recurse -File -Include *.exe,*.dll -ErrorAction SilentlyContinue | Select FullName, LastWriteTime`
- `m(<process>)`: the folders the process loaded modules from, counted per root: the install folder, the unpacked wizard folder, `%WINDIR%`, `%TEMP%`, other.
  `(Get-Process <name>).Modules | Group { Split-Path $_.FileName } | Select Count, Name`
- `s`: the folders Velopack's setup loaded modules from, taken while it runs (start this before the install step; as the approver for an elevated step):
  `while (-not ($p = Get-Process Setup -ErrorAction SilentlyContinue)) { Start-Sleep -Milliseconds 50 }; $p.Modules | Group { Split-Path $_.FileName } | Select Count, Name`
- `x`: whether `%TEMP%\.net\Navpaky.App` or `%TEMP%\.net\NavpakySetup` exists.

**Undo:** restore the VM checkpoint taken before each check.

## 1. Per-user install from the zip (spec install-wizard: the folder wizard runs nothing from `%TEMP%`; app-lifecycle: runs from its install folder)

As TU2: download `NavpakySetup.zip` (0.3.0), "Extract all" to `Downloads\NavpakySetup`, take `t0`, run `NavpakySetup.exe` from the extracted folder, take `m(NavpakySetup)` on the Language page, install "Just for me" with defaults while `s` runs, finish with "Start Navpaky now", take `m(Navpaky.App)` after the splash, then `t1` and `x`.

**Pass:** the install succeeds; `t1 − t0` is empty; `x` is false for both; `m(NavpakySetup)` counts only the wizard folder and `%WINDIR%`; `s` counts only the wizard's `payload` folder and `%WINDIR%`; `m(Navpaky.App)` only `%LOCALAPPDATA%\Programs\Navpaky\current` and `%WINDIR%`. `payload\Setup.exe` is still in the extracted folder.

## 2. Per-user install from the one-file wizard

As TU2: take `t0`, run `NavpakySetup.exe` (0.3.0, one file), install "Just for me", start Navpaky, take `m(Navpaky.App)`, `t1`, `x`.

**Pass:** the install succeeds; `m(Navpaky.App)` counts only the install folder and `%WINDIR%`; `x` is true for `NavpakySetup` only (the one-file wizard still extracts itself, design D2) and false for `Navpaky.App`; `t1 − t0` holds only the wizard's own extraction under `%TEMP%\.net\NavpakySetup`; its `navpaky-setup-*` copy of the setup was deleted after the install.

## 3. The zip wizard refuses all-users installs (spec install-wizard: the folder wizard installs only for the current user; design D7)

**3a. Folder page.** As TU2: extract `NavpakySetup.zip` (0.3.0) to `Downloads\NavpakySetup`, run its `NavpakySetup.exe`, go to the Folder page, try to choose "For all users", then go back and cancel.

**Pass:** "For all users" can't be chosen; the page says that all-users installs use `NavpakySetup.exe`; no UAC prompt appeared.

**3b. All-users install already there.** As TU1, install `0.3.0` for all users with the one-file `NavpakySetup.exe`. As TU1 again, run the zip's `NavpakySetup.exe` and go to the Folder page.

**Pass:** the mode is locked to all users, Next is disabled, the page says to use `NavpakySetup.exe`, and no UAC prompt appeared.

**3c. Elevated step started directly.** On a fresh checkpoint, as TU1 in an elevated PowerShell, take `t0` and run the extracted wizard with the elevated argument:
`$p = Start-Process "$env:USERPROFILE\Downloads\NavpakySetup\NavpakySetup.exe" -ArgumentList '--all-users-setup', ([guid]::NewGuid().ToString('N')), 'on' -PassThru -Wait; $p.ExitCode`
Then check `Test-Path "$env:ProgramFiles\Navpaky"` and take `t1`.

**Pass:** the exit code is `1`; no `Setup` process started (run probe `s` beforehand: it keeps waiting and is stopped by hand); `%ProgramFiles%\Navpaky` doesn't exist; Installed apps lists no Navpaky; `t1 − t0` is empty apart from an empty `navpaky-setup-*` folder, if any.

## 4. Updates: single-file to folder, and folder to folder

**4a. In the app, single-file to folder (per-user): refused.** The update check in `0.2.0` predates the third-party list (design D4), so it must refuse a folder package. As TU2, install the single-file `0.2.0` with its one-file wizard, start `current\Navpaky.App.exe` with the test feed holding folder `0.3.0`, and choose "Check for updates".

**Pass:** the update is refused, an Incident records the signature failure, and `0.2.0` keeps running. No release carries a single-file build, so no user install takes this path; 4b covers the move through the wizard.

**4b. Through the wizard, single-file to folder (per-user).** Continue from 4a: quit Navpaky, run the `0.3.0` folder wizard from the zip, install "Just for me" (an update of the older install), start Navpaky, take `t0` before the install and `t1` and `m(Navpaky.App)` after it.

**Pass:** the version in About is `0.3.0`; `current\` holds the folder layout (`Navpaky.App.dll` next to `Navpaky.App.exe`); the Start-menu shortcut, the Run value, the Installed apps entry and the data hashes are unchanged; `m(Navpaky.App)` counts only the install folder and `%WINDIR%`; `t1 − t0` is empty. The old `%TEMP%\.net\Navpaky.App` folder is still there (design D6).

**4c. In the app, folder to folder (per-user).** Continue from 4b: start `current\Navpaky.App.exe` (`0.3.0`, a Debug build from this branch) with the test feed holding folder `0.4.0`. Choose "Check for updates", then "Restart to update". Take `m(Navpaky.App)` after the restart.

**Pass:** the update is applied (About shows `0.4.0`) with Microsoft-signed runtime files in the package (design D4); `m(Navpaky.App)` counts only the install folder and `%WINDIR%`.

**4d. Through the one-file wizard (all users).** As TU1, install single-file `0.2.0` for all users. Then as TU2, run the one-file `NavpakySetup.exe` of `0.4.0`, choose "For all users" (an update of an older install), approve as TU1, start Navpaky.

**Pass:** the all-users version is `0.4.0`, `current\` holds the folder layout, Installed apps lists it once, and `m(Navpaky.App)` counts only `%ProgramFiles%\Navpaky\current` and `%WINDIR%`.

## 5. Uninstall

After check 1, take `t0`, uninstall Navpaky from Installed apps (keep the data), take `t1`.

**Pass:** the install folder is gone; `t1 − t0` is empty; the data folders are kept.

## 6. Optional: with `%TEMP%` blocked

On a fresh checkpoint, as TU1, add a Software Restriction Policy path rule "Disallowed" for `%TEMP%` (Local Security Policy → Software Restriction Policies → Additional Rules), then sign out and in. As TU2, repeat check 1, then run the one-file `NavpakySetup.exe`.

**Pass:** check 1 passes as above; the one-file wizard is refused by the policy. This shows the folder wizard and the folder build work where `%TEMP%` is blocked, and the one-file wizard doesn't.

## Results

Not run yet: the orchestrator briefs the VM run separately.
