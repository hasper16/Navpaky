# Engine library

The engine of Navpaky as a shared library with a C interface, for the macOS app (Swift) and the Linux app (Rust). The Windows app does not use it: it calls `Navpaky.Core` directly. Why: [ADR 0007](adr/0007-native-apps-share-one-engine-library.md). Requirements: the `engine-library` spec.

The host reads keys, focus and Layouts and sends them as events. The library answers with the actions to carry out. The functions and statuses are in [`navpaky_engine.h`](../src/Navpaky.EngineLibrary/navpaky_engine.h); this page describes the messages. `DocumentTests` reads each of them, so a message here that the library does not accept fails the build.

## Build

The [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) and the system's C toolchain are needed: clang and zlib on Linux, the Xcode command-line tools on macOS, the C++ tools of Visual Studio on Windows. Each system builds its own library; macOS builds both of its processors.

```bash
dotnet publish src/Navpaky.EngineLibrary -c Release -r linux-x64 -o out
```

| `-r` | File | Runs on |
|---|---|---|
| `osx-arm64`, `osx-x64` | `libnavpaky_engine.dylib` | macOS 14 or later |
| `linux-x64` | `libnavpaky_engine.so` | glibc 2.34 or later, such as Ubuntu 22.04 or Debian 12 |
| `win-x64` | `navpaky_engine.dll` | Windows 10 or later; only checked, not shipped |

The workflow `engine-library.yml` builds all four and runs `tests/engine-library-smoke/main.c`, which is also an example of a host.

## Rules for a host

- At start, compare `navpaky_engine_version()` with `NAVPAKY_ENGINE_VERSION`. The number changes when an older host could no longer work with the library. Ship the library with the app that was built for it.
- Call an engine from one worker thread, never from the keyboard callback. The first event with a new Language loads its Language Profile, which takes tens of milliseconds.
- Send `layoutsInstalledChanged`, then `layoutChanged`, then `focusChanged`, before the first key. Without a known focus the engine keeps no Keystrokes, because the control may be a Password Field.
- `time` is in microseconds from 0 to 2^53 - 1, on one clock that only goes forward. Keys, focus and Layout events must use the same clock: the engine drops a key stamped at or before the latest focus change.
- After status 2 the engine is as it was; the message was wrong. After status 5 destroy the engine and create a new one with the word lists saved last.
- Free each answer right after reading it, and do not log messages or answers: they hold typed text.
- Names are written as on this page. Every field is required unless it is marked optional; unknown fields are refused. An optional field may be `null` or missing.

## Keys

`scanCode` names a key by its position, as the number of that position in scan code set 1, whatever it types. Other systems number the same positions differently:

