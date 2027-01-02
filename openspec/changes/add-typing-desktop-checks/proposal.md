# Proposal

## Why

Three functions of 1.1.0 were never tried on a real desktop: "Fix the previous word" (N4), AltGr letters and dead keys (N6) and the 19 new typing Languages (N5, N7). All their checks in `docs/manual-tests/deferred-by-hand.md` are open. Most of them need a desktop but no person, and most of the Layouts they need are not on the development PC.

## What Changes

- `tools/Navpaky.DesktopChecks` gets three sets: `earlier-words`, `altgr-and-dead-keys` and `typing-languages`. Each says first how long it takes; none should take more than 5 minutes.
- The last two load the Layouts they need for the Windows session only. Nothing goes into the language list or the registry. A guard process unloads them when a run is killed, and `restore-layouts` does it by hand.
- The Words come from the shipped Language Profiles at run time: the tool asks the engine in its own process for a frequent Word it corrects for that pair of Layouts, then checks that the desktop does the same.
- `deferred-by-hand.md` says which items a set covers now and which stay by hand, and why.
- `add-auto-correction.md` says why the typing-speed numbers of the runs differ. `docs/roadmap.md` gets row N10.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

None. The change touches the checks only, so it declares `skip_specs`.

## Impact

- `tools/Navpaky.DesktopChecks`, its tests and documents. Nothing under `src/`.
- The seven existing sets run the same code as before. Shared files change in two places only: `Program.cs` learns the new commands, and `NativeMethods.txt` lists more functions.
- Tests that load Layouts run on CI only. A lock keeps the two test projects that load Layouts from doing so at the same time.
- No new dependency and no network call. The tool starts one more process, its own guard.
