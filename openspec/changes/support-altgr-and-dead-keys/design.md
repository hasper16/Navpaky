# Design

## Context

`KeyMap.Render` returns nothing for a Word with an AltGr Keystroke or a dead key, and every caller then leaves the Word alone. The Key Map holds each key's text without and with Shift, read with `ToUnicodeEx` on the worker thread.

## Evidence

### Layout tables

Read on Windows 11 build 26300 from `System32\kbd*.dll`, without loading a Layout. All Layouts below are on the development PC. Microsoft documents the format in `kbd.h` of the Windows Driver Kit and in its [keyboard layout samples](https://learn.microsoft.com/en-us/samples/microsoft/windows-driver-samples/keyboard-layout-samples/).

| Layout | KLID | Ordinary letters need | Caps Lock has its own text |
|---|---|---|---|
| Polish (Programmers) | 00000415 | AltGr (nine letters) | no; it applies to AltGr letters |
| Polish (214) | 00010415 | dead key ˛ | no |
| Czech, Czech (QWERTY) | 00000405, 00010405 | dead keys ´ ˇ | yes: ě š č ř ž ý á í é ú ů |
| Czech Programmers | 00020405 | AltGr, and dead keys with AltGr | no |
| Greek | 00000408 | dead keys ΄ ¨ ΅ | no |
| German | 00000407 | nothing; ´ ` ^ are dead keys | no |
| Spanish, Latin American | 0000040A, 0000080A | dead keys ´ ¨ | no |
| French (Legacy, AZERTY) | 0000040C | dead keys ^ ¨ | no |
| French (Standard, AZERTY) | 0001040C | dead keys ^ ¨ | no |
| Italian | 00000410 | nothing | no |
| Portuguese, Brazilian ABNT and ABNT2 | 00000816, 00000416, 00010416 | dead keys ´ ` ~ ^ | no |
| Turkish Q, Turkish F | 0000041F, 0001041F | nothing; â î û with ^ | no |
| US-International | 00020409 | dead keys or AltGr | no; it applies to AltGr letters |

- Chained dead keys occur only in German Extended (E1, E2) and French BÉPO, not in a default Layout N7 needs.
- No key of these Layouts gives several characters.
- Every dead key of these Layouts has an entry for Space, usually its own accent. Czech ˙ gives "·".
- Present Layouts gain AltGr text too: ґ in Ukrainian, vowel points in Hebrew. The Hebrew Layouts and three Bulgarian ones have their own Caps Lock text.
- Windows ignores the row with a key's own Caps Lock text while AltGr is held, as CI showed for Czech and Hebrew. Many files have only zeros there.
- In each of the 203 Layout files present, `KbdLayerDescriptor` is `lea rax, [table]; ret`.

### Windows' documented behaviour

- A dead key followed by a character it does not combine with gives two characters, the accent and that character; Backspace, Enter, Esc and Tab give characters too ([Keyboard Input Overview](https://learn.microsoft.com/en-us/windows/win32/inputdev/about-keyboard-input#dead-character-messages), [Using Keyboard Input](https://learn.microsoft.com/en-us/windows/win32/inputdev/using-keyboard-input)). So Backspace after a waiting dead key removes the dead key and nothing else.
- `ToUnicodeEx` changes the keyboard state unless bit 2 of its flags is set, and dead keys are part of that state ([ToUnicodeEx](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-tounicodeex)). With the bit, a dead key is not remembered, so its combinations cannot be read.
- Windows treats Ctrl+Alt as AltGr where a Layout has it, and advises against Ctrl+Alt shortcuts ([Keyboard guidelines](https://learn.microsoft.com/en-us/windows/win32/uxguide/inter-keyboard#guidelines)).
- Text injected with `KEYEVENTF_UNICODE` arrives as `VK_PACKET`, and `TranslateMessage` posts exactly that character ([KEYBDINPUT](https://learn.microsoft.com/en-us/windows/win32/api/winuser/ns-winuser-keybdinput#remarks)). The documentation does not say what happens to a waiting dead key.
- The left Ctrl that Windows adds to AltGr has scan code 0x21D. Microsoft does not document this; [QEMU](https://lore.kernel.org/qemu-devel/20200520084316.22057-2-kraxel@redhat.com/) and [AppleWin](https://git.applefritter.com/Apple-2-Tools/AppleWin/src/commit/6ed354714e2ecdc1f3beb7e3b00794925c1ded85/HookFilter/HookFilter.cpp) rely on it.

## Goals / Non-Goals

**Goals:** the Words of N7's Languages get Renderings; the figures of the present sets and the Decision speed stay; when Navpaky cannot be sure what is on screen, it makes no Correction.

**Non-Goals:** chained dead keys; combining marks typed with AltGr; keys that give several characters combined with dead keys; Layouts of input methods.

## Decisions

### D1. What a Key Map holds
Each key: text without and with Shift, with AltGr and Shift+AltGr, whether each is a dead key, whether Caps Lock swaps Shift (separately for AltGr), and the Caps Lock texts where the swap does not describe them. Each dead key: its accent and a table from the next character to the result, Space included. Case follows from the next character, so Shift and Caps Lock need no extra entries. A chained entry is kept as "no Rendering".

New fields are left out of the JSON when empty. The JSON is only the form of the test fixtures; the app never writes a Key Map.

### D2. Reading dead keys from the Layout's file
Direct characters still come from `ToUnicodeEx` with the bit that leaves the keyboard state alone. Only when a Layout has a dead key does Navpaky read the Layout's file for the combinations (ADR 0006). It is read on the worker thread, once per Layout.

- The name comes from `Layout File` of the Layout's key under `HKLM\SYSTEM\CurrentControlSet\Control\Keyboard Layouts`. Only a bare file name is accepted, and only the system folder is used.
- The file is read as bytes, at most 1 MB. It is never loaded as a library, so none of its code runs, `DllMain` included. The table is found through the export `KbdLayerDescriptor`, whose first bytes must be `48 8D 05 <offset> C3`.
- Every offset and length is checked against the file, every list has a cap, and no step moves backwards, so a damaged file cannot crash or loop.
- The direct characters are read from the file too and compared with what `ToUnicodeEx` gave. Any difference rejects the file.
- Any surprise means "no dead-key data": Words with that Layout's dead keys stay without a Rendering, as now, and one `LayoutFileUnreadable` Incident names the cause by an enum value, without the Layout or any text.

Supported: 64-bit x64 files. Windows on Arm has Arm64 files with other code in that function; they are rejected as `UnsupportedMachine`, so dead keys stay uncorrected there and everything else works. 32-bit files are rejected the same way.

### D3. Rendering
Keys are read in order with at most one waiting dead key. The next key gives the combination, or the accent and its own character. When the next key is a dead key too and the two do not combine, Windows types both accents at once and lets neither wait, as CI checks for every pair. A Rendering reports the text of each Keystroke, so callers can tell which key typed which character.

At the end a dead key may still wait. In another Layout its accent is part of the Rendering, as if Space followed. In the current Layout the accent is not on screen yet, so the Word has no known text and nothing is replaced.

No Rendering: AltGr with a key that types nothing there, a combining or invisible mark typed with AltGr (Backspace may remove only the mark), a chained dead key, or a dead key without data.

### D4. The Word as keys
| Place | One key was one character | Now |
|---|---|---|
| Space after a waiting dead key | ended the Word | completes the accent and stays in the Word |
| Backspace | removed the last Keystroke | removes the Keystrokes of the last character: the waiting dead key alone, or both keys of a combination. If the last keys typed two characters, one of which stays, the rest of the Word is not kept |
| Word that ends while a dead key waits (gap, click, focus, caret key, shortcut) | — | the next Word is not kept, because its first letter may be combined |
| Enter, Tab while a dead key waits | — | end the Word without evaluation |
| Count of characters to erase | text elements of the text on screen | unchanged; that text now has combined characters |
| Letter case | the same Shift and Caps Lock per key | unchanged, with Caps Lock texts of their own |
| Edge trimming | letters of the Rendering | unchanged |
| Code inside a Word | same index in both texts | same Keystroke in both Renderings |
| Evidence between same-script Layouts | letters of both Renderings | unchanged |
| `KeyMap.Type` | one key per character | a list of keys: plain, Shift, AltGr, Shift+AltGr, then dead keys |
| Selection conversion | character by character | runs of keys between spaces, so `[a` can become "à" |
| Deferred Words, `EarlierWords`, Undo | text on screen | unchanged; they store that text |

A Word can now contain a Space in another Layout: "всіх привіт" typed in the Spanish Layout is one Word there. Its Rendering is scored word by word, and it counts as a word only when every part is one. It is corrected at the next Trigger Key that finds no dead key waiting.

### D5. The reverse case
A Word typed in English (US) has no AltGr Keystroke. Right Alt+letter there types nothing, arrives as Alt and ends the Word; there is nothing to correct. A Word typed with AltGr has no Rendering in English (US), so it is never corrected to it. Dead keys work both ways: `caf'e` in English (US) is "café" in Spanish, and "don´t" in Spanish is "don't" in English (US).

### D6. AltGr against shortcuts
- The engine knows the current Key Map. AltGr with a key that types nothing there, or with Space, Enter, Tab or Backspace, counts as Ctrl+Alt and ends the Word.
- Left Ctrl+left Alt+letter stays a shortcut, although it may type a letter: an application may use it either way.
- The left Ctrl with scan code 0x21D is not treated as Ctrl when right Alt is up. Without that scan code Navpaky works as before.
- The hook treats AltGr with a character key as typing, so the Trigger Key after "są" is held. A Trigger Key pressed while AltGr is down is not held.
- A custom Hotkey does not fire on AltGr with a key that types AltGr text in an installed Layout.

All of this is a few comparisons in `HoldGate` and `RawInputTranslator`; the callback allocates, locks, logs and waits for nothing.

### D7. Injection
Navpaky makes no replacement while it knows a dead key is waiting, so injected text cannot meet one. Keys pressed during a replacement are held and sent after it, dead keys included. What an application does with Backspace or injected text while a dead key waits can only be seen on a real desktop.

### D8. Accuracy tool
A Word whose Space completes a dead key is joined with the next one, as when typing. Russian - Mnemonic is measured with English. `--check` applies the 0.5% limit to each correctly typed stream of every set. CI runs it on the full corpus: on 500 sentences, 9 of 1,754 Georgian Words (0.51%) broke the limit by chance, against 0.35% of all.

### D9. Compatibility
Settings, word lists and statistics do not change. `incidents.jsonl` can hold the new type; the log reader of version 1.0.0 skips a line it does not know and keeps the others.

## Alternatives

- **`ToUnicodeEx` without the state bit**: gives combinations through a documented call, but changes the state the user's own dead key lives in. Rejected.
- **Loading the file with `LoadLibrary` and calling its function**: less parsing, but runs code of a third-party file. Rejected.
- **Unicode composition (accent + letter)**: needs no file, but is wrong where tables differ: ' + c is "ç" in US-International, and Russian - Mnemonic combines letters. Rejected.
- **Shipping tables for known Layouts**: safe, but misses custom Layouts and goes stale. Rejected.
- **Completing a waiting dead key with an injected Space, then correcting at once**: corrects one Word earlier, but relies on behaviour that differs between applications. Rejected for now.

## Risks / Trade-offs

- Undocumented details of the file → checked against `ToUnicodeEx`; any mismatch falls back to today's behaviour.
- A Word that ends in a waiting dead key is corrected one Word later, or not at all → accepted. When a Space completes the accent, the hook does not hold the Space after it, so that Word gets no automatic Correction; the Hotkey still corrects it.
- German, Polish and the other Layouts cannot be loaded on the development PC → tests that load them run in CI only; the file reader is tested everywhere.