| Key (US) | `scanCode` | macOS name | macOS | Linux name |
|---|---|---|---|---|
| A | 30 | `kVK_ANSI_A` | 0 | `KEY_A` |
| B | 48 | `kVK_ANSI_B` | 11 | `KEY_B` |
| C | 46 | `kVK_ANSI_C` | 8 | `KEY_C` |
| D | 32 | `kVK_ANSI_D` | 2 | `KEY_D` |
| E | 18 | `kVK_ANSI_E` | 14 | `KEY_E` |
| F | 33 | `kVK_ANSI_F` | 3 | `KEY_F` |
| G | 34 | `kVK_ANSI_G` | 5 | `KEY_G` |
| H | 35 | `kVK_ANSI_H` | 4 | `KEY_H` |
| I | 23 | `kVK_ANSI_I` | 34 | `KEY_I` |
| J | 36 | `kVK_ANSI_J` | 38 | `KEY_J` |
| K | 37 | `kVK_ANSI_K` | 40 | `KEY_K` |
| L | 38 | `kVK_ANSI_L` | 37 | `KEY_L` |
| M | 50 | `kVK_ANSI_M` | 46 | `KEY_M` |
| N | 49 | `kVK_ANSI_N` | 45 | `KEY_N` |
| O | 24 | `kVK_ANSI_O` | 31 | `KEY_O` |
| P | 25 | `kVK_ANSI_P` | 35 | `KEY_P` |
| Q | 16 | `kVK_ANSI_Q` | 12 | `KEY_Q` |
| R | 19 | `kVK_ANSI_R` | 15 | `KEY_R` |
| S | 31 | `kVK_ANSI_S` | 1 | `KEY_S` |
| T | 20 | `kVK_ANSI_T` | 17 | `KEY_T` |
| U | 22 | `kVK_ANSI_U` | 32 | `KEY_U` |
| V | 47 | `kVK_ANSI_V` | 9 | `KEY_V` |
| W | 17 | `kVK_ANSI_W` | 13 | `KEY_W` |
| X | 45 | `kVK_ANSI_X` | 7 | `KEY_X` |
| Y | 21 | `kVK_ANSI_Y` | 16 | `KEY_Y` |
| Z | 44 | `kVK_ANSI_Z` | 6 | `KEY_Z` |
| 1 | 2 | `kVK_ANSI_1` | 18 | `KEY_1` |
| 2 | 3 | `kVK_ANSI_2` | 19 | `KEY_2` |
| 3 | 4 | `kVK_ANSI_3` | 20 | `KEY_3` |
| 4 | 5 | `kVK_ANSI_4` | 21 | `KEY_4` |
| 5 | 6 | `kVK_ANSI_5` | 23 | `KEY_5` |
| 6 | 7 | `kVK_ANSI_6` | 22 | `KEY_6` |
| 7 | 8 | `kVK_ANSI_7` | 26 | `KEY_7` |
| 8 | 9 | `kVK_ANSI_8` | 28 | `KEY_8` |
| 9 | 10 | `kVK_ANSI_9` | 25 | `KEY_9` |
| 0 | 11 | `kVK_ANSI_0` | 29 | `KEY_0` |
| - _ | 12 | `kVK_ANSI_Minus` | 27 | `KEY_MINUS` |
| = + | 13 | `kVK_ANSI_Equal` | 24 | `KEY_EQUAL` |
| [ { | 26 | `kVK_ANSI_LeftBracket` | 33 | `KEY_LEFTBRACE` |
| ] } | 27 | `kVK_ANSI_RightBracket` | 30 | `KEY_RIGHTBRACE` |
| ; : | 39 | `kVK_ANSI_Semicolon` | 41 | `KEY_SEMICOLON` |
| ' " | 40 | `kVK_ANSI_Quote` | 39 | `KEY_APOSTROPHE` |
| left of 1 | 41 | `kVK_ANSI_Grave` | 50 | `KEY_GRAVE` |
| backslash | 43 | `kVK_ANSI_Backslash` | 42 | `KEY_BACKSLASH` |
| , < | 51 | `kVK_ANSI_Comma` | 43 | `KEY_COMMA` |
| . > | 52 | `kVK_ANSI_Period` | 47 | `KEY_DOT` |
| / ? | 53 | `kVK_ANSI_Slash` | 44 | `KEY_SLASH` |
| left of Z (ISO only) | 86 | `kVK_ISO_Section` | 10 | `KEY_102ND` |
| Space | 57 | `kVK_Space` | 49 | `KEY_SPACE` |
| Backspace | 14 | `kVK_Delete` | 51 | `KEY_BACKSPACE` |
| Tab | 15 | `kVK_Tab` | 48 | `KEY_TAB` |
| Enter | 28 | `kVK_Return` | 36 | `KEY_ENTER` |

The Linux codes in `linux/input-event-codes.h` are the same numbers as `scanCode`. `tests/engine-library-smoke/check_keys.py` compares this table with the headers of both systems. On an ISO keyboard macOS swaps two keys: `kVK_ISO_Section` is the one left of 1 (41) and `kVK_ANSI_Grave` the one left of Z (86).

`kind` says what a key does:

| `kind` | Keys |
|---|---|
| `character` | types a character in some installed Layout |
| `backspace` | Backspace |
| `space`, `enter`, `tab` | the Trigger Keys; `enter` also on the numeric keypad |
| `navigation` | arrows, Home, End, Page Up, Page Down, forward Delete, Escape |
| `modifier` | Shift, Ctrl, Alt or Option, Cmd or Super on their own |
| `other` | the rest, such as function keys and Caps Lock |

For keys outside the table the engine uses only `kind`; send `scanCode` 0.

## Start

`navpaky_engine_create` takes the settings and, optionally, the word lists saved earlier. The host keeps the settings and their defaults.

