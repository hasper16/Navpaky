# VM checks: add-portable-zip

The orchestrator runs these in the Hyper-V lab VM rather than on the owner's desktop; by-hand checks (read-only/USB media, look and feel, sign-out) live in `docs/manual-tests/deferred-by-hand.md` under `## add-portable-zip`. Record counts, versions, and pass/fail only—never profile paths, typed Words, or window titles.

**Builds** (from this branch with `release.yml` commands or a `workflow_dispatch` dry run, plus a Debug build signed with the lab test certificate for local-feed update check 3):

- **Portable `0.3.0`:** `Navpaky-Portable.zip` packed from the folder publish (`vpk pack`, renamed from `navpaky-app-win-Portable.zip`).
- **Feed `0.4.0`:** `navpaky-app-0.4.0-full.nupkg` and `releases.win.json` signed by the lab test certificate.

**Probes:**

- `t0`/`t1`: `.exe`/`.dll` under `%TEMP%` before and after start (`t1 - t0`).
- `m(Navpaky.App)`: `(Get-Process Navpaky.App).Modules | Group { Split-Path $_.FileName } | Select Count, Name`.
- `x`: whether `%TEMP%\.net\Navpaky.App` exists.

## 1. First start from a writable folder and remembered choice (spec app-lifecycle, onboarding)

1. Extract `Navpaky-Portable.zip` (`0.3.0`) to `C:\Users\TU2\Downloads\Navpaky-Portable`.
2. Take `t0`. Run `Navpaky.exe`. Close the data-location prompt with X without choosing.
   **Pass:** Navpaky exits; no `portable-data-location.txt`, `data\`, `%APPDATA%\Navpaky`, or `%LOCALAPPDATA%\Navpaky` exists.
3. Run `Navpaky.exe` again and choose **"Next to Navpaky"**, then close Welcome without changing anything. Take `m(Navpaky.App)`, `t1`, and `x`.
   **Pass:**
   - `t1 - t0` is empty; `x` is false; `m(Navpaky.App)` counts only `Downloads\Navpaky-Portable\current` and `%WINDIR%`.
   - No Installed apps entry (`HKCU\...\Uninstall\navpaky-app`) and no Run entry (`HKCU\...\Run\Navpaky`) exist.
   - No temporary-location warning appeared even though unpacked under `Downloads`.
   - `Downloads\Navpaky-Portable\portable-data-location.txt` contains `beside` and `Downloads\Navpaky-Portable\data\settings.json` exists.
4. Quit Navpaky and run `Navpaky.exe` again.
   **Pass:** no data-location prompt and no Welcome window appear.

## 2. Profile storage and "Remove data from this PC" (spec app-lifecycle, tray-and-settings)

1. On a clean checkpoint, extract `Navpaky-Portable.zip` (`0.3.0`) to `C:\Users\TU2\Tools\Navpaky-Portable`, run `Navpaky.exe`, and choose **"In my profile"**.
   **Pass:** `settings.json` is under `%APPDATA%\Navpaky`, `stats.json` / `incidents.jsonl` under `%LOCALAPPDATA%\Navpaky`, and `portable-data-location.txt` contains `profile`.
2. Turn on "Start Navpaky when I sign in to Windows" in Settings → General, verify `HKCU\...\Run\Navpaky` points to `C:\Users\TU2\Tools\Navpaky-Portable\Navpaky.exe`, then click **"Remove data from this PC"** and confirm.
   **Pass:** `%APPDATA%\Navpaky`, `%LOCALAPPDATA%\Navpaky`, and `HKCU\...\Run\Navpaky` are gone; `Tools\Navpaky-Portable` (including `Navpaky.exe`, `.portable`, `portable-data-location.txt`) stays intact; Navpaky exits and does not re-create either profile folder.

## 3. In-place portable update (spec auto-update)

1. Extract a Debug signed `0.3.0` portable build to `C:\Users\TU2\Tools\Navpaky-Portable`, run once and choose **"Next to Navpaky"**, change a setting (e.g. Sensitivity = Cautious), and quit.
2. Start `current\Navpaky.App.exe --update-feed <feed> --update-pin "<test subject>" <test CA thumbprint>` with `0.4.0` in `<feed>`, choose "Check for updates", then "Restart to update".
   **Pass:** About shows `0.4.0`; `.portable`, `portable-data-location.txt`, and `data\settings.json` (with Sensitivity = Cautious) are preserved; `m(Navpaky.App)` counts only `Tools\Navpaky-Portable\current` and `%WINDIR%`.

## 4. Coexistence with an installed Navpaky (spec app-lifecycle, tray-and-settings)

1. Install `0.3.0` per-user with autostart on, and keep it running. Launch `Tools\Navpaky-Portable\Navpaky.exe`.
   **Pass:** the portable process exits per the single-instance rule and one tray icon remains.
2. Quit the installed Navpaky, start `Tools\Navpaky-Portable\Navpaky.exe` with **"Next to Navpaky"**, open Settings → General, then run **"Remove data from this PC"**.
   **Pass:** portable Settings showed "Start Navpaky when I sign in to Windows" as off; after removal, `HKCU\...\Run\Navpaky` still points to the installed Navpaky and was not deleted.
