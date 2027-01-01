# Design

## Context

The engine library (`add-engine-library`) takes events as JSON and answers with actions. This change builds the smallest host on macOS that carries them out. The Windows adapters in `Navpaky.Win32` are the model for the behaviour, not for the code.

Apple's pages were read on 2027-01-01. Text Input Sources and secure event input have no page on Apple's site any more, so the headers of the SDK (Xcode on GitHub's macOS 26.7 runner) are the source for them.

## Goals / Non-Goals

**Goals:** a Correction from key to Layout Switch; each permission shown and named; figures for delay and memory; a clear list of what still needs a real Mac.

**Non-Goals:** an app, settings, Hotkey, Undo by key, Excluded Apps, word lists on disk, signing, notarization, the Mac App Store, updates.

## Decisions

### D1. Swift package with three parts
`macos/Package.swift` with `EngineLibrary` (the C header as a module, and `Codable` types for its messages), `Typing` (the steps below) and the program `navpaky-typing`. Tests use Swift Testing. `swift build` needs the library at a given path; CI publishes it in the same job. Swift 6 language mode, so that the compiler checks data shared between threads.

### D2. Permissions
| Step | API | Permission | In System Settings |
|---|---|---|---|
| Only watch keys | `CGEvent.tapCreate` with `.listenOnly` | listening: `CGPreflightListenEventAccess`, `CGRequestListenEventAccess` | Input Monitoring |
| Hold or drop keys | `CGEvent.tapCreate` with `.defaultTap` | Accessibility: `AXIsProcessTrustedWithOptions` | Accessibility |
| Retype | `CGEvent.post` | posting: `CGPreflightPostEventAccess`, `CGRequestPostEventAccess` | Accessibility |
| Focused control, Password Field, text before the caret | `AXUIElement` | Accessibility | Accessibility |
| List and switch Layouts | `TISCreateInputSourceList`, `TISSelectInputSource` | none | — |

Apple documents the [tap options](https://developer.apple.com/documentation/coregraphics/cgeventtapoptions) and [trust for Accessibility](https://developer.apple.com/documentation/applicationservices/1459186-axisprocesstrustedwithoptions). Which permission belongs to which tap is stated only in Apple's developer forums ([tap options](https://developer.apple.com/forums/thread/707680), [posting](https://developer.apple.com/forums/thread/744440); read as search excerpts, not in full), so the prototype tests it on a real Mac. The Space must be held until the Word is replaced, so the program uses `.defaultTap`, and Accessibility should be the one permission users have to grant. If that holds, Input Monitoring is never asked for.

A [forum thread](https://developer.apple.com/forums/thread/857997), also read as an excerpt, reports that macOS 27.3 beta 2 has a fault in the posting permission and that `.defaultTap` fails for one developer. The report names the macOS versions it was tested on.

### D3. Threads
- The **tap thread** runs a run loop with the event tap. Its callback copies the event into a queue and returns; it holds a Trigger Key when the last answer of the engine says so. While a key is held, later keys are held too.
- The **worker thread** owns the engine, as on Windows, and posts events.
- The **main thread** makes every call to Text Input Sources and `IsSecureEventInputEnabled`. The headers say that these are not thread safe and that an app with an interface must use the main thread.
- macOS disables a tap whose callback is slow and reports `tapDisabledByTimeout`. The callback enables it again and sends `inputLost`.

### D4. Keys and Key Maps
`kTISPropertyUnicodeKeyLayoutData` and `UCKeyTranslate` tell what each key types without and with Shift, Option and Caps Lock, and what a dead key gives with the next character. Option goes to the engine as `altGr`. Numbers come from the table in `docs/engine-library.md`; on an ISO keyboard (`KBGetLayoutType`) the two keys macOS swaps are swapped back. An input source without layout data is an input method and is installed without keys.

The input source's identifier, such as `com.apple.keylayout.Russian`, is the Layout's name. Its Language is the first entry of `kTISPropertyInputSourceLanguages` that the engine knows. Only enabled sources are listed: the header warns that listing all installed ones costs memory.

### D5. Replacing
Backspace is posted as many times as `erase` says, then the text with `keyboardSetUnicodeString`. Apple notes that an application may ignore that string and translate the key itself, so the report lists applications where this happens. The alternative for them is to switch the Layout first and post the keys of the new Layout. The pasteboard is not used.

Posted events carry a mark in `eventSourceUserData`; the tap passes them on and does not queue them. Held keys are posted again after the replacement, in order.

Where Accessibility gives the text before the caret, it is compared with `expected` first.

### D6. Focus and passwords
`NSWorkspace` reports the active application, and an `AXObserver` the focused control. The bundle identifier is the application's name. A control with the subrole `kAXSecureTextFieldSubrole` is a Password Field. `IsSecureEventInputEnabled` is true when any process turned protection on, and then the tap gets no keys; the host sends `focusLost`, so the Word is dropped.

### D7. Checks
- Unit tests for the key table, Key Maps, the queue of held keys and the messages.
- One end-to-end test on the runner: a window with a text field and a secure field, keys posted from a second process without the mark, and the field's text and the active Layout read afterwards.
- Before the test the workflow records the enabled Layouts, and afterwards puts them back.
- A list for a person with a Mac, in `docs/manual-tests/`.

## Risks / Trade-offs

- [The permissions of CI differ from a user's Mac] → nothing about prompts is called proven by CI.
- [A command-line program gets the permissions of its terminal] → enough to learn the steps; the app's own identity, and permissions that survive an update, need signing and belong to the release change.
- [The Mac App Store requires the sandbox, and it is not confirmed that a sandboxed app can hold keys or read other apps through Accessibility] → the prototype runs without a sandbox; the report answers this before the owner decides on distribution.
- [No page on Apple's site for Text Input Sources] → the functions are not marked deprecated in the SDK of macOS 26; the report repeats the check with the SDK of macOS 27.
- [A fault holds the keyboard] → the program ends itself when a key was held longer than one second, and macOS then drops the tap.

## Open Questions

- Does the owner have a Mac, and which version of macOS does it run?
- Is the prototype worth finishing when only the CI part can be tested?