```json start
{
  "settings": {
    "autoCorrectionEnabled": true,
    "triggerKeys": ["space", "enter", "tab"],
    "excludedApps": ["com.example.terminal"],
    "pausedUntil": "2027-01-01T12:00:00Z",
    "skipAfterManualLayoutSwitch": true,
    "sensitivity": "balanced",
    "statisticsEnabled": false,
    "analysisLogEnabled": false,
    "repeatedHotkeyFixesPreviousWord": false,
    "correctSwappedLetters": false,
    "correctNeighbouringKey": false,
    "correctUkrainianEAndY": false
  },
  "words": {
    "protected": [
      {"text": "zorbit", "source": "user", "lastUsed": "2027-01-01T12:00:00+00:00"}
    ],
    "learned": [
      {"text": "zibrit", "language": "en", "source": "auto",
       "lastUsed": "2027-01-01T12:00:00+00:00"}
    ]
  }
}
```

`pausedUntil` is optional. `sensitivity` is `cautious`, `balanced` or `aggressive`. `source` is `user` or `auto`. `navpaky_engine_words` returns the object under `words`.

A Language is its two-letter code: `en`, `ru`, `uk`, `be`, `bg`, `kk`, `ka`, `hy`, `he`, `pl`, `cs`, `el`, `de`, `es`, `fr`, `it`, `pt`, `tr`, `sk`, `hu`, `ro`, `lt`.

## Events

A key went down. Keys that the host itself injects are not sent. `altGr` is AltGr, or Option on macOS when it types text; `windows` is the Windows logo key, Cmd or Super. `focusConfirmed` is true when the host made sure that the focused control is not a Password Field. `held` is true when the host keeps the key from the application until the answer.

```json event
{"type": "keyDown", "time": 1000000, "scanCode": 34, "kind": "character", "shift": false,
 "capsLock": false, "altGr": false, "control": false, "alt": false, "windows": false,
 "focusConfirmed": true, "held": false}
```

The mouse was clicked, focus moved, or the host no longer knows where focus is. `app` is one text that names the application, such as its bundle identifier or the path of its program; it is compared with `excludedApps` without regard to case. `isElevated` is true for a window the host may not type into.

```json event
{"type": "mouseClick", "time": 1000000}
```

```json event
{"type": "focusChanged", "time": 1000000, "app": "com.example.editor", "isPassword": false,
 "isElevated": false}
```

```json event
{"type": "focusLost", "time": 1000000}
```

Keys may have been missed.

```json event
{"type": "inputLost", "time": 1000000}
```

The installed Layouts, all of them each time. `id` is the host's own name, unique in the list. `language` is optional: without it, or without `keys`, the Layout takes part in Layout Switches only. Each key gives its text without and with Shift; the fields after `deadShifted` are optional. With `capsLock` true, Caps Lock swaps the two texts. `capsLocked`, `capsLockedShifted`, `capsLockedAltGr` and `capsLockedShiftedAltGr` are for keys on which Caps Lock types a third text. `deadKeys` is optional and says what an accent gives with the next character.

```json event
{
  "type": "layoutsInstalledChanged",
  "time": 1000000,
  "layouts": [
    {"id": "com.example.input-method"},
    {
      "id": "com.example.polish",
      "language": "pl",
      "keys": [
        {"scanCode": 44, "normal": "z", "shifted": "Z", "capsLock": true, "deadNormal": false,
         "deadShifted": false, "altGr": "ż", "shiftedAltGr": "Ż", "capsLockAltGr": true,
         "deadAltGr": false, "deadShiftedAltGr": false},
        {"scanCode": 41, "normal": "`", "shifted": "~", "capsLock": false, "deadNormal": false,
         "deadShifted": true}
      ],
      "deadKeys": [{"accent": "~", "combinations": {"a": "ą", "e": "ę"}}]
    }
  ]
}
```

Another Layout became active. `byUser` is false when the host switched it for an action.

```json event
{"type": "layoutChanged", "time": 1000000, "layout": "com.example.polish", "byUser": true}
```

The settings changed; all of them, as at the start.

```json event
{
  "type": "settingsChanged",
  "time": 1000000,
  "settings": {
    "autoCorrectionEnabled": false, "triggerKeys": [], "excludedApps": [],
    "skipAfterManualLayoutSwitch": true, "sensitivity": "cautious", "statisticsEnabled": false,
    "analysisLogEnabled": false, "repeatedHotkeyFixesPreviousWord": false,
    "correctSwappedLetters": false, "correctNeighbouringKey": false,
    "correctUkrainianEAndY": false
  }
}
```

The host paused itself after repeated keyboard failures, or resumed.

```json event
{"type": "selfPauseChanged", "time": 1000000, "paused": true}
```

Time passed. Send it when the clock reaches `timePassedAt` of the latest answer, so that the engine forgets old Words.

```json event
{"type": "timePassed", "time": 1000000}
```

The user asked for an Undo.

```json event
{"type": "undoRequested", "time": 1000000}
```

The user pressed the Hotkey. `selection` (optional) is the selected text. `selectionUnreadable` (optional) is true when there is a selection that the host could not read.

```json event
{"type": "manualCorrectionRequested", "time": 1000000, "selection": "ghbdtn"}
```

The host finished a `replaceText` or `typeOverSelection`. Actions that follow from it come in this answer. `applied` is false when the host changed nothing.

```json event
{"type": "replacementFinished", "time": 1000000, "applied": true}
```

The user asked to leave the last Word alone from now on.

```json event
{"type": "leaveLastWordAlone", "time": 1000000}
```

The user edited a word list: with `language` the Learned Words, without it the Protected Words.

```json event
{"type": "wordListEdited", "time": 1000000, "text": "zorbit", "language": "en", "remove": false}
```

The user imported word lists.

```json event
{"type": "wordListsImported", "time": 1000000,
 "lists": {"protected": [], "learned": []}}
