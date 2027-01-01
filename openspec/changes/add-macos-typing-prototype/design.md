# Design

## Context

The engine library (`add-engine-library`) takes events as JSON and answers with actions. This change builds the smallest host on macOS that carries them out. The Windows adapters in `Navpaky.Win32` are the model for the behaviour, not for the code.

Apple's pages and its published [device management schema](https://github.com/apple/device-management) were read on 2027-01-01. Text Input Sources and secure event input have no page on Apple's site any more, so the headers of the SDK (Xcode on GitHub's macOS 26.7 runner) are the source for them.

## Goals / Non-Goals

**Goals:** a Correction from key to Layout Switch; each permission shown and named; figures for delay and memory; an app the owner can check alone, without administrator rights; a clear list of what stays unproven.

**Non-Goals:** the macOS app of the roadmap, settings, Hotkey, Undo by key, Excluded Apps, word lists on disk, signing with a developer identity, notarization, the Mac App Store, updates.

## Decisions

### D1. Swift package with three parts
`macos/Package.swift` with `EngineLibrary` (the C header as a module, and `Codable` types for its messages), `Typing` (the steps below) and the app. Tests use Swift Testing. `swift build` needs the library at a given path; CI publishes it in the same job. Swift 6 language mode, so that the compiler checks data shared between threads.

### D2. Permissions
| Step | API | Checked and requested with | Listed in System Settings |
|---|---|---|---|
| Hold or drop keys | `CGEvent.tapCreate` with `.defaultTap` | `CGPreflightPostEventAccess`, `CGRequestPostEventAccess` | see below |
| Retype | `CGEvent.post` | the same | see below |
| Focused control, Password Field, text before the caret | `AXUIElement` | `AXIsProcessTrustedWithOptions` | see below |
| Only watch keys (not used) | `CGEvent.tapCreate` with `.listenOnly` | `CGPreflightListenEventAccess`, `CGRequestListenEventAccess` | Input Monitoring |
| List and switch Layouts | `TISCreateInputSourceList`, `TISSelectInputSource` | none | — |

Up to macOS 27.2 the first three are under one switch: Accessibility, or Device Control and Data Access in 27.0 to 27.2. **macOS 27.3 splits it** ([release notes](https://developer.apple.com/documentation/macos-release-notes/macos-27_3-release-notes), [notes for administrators](https://support.apple.com/en-us/148830)): "Accessibility" is now for assistive technology with an entitlement from Apple, and every other app is listed under **System & App Protection Override**. The user sees stronger warnings, and an indicator stays visible while such an app is at work. Navpaky is not assistive technology, so this is what its users would see. An engineer of Apple confirms in the [forums](https://developer.apple.com/forums/thread/857997) that a tap that changes events is gated as posting and not as Input Monitoring.

So the Space cannot be held without that permission, and no choice of tap avoids it. The alternative without it is an input method (InputMethodKit) that the user selects in place of their Layouts: it would have to copy every Layout and take over the system's own switching. It is not chosen; it is the way back if Apple closes the other one.

The app keeps the names of both generations and shows the one of the running version.

### D2a. Starting the app, and a managed Mac
The app is signed ad hoc, because Apple silicon runs no unsigned code and there is no Apple Developer account. It is not notarized. CI makes one archive per processor as a workflow artifact.

What Apple states:
- A downloaded app that is not notarized is blocked at first. The user may allow it with [Open Anyway](https://support.apple.com/guide/mac-help/mh40616/mac) and their login password, for about an hour after the first try.
- On a managed Mac this choice [may be missing](https://support.apple.com/en-us/102445).
- Input Monitoring needs an administrator; a profile can let a standard user decide, but cannot grant it (schema, `ListenEvent`, `AllowStandardUserToSetSystemService`). That option does not exist for Accessibility or posting, which a profile can grant or refuse.
- When a profile grants Accessibility, the switch is locked in macOS 27.3.

What Apple does not state on the pages found: whether a standard user may grant Accessibility, or the new override, on a Mac without profiles. Administrators [report](https://community.jamf.com/general-discussions-2/enabling-privacy-accessibility-for-non-admins-25272) that macOS asks for an administrator's password. The plan therefore expects no permission on the company Mac.

macOS recognises an ad hoc app by its exact build, so a new build loses what was granted to the last one. The by-hand checks name one build.

Company policy is never worked around: no removing of the quarantine mark, no other way of starting, no request to the user to change a managed setting. An app that reads keys can also alarm the company's security software, so the owner asks the administrator before the first start there. A blocked step is written down as not done.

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
- By-hand checks in two parts, each short enough for the owner alone and with invented words only. Part A needs no permission: open the app, read the permission states, list and switch the Layouts, and type in another app to see that nothing changes. Part B needs the permission and covers the last column of the proposal's table.

### D8. Rules for Swift, and for Rust
The C# rules stay as they are. Each language gets the same strictness, in `AGENTS.md`:

| | Swift (`macos/`) | Rust (`linux/`) |
|---|---|---|
| Style guide | [Google Swift Style Guide](https://google.github.io/swift/), as for C#; it builds on Apple's API Design Guidelines | from the Linux session |
| Format and lint | `swift format lint --strict`, part of the Swift toolchain | from the Linux session |
| Warnings as errors | `-warnings-as-errors`; Swift 6 language mode | from the Linux session |
| Static analysis | CodeQL for Swift, on a macOS runner | from the Linux session |
| Tests | `swift test` (Swift Testing) | from the Linux session |
| Public interface | documentation comments; the lint rule for them is on | from the Linux session |
| Exceptions | `// swift-format-ignore: <rule>` with the reason beside it | from the Linux session |
| Commit scope | `macos` | `linux` |

SwiftLint is left out: it is a third-party tool, and the other three cover the rules we have for C#. The security table gains `macos/**` under keyboard capture, and `macos/Package.swift` under dependencies.

## Risks / Trade-offs

- [The permissions of CI differ from a user's Mac] → nothing about prompts is called proven by CI.
- [Users refuse the warnings of macOS 27.3] → the prototype records exactly what they see; the owner decides with it whether the macOS app goes on.
- [Apple restricts the override further] → the input method of D2 is the way back.
- [Withdrawing the permission while the tap runs could block the keyboard; developers report it] → the app watches the permission, removes its tap at once when it is gone, and this is checked first on a Mac with a mouse at hand.
- [The Mac App Store requires the sandbox] → the prototype runs without one; the report answers whether the same steps work inside it.
- [No page on Apple's site for Text Input Sources] → the functions are not marked deprecated in the SDK of macOS 26; the report repeats the check with the SDK of macOS 27.
- [A fault holds the keyboard] → the program ends itself when a key was held longer than one second, and macOS then drops the tap.

## Assumptions

Nothing here is proven yet; each has the task that proves it.

| Assumption | Proven by |
|---|---|
| One grant covers the tap, posting and `AXUIElement`, before and after the split of 27.3 | by-hand part B |
| An ad hoc app can hold the override of 27.3 | by-hand part B on 27.3 |
| The override's indicator shows while Navpaky only waits for keys | by-hand part B on 27.3 |
| An application may ignore the posted string; which ones is unknown | by-hand part B |
| `focusLost` is enough when another process turns on secure input | 3.3, by-hand part B |
| The .NET runtime's signal handlers do not disturb a Swift app | 1.1 |
| The app starts from the user's own folder on a managed Mac | by-hand part A |
| CodeQL accepts the Swift version of the runner | 1.1 |

## Open Questions

For the owner, with a recommended answer each:

1. Is a macOS app worth it when every user of 27.3 must accept "System & App Protection Override" and its indicator? Recommended: yes, build the prototype and decide with its evidence, because every app of this kind has the same problem.
2. Which other Mac gives the evidence if the company Mac cannot? Recommended: decide after part A; until then finish the CI part. A borrowed Mac first, a rented one second.
3. May the owner ask the company's administrator before the first start? Recommended: yes, and without a clear yes the app is not started there.
4. Which version and processor has the company Mac? Needed to name the right build for part A (Apple menu → About This Mac).
