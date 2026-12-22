# Proposal

## Why

Version 1.0.0 shipped with two loose ends, and its roadmap ends there:

- With both a per-user and an all-users install on the PC, the offer to remove the per-user one checks once, 30 seconds after the start. If the Welcome window is due or open at that moment, the offer is dropped for the whole session. Someone who sees Welcome on their first start, or reopens it from the tray, therefore doesn't hear about the second install until Navpaky starts again. The change `fix-store-conflict-offer` removed the same loss from the Store copy's offer.
- The messages about a partly failed import into the Store copy were never seen in the lab, because every import there succeeded (check 3.1 of `fix-store-ui-texts`). Two of them are put together inside `App.xaml.cs`, where no test reaches them.

## What Changes

- While Welcome is due or open, the duplicate-install offer (and the window for an older all-users install, which shares its timing) waits and checks again every 30 seconds. It appears in the same session, within 30 seconds after Welcome closes. It still takes no focus, still appears at most once per start, and still respects the 7-day wait.
- Every kind of partly failed import has an automated test for its message, and for the message and the log line holding nothing from the files.
- When the Store copy can't save its own data after it has stopped for the import, the message says that nothing was moved. Until now it blamed a file "from the installer copy", although the import had not started.
- `docs/manual-tests/deferred-by-hand.md` records what tests now cover for check 3.1 and how a person can provoke the messages.
- `docs/roadmap.md` gets a 1.1.0 section.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `auto-update`: "When the offer appears" waits for Welcome to close instead of for a later start.
- `store-package`: "One-time settings import" says what its messages may hold, and what the user is told when the Store copy's own data can't be saved after it stopped.

## Impact

- `src/Navpaky.App/Updates/DuplicateOffer.cs`, `src/Navpaky.App/Updates/StoreConflictTexts.cs`, `src/Navpaky.App/App.xaml.cs`, tests in `tests/Navpaky.App.Tests`, and two documents.
- No new strings, dependencies, network or process calls. `src/Navpaky.App/Updates/**` is a sensitive path, so the change gets a security-audit review.
