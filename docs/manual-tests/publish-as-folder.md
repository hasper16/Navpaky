# VM checks: publish-as-folder

The orchestrator runs these in the Hyper-V lab VM used for the installer changes, not on the owner's desktop. No `tools/Navpaky.DesktopChecks` set changes. Each check names its evidence; record counts, versions and pass/fail, never paths inside a profile, words or window titles.

**Builds** (built on the host from this branch with `release.yml`'s commands, or taken from a `workflow_dispatch` dry run of `release.yml`):

- **Folder `0.3.0`:** the app packed from a folder publish; `NavpakySetup.exe` (one file) and `NavpakySetup.zip` (folder wizard) around it.
- **Folder `0.4.0`:** the same at `0.4.0`, for the update check.
- **Single-file `0.2.0`:** `main` before this change (any commit before `c4b4a52`), packed and wrapped as the release did then.

To check updates in the app, sign each package with the lab's test certificate and start Navpaky with `--update-feed <feed> --update-pin "<test subject>" <test CA thumbprint>` (Debug builds only; `docs/release.md`, Local test build). If the lab certificate has expired, skip check 4a and run 4b.

**Accounts:** `TU1` (administrator), `TU2` (standard user).

**Probes** (run as the account under test; elevated ones as the approver too):

- `t0`/`t1`: every `.exe` and `.dll` under `%TEMP%`, recursively, with its last-write time. `t1 − t0` lists what the step created.
  `Get-ChildItem $env:TEMP -Recurse -File -Include *.exe,*.dll -ErrorAction SilentlyContinue | Select FullName, LastWriteTime`
- `m(<process>)`: the folders the process loaded modules from, counted per root: the install folder, the unpacked wizard folder, `%WINDIR%`, `%TEMP%`, other.
  `(Get-Process <name>).Modules | Group { Split-Path $_.FileName } | Select Count, Name`
- `x`: whether `%TEMP%\.net\Navpaky.App` or `%TEMP%\.net\NavpakySetup` exists.

**Undo:** restore the VM checkpoint taken before each check.

## 1. Per-user install from the zip (spec install-wizard: the folder wizard runs nothing from `%TEMP%`; app-lifecycle: runs from its install folder)

As TU2: download `NavpakySetup.zip` (0.3.0), "Extract all" to `Downloads\NavpakySetup`, take `t0`, run `NavpakySetup.exe` from the extracted folder, take `m(NavpakySetup)` on the Language page, install "Just for me" with defaults, finish with "Start Navpaky now", take `m(Navpaky.App)` after the splash, then `t1` and `x`.

**Pass:** the install succeeds; `t1 − t0` is empty; `x` is false for both; `m(NavpakySetup)` counts only the wizard folder and `%WINDIR%`; `m(Navpaky.App)` only `%LOCALAPPDATA%\Programs\Navpaky\current` and `%WINDIR%`. `payload\Setup.exe` is still in the extracted folder.

## 2. Per-user install from the one-file wizard

As TU2: take `t0`, run `NavpakySetup.exe` (0.3.0, one file), install "Just for me", start Navpaky, take `m(Navpaky.App)`, `t1`, `x`.

**Pass:** the install succeeds; `m(Navpaky.App)` counts only the install folder and `%WINDIR%`; `x` is true for `NavpakySetup` only (the one-file wizard still extracts itself, design D2) and false for `Navpaky.App`; `t1 − t0` holds only the wizard's own extraction under `%TEMP%\.net\NavpakySetup`; its `navpaky-setup-*` copy of the setup was deleted after the install.

## 3. All-users install from the zip

As TU2: extract `NavpakySetup.zip` (0.3.0), take `t0` for TU2 and TU1, run the wizard, choose "For all users", approve as TU1. During the elevated step take `m(NavpakySetup)` of the elevated process (as TU1). After Done, start Navpaky as TU2 and take `m(Navpaky.App)`, then `t1` for both accounts and `x`.

**Pass:** the install succeeds; `t1 − t0` is empty for both accounts; the elevated wizard counts only the extracted folder and `%WINDIR%`; `m(Navpaky.App)` counts only `%ProgramFiles%\Navpaky\current` and `%WINDIR%`; `x` is false.

## 4. Update from a single-file build to a folder build

**4a. In the app (per-user).** As TU2, install the single-file `0.2.0` with its one-file wizard, start it once (it extracts to `%TEMP%\.net\Navpaky.App`), quit, then start `current\Navpaky.App.exe` with the test feed holding folder `0.3.0`. Choose "Check for updates", then "Restart to update". Take `t0` before the restart and `t1` and `m(Navpaky.App)` after it.

**Pass:** the update is applied (the version in About is `0.3.0`); `current\` holds the folder layout (`Navpaky.App.dll` next to `Navpaky.App.exe`); the Start-menu shortcut, the Run value, the Installed apps entry and the data hashes are unchanged; `m(Navpaky.App)` counts only the install folder and `%WINDIR%`; `t1 − t0` is empty. The update was accepted with Microsoft-signed runtime files in the package (design D4). The old `%TEMP%\.net\Navpaky.App` folder is still there (design D6).

**4b. Through the wizard (all users).** As TU1, install single-file `0.2.0` for all users. Then as TU2, run the `0.4.0` folder wizard from the zip, choose "For all users" (an update of an older install), approve as TU1, start Navpaky.

**Pass:** the all-users version is `0.4.0`, `current\` holds the folder layout, Installed apps lists it once, and `m(Navpaky.App)` counts only `%ProgramFiles%\Navpaky\current` and `%WINDIR%`.

## 5. Uninstall

After check 1, take `t0`, uninstall Navpaky from Installed apps (keep the data), take `t1`.

**Pass:** the install folder is gone; `t1 − t0` is empty; the data folders are kept.

## 6. Optional: with `%TEMP%` blocked

On a fresh checkpoint, as TU1, add a Software Restriction Policy path rule "Disallowed" for `%TEMP%` (Local Security Policy → Software Restriction Policies → Additional Rules), then sign out and in. As TU2, repeat check 1, then run the one-file `NavpakySetup.exe`.

**Pass:** check 1 passes as above; the one-file wizard is refused by the policy. This shows the folder wizard and the folder build work where `%TEMP%` is blocked, and the one-file wizard doesn't.

## Results

Not run yet: the orchestrator briefs the VM run separately.
