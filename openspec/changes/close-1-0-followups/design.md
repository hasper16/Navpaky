# Design

## Context

`DuplicateOffer` arms a one-shot timer for 30 seconds after the start. Its callback posts the check to the UI thread, where `MayOffer` returns false while the Welcome window is due or open. Nothing arms the timer again, so the offer is lost until the next start. The spec asked for exactly that ("it SHALL wait for a later start"), so this changes the requirement and then the code.

The Store import reports problems in three places: parts it couldn't read (`StoreConflictTexts.NotImported`), own data it couldn't save before stopping, and files it couldn't write. `App.xaml.cs` formats the last two itself.

All offer state stays on the app's UI (STA) thread, which `post` returns to through `Dispatcher.BeginInvoke`. The timer callback only posts. No Win32 or UIA call is added.

## Decisions

### D1. Wait for Welcome, in the same session

When Welcome is what stops the offer, `DuplicateOffer` arms the same timer for another 30 seconds (design decision: the existing delay) and checks again then. This applies both before and after the search for the two installs, because Welcome can open during the search. A stopped app or a 7-day wait ends it, as before. The next check searches again, so it never offers on old facts, and once a window was shown nothing arms the timer.

This keeps the aim of `fix-store-conflict-offer`, the offer in the same session, but not its order (the offer before Welcome):

- The Store offer comes first because its import would replace what the user has just chosen in Welcome. The two installs here share one settings folder and nothing is imported.
- The Store window may come to the front. This offer must not take focus (spec "Offer stays out of the way"), so a Welcome held back behind it could leave a new user with no window in front of them.

Rejected: a signal from the Welcome window's `Closed` event. It needs wiring in `App.xaml.cs` that unit tests don't reach, for an offer that is a few seconds more punctual.

`StoreConflict` keeps its accepted case: Welcome reopened from the tray at the 30-second mark leaves the Store offer to the next start (`fix-store-conflict-offer`, D1).

### D2. Import messages are chosen in `StoreConflictTexts`

`NotSaved(name)` and `NotWritten(unsaved, failed)` move there from `App.xaml.cs`, so tests can reach them. `NotWritten` is asked once the Store copy has stopped:

- `unsaved` holds the Store copy's own files that couldn't be saved. The import isn't written then, so the message is the "didn't move anything yet" one.
- `failed` holds the imported files that couldn't be written, and the message names them.
- With neither, there is no message.

The messages hold fixed text and the fixed names `settings.json`, `words.json` and `stats.json`, never a path, an exception message or file content.

### D3. What stays by hand

Tests check which text is chosen, its content in both UI languages, and that the message box shows it whole. That a box really appears during an import in the Store-signed package, in the right order, needs a person. `RemoveGitHubCopyAsync` runs against the real user profile and restarts the app, so it isn't unit tested.
