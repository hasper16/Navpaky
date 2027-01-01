# Design

## Context

See proposal.md for the motivation. ADR 0002 already gives the engine one entry point: an event goes in, a list of actions comes out, and the host executes them. The library is that entry point with a C signature. `Navpaky.Core` is pure .NET without reflection-based JSON.

NativeAOT exports only methods of the published project itself ([Native exports](https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/interop#native-exports)), builds only shared libraries officially, cannot unload them ([Building native libraries](https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/libraries)), and does not compile for another operating system.

## Evidence

A throwaway spike published the engine with four exports and called it from C: three Layouts, "ghbdtn" corrected four times, then 100,000 keys.

| | Windows x64 | Linux x64 | macOS arm64 | macOS x64 (emulated) |
|---|---|---|---|---|
| Library | 39.2 MB | 39.1 MB | 39.2 MB | — |
| Load | 6 ms | 0.2 ms | 2.4 ms | 901 ms, once |
| Create an engine | 3 ms | 2.5 ms | 1.3 ms; 8.2 ms in the first run | 9 ms |
| Three Language Profiles | 91–95 ms | 63–70 ms | 76–115 ms | 142 ms |
| First corrected Word | 0.24–0.39 ms | 0.12–0.16 ms | 0.09–0.13 ms | 3.3 ms |
| 100,000 keys | 180 ms | 135–141 ms | 117–144 ms | 202 ms |
| Memory of the C program after them | 71 MB | 76 MB | 78 MB | 66 MB |

Windows was measured on the owner's PC, the rest on GitHub's runners. The Correction was right everywhere, an exception inside the library came back as a number, and there were no trim or AOT warnings, also with all of `Navpaky.Core` kept. Apple's linker prints a few warnings about debug data of the .NET runtime itself.

Of the 1,108 tests of `Navpaky.Core`, 1,103 passed on Linux and macOS. The other five test file locks, read-only files and paths of Windows. Without culture data nine more failed on every system: they ask for culture names or the Turkish culture itself.

Limits for going on with NativeAOT, written down after the spike and not before it: at most 60 MB per system, 250 ms for three Language Profiles, 150 MB of memory, no trim or AOT warning, and the medians of the spec. Every system is inside them. A later .NET version or a new Language that breaks one stops the work, and the owner decides; the smoke test checks the medians on every run.

## Goals / Non-Goals

**Goals:** one engine for three apps; an interface that is easy to call from Swift and Rust; wrong use by a host gives a status, not a crash or a wrong Correction; no change to `Navpaky.Core`.

**Non-Goals:** a stable interface for other people's programs (the apps ship with their library, so the interface may change with its version number); static libraries; Windows on Arm, Linux on Arm and musl; recognising the Hotkey.

## Decisions

### D1. Project and names
`src/Navpaky.EngineLibrary`, assembly `navpaky_engine`. A project called `Navpaky.Engine.*` would create a namespace `Navpaky.Engine`, which hides the class `Engine`. The project publishes with NativeAOT only when a runtime identifier is given, so an ordinary build, such as that of the Windows release, downloads no AOT compiler. The trim and AOT analyzers run in every build.

`InvariantGlobalization` is on. Otherwise the Linux library needs the system's ICU library and ends the process when it is missing. The engine compares ordinally and lowers case with the invariant culture, so Decisions stay the same; CI runs the tests of `Navpaky.Core` in that mode too. Only `LayoutId.LanguageCode` differs, and the library does not use it.

### D2. Six functions and JSON
```c
int32_t navpaky_engine_version(void);
int32_t navpaky_engine_create(const uint8_t *json, int32_t length, uint64_t *engine);
int32_t navpaky_engine_handle(uint64_t engine, const uint8_t *json, int32_t length,
                              uint8_t **answer, int32_t *answer_length);
int32_t navpaky_engine_words(uint64_t engine, uint8_t **answer, int32_t *answer_length);
void    navpaky_engine_free(uint8_t *answer);
int32_t navpaky_engine_destroy(uint64_t engine);
```
Events and actions are tagged JSON objects (`{"type":"keyDown",...}`), which Swift's `Codable` and Rust's `serde` read into enums. The library has its own message types with source-generated JSON, because the JSON types of `Navpaky.Core` are internal and describe files of the Windows app.

Alternatives: a C struct per event and action gives 16 events and 10 actions with nested lists, and each needs matching ownership rules in three languages. A flat call for keys and JSON for the rest gives two ways in; the spike and the smoke test show JSON is fast enough without it.

Reading is strict: unknown and missing fields, null where a value is needed, numbers in place of names and undefined names are refused. The type may stand anywhere in the object, because Swift does not keep the order of keys.

### D3. An engine is a number
`create` returns a number that is never used twice, looked up in a table on every call. A stale or invented number gives a status. A pointer would make the same mistake a crash or a use of freed memory.

### D4. Status numbers
| Status | Meaning | The engine |
|---|---|---|
| 0 ok | the answer is set | changed |
| 1 invalid argument | a null pointer or a negative length | unchanged |
| 2 invalid message | the JSON or its content is not valid | unchanged |
| 3 unknown engine | destroyed or never created | — |
| 4 busy | another call is running for this engine | unchanged |
| 5 failed | an internal failure, now or earlier | unusable; create a new one |

A message is read and turned into the engine's event completely before the engine sees it, so a failure there is status 2 and leaves the engine as it was. A failure after that may have left half a change, so the engine is not used again. Each export catches every exception and returns a number. Exception texts are dropped, because JSON errors can quote their input. What no library can catch, such as the process running out of stack, still ends the host; JSON depth is limited to keep input from causing it.

### D5. Threads, time and memory
- One call at a time per engine; the library checks it with one atomic flag and answers `busy` rather than waiting, so a host can never deadlock. Loading Language Profiles takes tens of milliseconds each, so hosts call from a worker thread, never from the keyboard callback, as on Windows.
- `time` is in microseconds on any clock that only goes forward. Keys, focus and Layout events must use the same one, because the engine drops keys stamped at or before a focus change. Pauses and "last used" dates use the system's wall clock inside the library.
- Input is copied before the call returns. Answers are allocated by the library and freed by it. `free(NULL)` does nothing.
- The library stays loaded until the process ends.

### D6. Keys
The number of a key is its position in scan code set 1, as in `Navpaky.Core`. The engine relies on two facts of that set: Space is 0x39, and the numbers of a row run from left to right, which finds neighbouring keys for Typo Corrections. Other numbers would need a change in Core.

On Linux the evdev codes equal set 1 for the main block. macOS has its own virtual key codes, and its host translates them with the table in `docs/engine-library.md`. On ISO keyboards macOS swaps the two keys left of "1" and left of "Z"; the macOS change handles that, because only that host can ask for the keyboard type.

Modifiers are `shift`, `capsLock`, `altGr`, `control`, `alt` and `windows`. `windows` is the Windows logo key, Cmd or Super. Option on macOS, when it types text, is `altGr`, as AltGr is on Windows. The library fills both places where the engine looks for Shift.

### D7. Layouts
A host names a Layout with its own text, such as `com.apple.keylayout.Russian` or `us(intl)`, and the code of its Language. The engine identifies Layouts by Windows numbers whose low half is the Language. The library gives each new text the next free number: the Windows language number of its Language in the low half and a running number from 0x8000 in the high half, above every Layout that a Language Profile lists. The table lives as long as the engine, so a Layout that goes and returns keeps its number.

Without it both hosts would repeat the same table of Windows numbers. A test compares the table of 22 Languages with the bundled index.

### D8. Applications
The text becomes the engine's program path. It compares both sides in one form, without case and with one kind of slash, so a bundle identifier and a path such as `/usr/bin/x` both match. The engine's second identity for packaged Windows apps stays empty: it is compared as written, and a path with `/` would never match there.

### D9. Hotkey and settings
The engine never reads the Hotkey: it gets `manualCorrectionRequested`. Each host recognises its own gesture, with its own key codes, so no Windows virtual-key code crosses the interface. The settings message holds only the twelve settings the engine reads. Hosts store their own settings.

### D10. Answers
```json
{"actions":[{"type":"replaceText","expected":"…","replacement":"…","erase":6,"mustMatch":false}],
 "state":{"heldTriggerKeys":["space","enter"],"gate":"applies","offersLastWord":true,
          "timePassedAt":123000000,"activeLanguages":["en","ru"]}}
```
- `erase` counts grapheme clusters, as the Windows app does when it sends Backspace.
- `state` holds what the Windows worker reads from the engine after each event. `timePassedAt` is the earlier of the two expiry times. `activeLanguages` also shows a Language whose profile failed to load: it is missing.
- `wordListsChanged` carries no lists, because every use of a Protected Word raises it, on the path of a held key. The host calls `navpaky_engine_words` when it saves.
- `undoPerformed` carries no text: no host needs it.
- `RecordIncident` has no message: the engine never returns it, only the Windows app creates it. A test fails when Core gets an event or an action that the library neither maps nor names as left out.

### D11. Checks
- `tests/Navpaky.EngineLibrary.Tests` drives the library's code in .NET through the same bytes: every message, strict reading, numbers of Layouts, statuses, equality with an engine fed directly.
- `tests/engine-library-smoke/main.c` is compiled against the header and linked with the published library on each runner, so header and exports cannot drift apart. It makes a Correction, checks each status, types 1,000 Words and measures.
- A new workflow, `engine-library.yml`, runs on Windows, Linux and macOS: publish, smoke test, `Navpaky.Core.Tests`, and those tests again with invariant globalization. macOS publishes for both processors. AOT and trim warnings are errors. The jobs are not required checks until the owner adds them.

## Risks / Trade-offs

- [The library needs the C library version of the machine it is built on] → built on `ubuntu-latest` it needs glibc 2.34, so Ubuntu 22.04, Debian 12 and Fedora 35 or later; the Linux change builds on an older system if it must run on older ones. On macOS .NET 11 needs macOS 14.
- [The .NET runtime installs signal handlers in the host's process on macOS and Linux] → not seen to disturb the C program; the first change of each app checks it with its own runtime.
- [The .NET garbage collector pauses a call] → it runs on the host's worker thread; the smoke test reports the slowest key.
- [An engine in the library and one in .NET drift apart] → both are the same source; a test compares their answers.
- [About 39 MB per system, most of it Language Profiles] → the Windows app already ships the same data. Compressing it would cost start-up time, so it is left for later, if a package is too large.
- [Keys reach the library as JSON text in memory] → as before, typed text exists only in memory; answers are freed by the host right after use.

## Assumptions

Not proven by this change:

| Assumption | Proven by |
|---|---|
| The .NET runtime lives beside the Swift runtime in one process, signal handlers included | task 1.1 of `add-macos-typing-prototype` |
| The same beside the Rust runtime | task 4.6 of `study-linux-input`, which loads the library in the restricted systemd unit of the Linux helper |
| The library works in a process that forbids writable and executable memory, as the Linux helper would be | the same task 4.6 |
| glibc 2.34 is old enough for the Linux users Navpaky wants | the Linux release |
| The answer to a Correction gives each host what it needs to retype | see the open question |

## Open Questions

- `replaceText` carries the text and not the target Layout, which comes with `switchLayout` after the replacement. The Linux study would press keys and so must switch first; macOS may need the same for applications that ignore posted text. Recommended: leave version 1 as it is, and add the target Layout with the prototype that proves the need. Each app ships with its own library, so the version number is enough to change the interface.
