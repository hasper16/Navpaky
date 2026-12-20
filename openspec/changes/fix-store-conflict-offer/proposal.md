# Proposal

## Why

The owner's lab run on the private Microsoft Store package 0.2.2.0 found that users moving from the Installer Copy to the Store copy easily miss the one-time conflict window, the offer to bring settings, word lists and statistics over and remove the Installer Copy:

- On the Store copy's first start its Welcome window opens, and the conflict window doesn't appear in that session at all. Its single 30-second timer finds Welcome open, gives up, and is never armed again; the window first appears at the next start.
- When it does appear, it opens behind the active window with only a taskbar button, because it follows "Offer stays out of the way" (spec `auto-update`) and takes no focus.

The owner chose to fix this before v1.0.0, while the Store listing is still private.

## What Changes

- On a start where the Welcome window is due, the Store copy checks for an Installer Copy first. When it finds one and no "Not now" wait is set, it shows the conflict window at once, before Welcome, and opens Welcome only after the user answers and the Store copy keeps running. An import that brings anything over restarts the Store copy, which then opens Welcome only if the imported settings never completed it. At other starts the window keeps its 30-second delay.
- The conflict window comes to the front and takes focus when it appears, through the same `Activate` the app uses for Welcome and Settings. When Windows refuses (its foreground rules keep focus with an app the user is working in), the window's taskbar button flashes until the user switches to it. This is an exception to "Offer stays out of the way" for this one window; the duplicate-install offer and the other quiet messages stay as they are.
- The 7-day "Not now" wait still starts only from the user's answer in a window that was shown.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `store-package`: "Store copy finds a GitHub install" orders the window before Welcome on the first start; "Conflict window in the Store copy" comes to the front, with the taskbar flash as fallback.

## Impact

- `src/Navpaky.App/Updates/StoreConflict.cs`, `src/Navpaky.App/Views/StoreConflictWindow.cs`, `src/Navpaky.App/App.xaml.cs` (start order and the remove flow's return to Welcome), a new taskbar-flash helper in `src/Navpaky.Win32` with `FlashWindowEx` in `NativeMethods.txt`, tests in `tests/Navpaky.App.Tests`, and `docs/manual-tests/deferred-by-hand.md`.
- No new dependencies. The change touches `src/Navpaky.Win32/**`, so it gets a security-audit review.
