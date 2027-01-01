# Proposal

## Why

The macOS app stands on three things that only the system can give: reading keys, retyping a Word in another app, and switching the Layout. Apple documents them thinly, and each needs a permission the user grants by hand. A small Swift program shows whether they work together, and how fast, before an app is designed around them.

## What Changes

- A Swift package under `macos/` with a command-line program, `navpaky-typing`. It is a prototype: no menu bar, settings, packaging or signing.
- It reads keys with an event tap, sends them to the engine library of `add-engine-library`, erases and retypes the Word the engine corrects, and switches the Layout with Text Input Sources.
- It builds each Layout's Key Map from macOS and translates macOS key numbers with the table of `docs/engine-library.md`.
- It says which permission is missing and what that stops, and asks for it only when the user starts the step that needs it.
- It keeps nothing while macOS protects the keyboard for a password, or while the focused control is or may be a Password Field.
- CI runs it on GitHub's macOS runner against a text field of its own.
- A report, `docs/research/macos-typing.md`, with what works, what it costs and what stays open. The next change, the macOS app, is proposed from it.

The Windows app, `Navpaky.Core` and the engine library are not changed.

## Capabilities

### New Capabilities

- `macos-typing`: reading keys, replacing a Word and switching the Layout on macOS, and the permissions for them.

### Modified Capabilities

None.

## Impact

- New: `macos/`, `.github/workflows/macos.yml`, `docs/research/macos-typing.md`. Changed: the security table in `docs/agents/orchestration.md` (`macos/**` reads and injects keys), `AGENTS.md` (Swift style and tests).
- Needs `add-engine-library` merged. No third-party Swift package.
- macOS 14 or later, which .NET 11 needs.
- No Apple Developer account. On a developer's own Mac the program runs under the permissions of the terminal that started it.

## What CI can prove and what needs a real Mac

A probe on GitHub's `macos-latest` runner (macOS 26.7, 2027-01-01) found that programs there already hold the permissions for Accessibility, listening and posting. Both kinds of event tap saw posted keys, US and Russian could be enabled and selected, and `UCKeyTranslate` read both.

| | CI | Real Mac |
|---|---|---|
| The library works in a Swift program | yes | |
| Key Maps, key table, Layout list and switch | yes, with Apple's Layouts | third-party Layouts, a physical ISO keyboard |
| A posted Word is corrected in our own text field | yes | |
| Our own events are told apart from the user's | yes | |
| Physical key presses, held keys, key repeat | no: CI can only post events | yes |
| Permission prompts, refusal, revoking while running | no: all are granted already | yes |
| Safari, Chrome, Electron apps, Terminal, Microsoft Office | no | yes |
| Secure input and password fields of other apps | our own field only | yes |
| Delay a typist feels, sleep and wake, fast user switching | no | yes |
| Input methods such as Japanese | selecting them | typing with them |
| Current macOS 27 | only if GitHub offers a runner | yes |

Without a Mac, the change can finish the CI column and its report stays open on the other one. **Question for the owner: is there a Mac to test on, and with which macOS version?** A virtual Mac in the cloud can show the prompts, but not a physical keyboard.
