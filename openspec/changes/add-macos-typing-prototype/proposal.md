# Proposal

## Why

The macOS app stands on three things that only the system can give: reading keys, retyping a Word in another app, and switching the Layout. Apple documents them thinly, and the first two need a permission that macOS 27.3 has just renamed and given more guidance (design, D2). A small Swift program shows whether they work together, and how fast, before an app is designed around them.

## What Changes

- A Swift package under `macos/` with a small app, a prototype: one window with the state of each permission, a text field to try it in, and the results. No menu bar item, settings, updates or installer.
- It reads keys with an event tap, sends them to the engine library of `add-engine-library`, erases and retypes the Word the engine corrects, and switches the Layout with Text Input Sources.
- It builds each Layout's Key Map from macOS and translates macOS key numbers with the table of `docs/engine-library.md`.
- It names a missing permission as the running macOS version calls it, says what that stops, and asks only when the user starts the step that needs it. Without permissions it still runs the checks that need none.
- It gives the keyboard back when it hangs or ends while it holds a key.
- It keeps nothing while macOS protects the keyboard for a password, or while the focused control is or may be a Password Field.
- CI builds it, tests it against a text field of its own, and offers it as a ready app that starts from any folder without administrator rights.
- A report, `docs/research/macos-typing.md`, with what works, what it costs and what stays open. The next change, the macOS app, is proposed from it.

The Windows app, `Navpaky.Core` and the engine library are not changed.

## Capabilities

### New Capabilities

- `macos-typing`: reading keys, replacing a Word and switching the Layout on macOS, and the permissions for them.

### Modified Capabilities

None.

## Impact

- New: `macos/`, `.github/workflows/macos.yml`, `docs/research/macos-typing.md`, `docs/manual-tests/add-macos-typing-prototype.md`, a section in `docs/manual-tests/deferred-by-hand.md`.
- Needs `add-engine-library`: in this branch before the first code, and in `main` before this change is merged (the owner's decision of 2027-01-02, design). It also brings the rules for Swift and Rust in `AGENTS.md`, the terms in `GLOSSARY.md` and the security table of `docs/agents/orchestration.md` (design D8). No third-party Swift package, no Apple Developer account.
- macOS 15 or later (decided by the orchestrator on 2027-01-02). The queue of the event tap uses Swift's `Synchronization`, which Apple offers from macOS 15, and .NET 11 [supports](https://github.com/dotnet/core/blob/main/release-notes/11.0/supported-os.json) macOS 15, 26 and 27. The minimum for the later app is decided by the owner with its proposal.

## What can be proven where

A probe on GitHub's `macos-latest` runner (macOS 26.7, 2027-01-01) found that programs there already hold the permissions for Accessibility, listening and posting. Both kinds of event tap saw posted keys, US and Russian could be enabled and selected, and `UCKeyTranslate` read both. GitHub offers macOS 15 and 26, and no macOS 27 yet.

The owner has one Mac, for checks only: a company machine with restricted rights, with an M3 Pro and macOS 27.3. What the company restricts is not known yet. Nothing is built there; it gets the arm64 app from CI. It is the only machine at hand with the permission of 27.3, and it can show its name and its missing state.

| | CI runner | Company Mac (M3 Pro, macOS 27.3), no permission granted | A Mac where the permissions can be granted |
|---|---|---|---|
| The engine library in a Swift app | yes | yes | yes |
| An app that is not notarized can be opened | no: nothing is quarantined there | yes, also when the answer is no | yes |
| Key table, Key Maps, Layout list and switch | Apple's Layouts | the user's own Layouts | also an ISO keyboard and third-party Layouts |
| The keyboard survives a killed or hung program | yes, with posted keys | no | yes, with physical keys |
| Names and states of the permissions | macOS 15 and 26, all granted | macOS 27.3, all missing | prompts, granting, refusing, revoking |
| Typing is untouched without permissions | no | yes | yes |
| A posted Word is corrected in our own field | yes | no | yes |
| Our own events are told apart from the user's | yes | no | yes |
| Physical keys, held keys, key repeat | no: CI can only post events | no | yes |
| Safari, Chrome, Electron apps, Terminal, Office | no | no | yes |
| Password Fields of other apps | our own field only | no | yes |
| Delay a typist feels, sleep and wake, fast user switching | no | no | yes |
| macOS 27.3 and its new permission | not until GitHub offers it | the name and the missing state; not granting, nor what works after it | if it runs that version |

Apple's documents suggest that the company Mac will not get past the middle column (design, Permissions). The rest is then recorded as **not done**, never as passed, and never worked around.

### If the company Mac is unusable

Any of these gives the missing evidence; the owner chooses. Until one does, the report stays open and the macOS app (M2) is not started.

1. The company's administrator allows the app and its permission on that Mac, if policy permits. The owner asks; the project does not.
2. Another Mac with a user who is its administrator: borrowed, or a used one. It should run macOS 27.3 or later.
3. A rented Mac in the cloud with administrator rights. It shows prompts, other apps and macOS 27.3, but no physical keyboard. It costs money and needs an account, so only the owner can order it.
4. A volunteer with a Mac who follows the by-hand checks and reports results without text.
