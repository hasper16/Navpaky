# Design

## Context

`StoreConflict` arms one timer when the Store copy starts unelevated. After 30 seconds it posts the offer to the UI thread, where `MayOffer` drops it while the Welcome window is due or open. Nothing re-arms it, so on the first start, where Welcome opens at once and usually stays open longer than 30 seconds, the offer never comes in that session. The window is a `QuietMessage`: `ShowActivated = false`, not topmost, with a taskbar button, as "Offer stays out of the way" in spec `auto-update` asks.

The import (`StoreImport.WriteTo`) replaces the Store copy's `settings.json` with the Installer Copy's whole file, `WelcomeCompleted` included, then restarts. `LaunchAtSignIn` is read from Windows at every start, so neither copy's saved value decides it.

Every call below runs on the app's UI (STA) thread: `StoreConflict` posts to it through `Dispatcher.BeginInvoke`, `Window.Activate` is WPF's (it calls `SetForegroundWindow`), and `FlashWindowEx` is called with the conflict window's own handle from its `ContentRendered` handler.

## Decisions

### D1. Before Welcome, not after

On a start where Welcome is due, the conflict window comes first and Welcome opens after the answer.

- After an import, the restarted copy runs with the Installer Copy's settings. Their `WelcomeCompleted` is usually true, so Welcome doesn't open and nothing the user picked in it is lost. Shown after Welcome, the same import would silently replace the language, Hotkey and other choices the user had just made there.
- Without an import ("Not now", closing the window, "Remove" with the box cleared, or an import that brought nothing over), Welcome opens as on any first start, and the user sets up the Store copy there.
- Data isn't imported twice: the import runs only from the user's answer, the restarted copy's Welcome isn't due, so it doesn't offer before Welcome again, and its next offer (if the user left the Installer Copy installed, spec "Removal not finished") repeats the import without adding statistics twice (spec "One-time settings import").
- It can't be missed: it's the first window of the first start, opened right after the user launched the app, so Windows lets it take the foreground.

Rejected: after Welcome. It needs the Welcome-closed signal and still overwrites Welcome's choices on import. Rejected: both at once, which puts two windows asking for attention side by side.

At starts where Welcome is not due, the 30-second delay stays. The rare case of Welcome reopened from the tray at that moment keeps today's behaviour: the offer waits for the next start.

### D2. `StoreConflict.Start(Action? openWelcome)`

`Start(openWelcome)` with a callback means Welcome is due: `StoreConflict` posts the check at once, asks when it finds a copy and no wait is set, and calls `openWelcome` when there is nothing to ask, when the offer fails, or after "Not now". "Remove" goes to the remove callback as before; App's remove flow opens Welcome when it returns without restarting and Welcome is still due. `Start()` without a callback arms the 30-second timer as before. App calls `OpenWelcome` itself only when it doesn't start `StoreConflict` this way (not the Store copy, or elevated). All of this is unit tested with `ManualClock`.

### D3. Coming to the front, with a flash as fallback

`StoreConflictWindow.AskAsync` keeps the quiet window (no topmost) and, once it has rendered, calls `Present(window.Activate, flash)`: `Activate` first; when it returns false, `TaskbarButton.Flash(handle)` in `Navpaky.Win32` calls `FlashWindowEx` with `FLASHW_ALL | FLASHW_TIMERNOFG`, which flashes the button until the window comes to the front. This is what the app does for Welcome and Settings (`BringToFront` → `Activate`), plus the fallback. Windows refuses the foreground while the user works in another app, so keystrokes typed there stay there; the flash is what they see.

WPF UI makes the primary button the default, which was harmless while the window never had focus. Now a stray Enter would choose "Remove the installer copy" and, with the box selected, start an import, so the window clears `IsDefault` on its buttons once loaded.

Only this window changes. `QuietMessage`, the duplicate-install offer and the result messages keep "Offer stays out of the way". The spec states the exception in store-package.

### D4. Timing

The 30 seconds are a delay before the window appears, not a time limit on it: no timer runs while it is open. The 7-day wait is set only from the answer given in the window ("Not now" or closing it). On the first start there is no delay: the window appears as the first window, so the time it is visible is the time the user has.
