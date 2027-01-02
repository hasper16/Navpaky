# Design

## Context

The engine library (`add-engine-library`) takes events as JSON and answers with actions. This change builds the smallest host on macOS that carries them out. The Windows adapters in `Navpaky.Win32` are the model for the behaviour, not for the code.

Apple's pages and its published [device management schema](https://github.com/apple/device-management) were read on 2027-01-01. Text Input Sources and secure event input have no page on Apple's site any more, so the headers of the SDK (Xcode on GitHub's macOS 26.7 runner) are the source for them.

## Goals / Non-Goals

**Goals:** a Correction from key to Layout Switch; each permission shown and named; figures for delay and memory; an app the owner can check alone, without administrator rights; a clear list of what stays unproven.

**Non-Goals:** the macOS app of the roadmap, settings, Hotkey, Undo by key, Excluded Apps, word lists on disk, signing with a developer identity, notarization, the Mac App Store, updates.

## Decisions

### D1. Swift package with three parts
`macos/Package.swift` with `EngineLibrary` (the C header as a module, and `Codable` types for its messages), `Typing` (the steps below) and the app. Tests use Swift Testing. `swift build` needs the library at a given path; CI publishes it in the same job. Swift 6 language mode, so that the compiler checks data shared between threads. The smallest macOS version, 15, stands in the package manifest and in the app's `Info.plist`, so that an older macOS refuses the app with its own message.

### D2. Permissions
| Step | API | Checked and requested with | Listed in System Settings |
|---|---|---|---|
| Hold or drop keys | `CGEvent.tapCreate` with `.defaultTap` | `CGPreflightPostEventAccess`, `CGRequestPostEventAccess` | see below |
| Retype | `CGEvent.post` | the same | see below |
| Focused control, Password Field, text before the caret | `AXUIElement` | `AXIsProcessTrustedWithOptions` | see below |
| Only watch keys (not used) | `CGEvent.tapCreate` with `.listenOnly` | `CGPreflightListenEventAccess`, `CGRequestListenEventAccess` | Input Monitoring |
| List and switch Layouts | `TISCreateInputSourceList`, `TISSelectInputSource` | none | — |

Up to macOS 27.2 the first three are under one switch: Accessibility, or Device Control and Data Access in 27.0 to 27.2. **macOS 27.3 splits it** ([release notes](https://developer.apple.com/documentation/macos-release-notes/macos-27_3-release-notes), [notes for administrators](https://support.apple.com/en-us/148830)): "Accessibility" is now for assistive technology with an entitlement from Apple, and every other app is listed under **System & App Protection Override**. Navpaky is not assistive technology, so this is what its users would see. Where each claim comes from:

| Claim for macOS 27.3 | Source |
|---|---|
| The new name for apps without the entitlement | notes for administrators |
| The split into two settings | release notes, 192585326 |
| The user is guided to grant access only to the apps that need it. What the user sees is not described | release notes, 192585326 |
| The user must confirm each of several listed risks before the button to allow works | not Apple: [TidBITS](https://tidbits.com/2026/12/08/macos-27-3-makes-powerful-app-permissions-scarier-and-more-confusing/); see Assumptions |
| An indicator is shown while an app is actively using the access | notes for administrators; release notes, 192585326 |
| The indicator is also meant for apps that post events with CoreGraphics, and not for apps that only listen with a tap | release notes, 192728601, a fixed fault |
| A tap that changes events is gated as posting and not as Input Monitoring, and is listed under the override | an engineer of Apple in the [forums](https://developer.apple.com/forums/thread/857997), before the release; see Assumptions |

The release notes page needs JavaScript; its text is also in the [data behind it](https://developer.apple.com/tutorials/data/documentation/macos-release-notes/macos-27_3-release-notes.json).

So the Space cannot be held without that permission, and no choice of tap avoids it. The alternative without it is an input method (InputMethodKit) that the user selects in place of their Layouts: it would have to copy every Layout and take over the system's own switching. It is not chosen; it is the way back if Apple closes the other one.

The app keeps the names of both generations and shows the one of the running version.

### D2a. Starting the app, and a managed Mac
The app is signed ad hoc, because Apple silicon runs no unsigned code and there is no Apple Developer account. It is not notarized. CI makes one archive per processor as a workflow artifact. Part A of the by-hand checks uses the **arm64** one, for the company Mac with its M3 Pro and macOS 27.3; the x64 one is only run on the runner, under Rosetta.

What Apple states:
- A downloaded app that is not notarized is blocked at first. The user may allow it with [Open Anyway](https://support.apple.com/guide/mac-help/mh40616/mac) and their login password, for about an hour after the first try.
- On a managed Mac this choice [may be missing](https://support.apple.com/en-us/102445).
- Input Monitoring needs an administrator; a profile can let a standard user decide, but cannot grant it (schema, `ListenEvent`, `AllowStandardUserToSetSystemService`). That option does not exist for Accessibility or posting, which a profile can grant or refuse.
- When a profile grants Accessibility, the switch is locked in macOS 27.3.

What Apple does not state on the pages found: whether a standard user may grant Accessibility, or the new override, on a Mac without profiles. Administrators [report](https://community.jamf.com/general-discussions-2/enabling-privacy-accessibility-for-non-admins-25272) that macOS asks for an administrator's password. The plan therefore expects no permission on the company Mac. There the app shows what 27.3 calls the permission and that it is missing, and the owner compares the name with System Settings. Nobody asks for it or grants it there unless the administrator agreed.

macOS recognises an ad hoc app by its exact build, so a new build loses what was granted to the last one. The by-hand checks name one build.

Company policy is never worked around: no removing of the quarantine mark, no other way of starting, no request to the user to change a managed setting. An app that reads keys can also alarm the company's security software, so the owner asks the administrator before the first start there. A blocked step is written down as not done.

### D3. Threads
- The **tap thread** runs a run loop with the event tap. Its callback copies the event into a queue of atomic numbers (`Synchronization`) and returns; it holds a Trigger Key when the last answer of the engine says so. While a key is held, later keys are held too. A held key is posted again by the worker with its number in the mark; holding ends when the tap sees the last held one come back, so no later key can overtake it. The engine lets a Trigger Key be held only once it knows the focused control, which it learns with the first key there. A Space that comes before that answer is let through, and its Word is not corrected. On the runner this happened with 35 keys sent at 0 and 1 ms each, and not at 5 ms.
- The **worker thread** owns the engine, as on Windows, and posts events.
- The **main thread** makes every call to Text Input Sources and `IsSecureEventInputEnabled`. The headers say that these are not thread safe and that an app with an interface must use the main thread.
- macOS disables a tap whose callback is slow and reports `tapDisabledByTimeout`. The callback enables it again and sends `inputLost`.

### D3a. The keyboard survives the program
Holding a key is the one thing that can take the keyboard from the user. Four cases, with limits that are design decisions:

- **The program hangs.** A watchdog on a thread of its own ends the process when a key has been held for more than one second. It takes no lock and does not wait for another thread.
- **The whole process stands still**, and the watchdog with it. A second process, the guard, gets a sign of life from the watchdog ten times a second and kills the program when none came for three seconds. It is the same executable started with `--guard`, knows nothing about keys, and ends with the program. Without it the program does not read keys. The first plan was that macOS turns the tap off; on macOS 26 a key pressed after 5 seconds had not arrived 5 seconds later (run of `01094e7`).
- **macOS slows the program down.** [App Nap](https://developer.apple.com/library/archive/documentation/Performance/Conceptual/power_efficiency_guidelines_osx/AppNap.html) throttles the processor time and the timers of an app that shows nothing, so the signs of life could come too late. While it reads keys the program therefore holds an activity (`ProcessInfo.beginActivity`, `userInitiatedAllowingIdleSystemSleep`), which still lets the Mac sleep.
- **The program ends**, killed or by the watchdog. macOS removes the tap with its process.

The keys held at that moment are lost; the text in the application stays as it was typed. Ending is chosen over letting the keys go, because a program in an unknown state would post them in an unknown order.

### D4. Keys and Key Maps
`kTISPropertyUnicodeKeyLayoutData` and `UCKeyTranslate` tell what each key types without and with Shift, Option and Caps Lock, and what a dead key gives with the next character. Option goes to the engine as `altGr`. Numbers come from the table in `docs/engine-library.md`; on an ISO keyboard (`KBGetLayoutType`) the two keys macOS swaps are swapped back. An input source without layout data is an input method and is installed without keys.

The input source's identifier, such as `com.apple.keylayout.Russian`, is the Layout's name. Its Language is the first entry of `kTISPropertyInputSourceLanguages` that the engine knows. Only enabled sources are listed: the header warns that listing all installed ones costs memory.

### D5. Replacing
Backspace is posted as many times as `erase` says, then the text with `keyboardSetUnicodeString`. Apple notes that an application may ignore that string and translate the key itself, so the report lists applications where this happens. The alternative for them is to switch the Layout first and post the keys of the new Layout. The pasteboard is not used.

Posted events carry a mark in `eventSourceUserData`; the tap passes them on and does not queue them. Held keys are posted again after the replacement, in order.

Where Accessibility gives the text before the caret, it is compared with `expected` first.

### D6. Focus and passwords
The worker asks `AXUIElement` for the focused control at every key, before the engine gets that key, and waits at most 0.1 seconds for all answers together. Notifications (`NSWorkspace`, `AXObserver`) were planned first, but one that arrives after the next key would let the first key of a Password Field through. Without an answer the focus counts as unknown, and the key is not read. The first answer of an application can take longer than that, which cost the first key and so the first Word on macOS 26. So the worker also asks, up to five times, at the start and when `NSWorkspace` reports another active application. That is only a hint; each key is still checked, and it stops when a key waits.

**Giving up the Word, not the keyboard.** All questions about one key, also the comparison before a replacement, end 250 ms after it was pressed. That leaves 50 ms to post it within the limit of 300 ms, which is the same as in the Linux prototype. A key is not read when its focus is not known in time, or when a later key or click has already reached an application, as on Windows: the answer may then be about another control. A held key behind a held Tab, Enter, arrow or shortcut is not read either, because the focus may be about to move. An application that is busy with its first key can cost the first Word this way: on the runner a new window took 117 ms, and the next key came after 30 ms. After an unread key the worker reads nothing until the Word has ended; otherwise the rest of a Word could be corrected as a Word of its own. It tells the engine `focusLost`, so no further key is held. The bundle identifier of the control's process is the application's name. A control with the subrole `kAXSecureTextFieldSubrole` is a Password Field. `IsSecureEventInputEnabled` is true when any process turned protection on, and then the tap gets no keys; the host sends `focusLost`, so the Word is dropped.

### D7. Checks
- Unit tests for the key table, Key Maps, the queue of held keys and the messages.
- One end-to-end test on the runner: a window with a text field and a secure field, keys posted from a second process without the mark, and the field's text and the active Layout read afterwards.
- The tests that need US and Russian record the enabled Layouts and the active one before, and put them back afterwards.
- By-hand checks in two parts, each short enough for the owner alone and with invented words only. Part A needs no permission: open the app, read the permission states, list and switch the Layouts, and type in another app to see that nothing changes. Part B needs the permission and covers the last column of the proposal's table.

### D8. Rules for Swift, and for Rust
The C# rules stay as they are. Each language gets the same strictness. The owner approved the text on 2027-01-01. It comes into `AGENTS.md`, `GLOSSARY.md` and the security table with `add-engine-library`. That change is merged into this branch before any Swift code, and into `main` before this change is. This table gives the reasons; if it differs from that text, the text counts.

| | Swift (`macos/`) | Rust (`linux/`) |
|---|---|---|
| Style guide | [Google Swift Style Guide](https://google.github.io/swift/), as for C#; it builds on Apple's API Design Guidelines | [Rust Style Guide](https://doc.rust-lang.org/style-guide/), and the [Rust API Guidelines](https://rust-lang.github.io/api-guidelines/) for names |
| Format and lint | `swift format lint --strict`, part of the Swift toolchain | `cargo fmt --check`; `cargo clippy` with the groups `all` and `pedantic` |
| Warnings as errors | `-warnings-as-errors`; Swift 6 language mode | `cargo clippy --locked --all-targets -- -D warnings` |
| Static analysis | CodeQL for Swift, on a macOS runner | CodeQL for Rust, once `codeql.yml` may be changed |
| Tests | `swift test` (Swift Testing) | `cargo test --locked` |
| Public interface | documentation comments; the lint rule for them is on | `missing_docs` is an error |
| Unsafe code | only in the target `EngineLibrary` and around the C functions of macOS, each use with its reason | `undocumented_unsafe_blocks` and `unsafe_op_in_unsafe_fn` are errors |
| Dependencies | no third-party package | `cargo deny check`: known vulnerabilities, licences compatible with GPL-3.0-only, crates.io only |
| Exceptions | `// swift-format-ignore: <rule>` with the reason beside it | `#[expect(..., reason = "...")]` only |
| Commit scope | `macos` | `linux` |
| Security table: keyboard capture | `macos/**` | `linux/src/**`, `linux/extension/**`, `linux/**/*.service` |
| Security table: dependencies | `macos/Package.swift` | `linux/Cargo.toml`, `linux/Cargo.lock`, `linux/deny.toml` |

SwiftLint is left out: it is a third-party tool, and the other three cover the rules we have for C#.

The Rust column is a copy of D9 of `study-linux-input` ([hasper16/Navpaky#142](https://github.com/hasper16/Navpaky/pull/142)).

In `GLOSSARY.md`, a Layout is a keyboard layout installed for the user, on any system, and two terms come from the Linux design, **Helper** (the privileged part that holds the keyboards) and **Session Part** (the part that switches the Layout).

## Risks / Trade-offs

- [The permissions of CI differ from a user's Mac] → nothing about prompts is called proven by CI.
- [Users refuse the permission of macOS 27.3] → the prototype records exactly what they see; the owner decides with it whether the macOS app goes on.
- [Apple restricts the override further] → the input method of D2 is the way back.
- [Withdrawing the permission while the tap runs could block the keyboard; developers report it] → the app watches the permission, removes its tap at once when it is gone, and this is checked first on a Mac with a mouse at hand.
- [The Mac App Store requires the sandbox] → the prototype runs without one; the report answers whether the same steps work inside it.
- [No page on Apple's site for Text Input Sources] → the functions are not marked deprecated in the SDK of macOS 26; the report repeats the check with the SDK of macOS 27.
- [A fault holds the keyboard] → D3a; the keys held at that moment are lost.

## Assumptions

Nothing here is proven yet; each has the task that proves it.

| Assumption | Proven by |
|---|---|
| One grant covers the tap, posting and `AXUIElement`, before and after the split of 27.3 | by-hand part B |
| An ad hoc app can hold the override of 27.3 | by-hand part B on 27.3 |
| The user must confirm several listed risks before the override can be allowed (read at TidBITS, not at Apple) | by-hand part B on 27.3 |
| The released 27.3 lists an app with a tap that changes events under the override (said by an engineer of Apple before the release) | by-hand part B on 27.3 |
| The guard gives the keyboard back within 5 seconds when the program stands still | 3.4 on macOS 15 and 26; by-hand part B on a later one |
| macOS removes the tap of a killed process, and keys arrive again within 0.5 seconds | 3.4; by-hand part B |
| The override's indicator shows while Navpaky only waits for keys | by-hand part B on 27.3 |
| An application may ignore the posted string; which ones is unknown | by-hand part B |
| `focusLost` is enough when another process turns on secure input | 3.3, by-hand part B |
| The .NET runtime's signal handlers do not disturb a Swift app | 1.1 |
| The app starts from the user's own folder on a managed Mac | by-hand part A |
| An app built with the SDK of macOS 26 on the runner starts on macOS 27.3 and reads the state of the new permission there | by-hand part A |
| CodeQL accepts the Swift version of the runner | 1.1 |

## Answers of the owner

On 2027-01-01 the owner accepted this specification with the recommended answers, in the orchestrator's session:

1. Is a macOS app worth it when every user of 27.3 must accept "System & App Protection Override" and its indicator? **Yes**, build the prototype and decide about the app with its evidence. Every app of this kind has the same problem.
2. Which other Mac gives the evidence if the company Mac cannot? **Not chosen yet**; decided after part A. A full check will probably need another Mac. A borrowed one first, a rented one second.
3. Is the company's administrator asked before the first start? **Yes**, by the owner. Without a clear yes nothing is started on that Mac.
4. Which Mac is it? An M3 Pro with macOS 27.3.

Later that day the owner also approved the text of the rules (D8), which comes with `add-engine-library`.

On 2027-01-02 the owner was asked whether the code of this prototype may start before 1.1.0 is released, and answered yes. The code stays on its own branch and is checked only on GitHub, nothing is merged before the release, and if the library changes again, part of the prototype is adapted.