```

## Answer

```json answer
{
  "actions": [{"type": "switchLayout", "layout": "com.example.polish"}],
  "state": {
    "heldTriggerKeys": ["space", "enter"],
    "gate": "applies",
    "offersLastWord": true,
    "timePassedAt": 121000000,
    "activeLanguages": ["en", "pl"]
  }
}
```

Carry the actions out in their order. `state` is how the engine stands after the event:

- `heldTriggerKeys`: the keys to keep from the application until the answer to them. After that answer the host lets the key through, or types it after the replacement.
- `gate`: `applies`, or the first reason why Auto Correction is off: `off`, `paused`, `selfPaused`, `excludedApp`, `passwordField`, `elevated`, `layoutSwitchedByUser`.
- `offersLastWord`: whether `leaveLastWordAlone` would do something.
- `timePassedAt`: when to send `timePassed`, always later than the event just handled, or `null`.
- `activeLanguages`: the Languages of the installed Layouts whose Language Profiles are loaded.

## Actions

Replace the text before the caret. `erase` is the number of times to press Backspace. Read the text before the caret first, where the control allows it, and change nothing when it is not `expected`. With `mustMatch` true, change nothing when it cannot be read either. Answer with `replacementFinished`.

```json action
{"type": "replaceText", "expected": "ghbdtn", "replacement": "привет", "erase": 6,
 "mustMatch": false}
```

Type over the selection, if it still is `selected`. Answer with `replacementFinished`.

```json action
{"type": "typeOverSelection", "selected": "ghbdtn", "replacement": "привет"}
```

Switch the Layout, then send `layoutChanged` with `byUser` false.

```json action
{"type": "switchLayout", "layout": "com.example.polish"}
```

An Undo was carried out.

```json action
{"type": "undoPerformed"}
```

Add one to a counter of the statistics. `duration` is in microseconds or `null`. Counters: `wordsAnalysed`, `autoCorrections`, `manualCorrections`, `typoCorrections`, `undos`, `correctDecisions`, `deferDecisions`, `keepDecisions`, `protectedWordDecisions`.

```json action
{"type": "recordStat", "counter": "autoCorrections", "duration": 1500}
```

Write an entry to the word-analysis log. It comes only while `analysisLogEnabled` is true. `decision` is `keep`, `defer` or `correct`; `typo` is the Typo Correction or `null`.

```json action
{"type": "logAnalysis", "word": "ghbdtn", "layout": "com.example.english",
 "renderings": [{"layout": "com.example.russian", "text": "привет"}], "decision": "correct",
 "protectedWord": false, "typo": null}
```

The word lists changed. Read them with `navpaky_engine_words` when saving; this action can come with every Word, so save with a delay.

```json action
{"type": "wordListsChanged"}
```

An import ended: entries added, entries that were there already, and entries without room.

```json action
{"type": "wordListsMerged", "added": 2, "present": 1, "noRoom": 0}
```

A word was not added, because its list is full.

```json action
{"type": "wordListFull"}
```

The last Word was added to the Protected Words.

```json action
{"type": "lastWordLeftAlone", "text": "ghbdtn"}
```
