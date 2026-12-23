# Proposal

## Why

When several Words in a row were typed in the wrong Layout and Auto Correction left them alone, the Hotkey can fix only the last one: a second press undoes it. The user has to move the caret or select the rest. The owner put this into 1.1.0 (roadmap N4) as a choice, because the second press as an Undo is what users of 1.0.0 know.

## What Changes

- Settings → Hotkey gains "When I press the Hotkey again" with two choices: "Undo the correction" (today's behavior, the default) and "Fix the previous word".
- With "Fix the previous word", a press after a Manual Correction corrects the Word typed before the one just corrected, and each further press goes one Word further back. Words already corrected, undone or protected are passed over.
- Text after the corrected Word, spaces included, stays exactly as it was, and so does the Layout the user goes on typing in. Navpaky goes back only when it has read the text and it is what it expects; otherwise it changes nothing.
- After an Auto Correction the Hotkey still undoes it, and Ctrl+Z undoes the latest step in both modes.
- While that choice is on, the engine keeps up to 10 Words of the text right before the caret, in memory only and for at most 10 seconds after the last key or press.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `manual-correction`: what a repeated Hotkey press does.
- `text-replacement`: replacing a Word that has text after it.
- `keyboard-capture`: which earlier Words are remembered, and when they are forgotten.
- `word-learning`: Protected Words when the Hotkey goes back.
- `tray-and-settings`: the new choice.

## Impact

- `Navpaky.Core`: engine, a new internal class for the text before the caret, one setting, one flag on `ReplaceText`.
- `Navpaky.Win32`: `TextReplacer` / `VerifiedReplacement` honor the flag; the worker's poll also expires the earlier Words.
- `Navpaky.App`: Hotkey section, `Strings.*.resx` in 13 languages.
- `docs/`: user guide, privacy, architecture, glossary, roadmap, by-hand checks.
- No new dependency, network call, log or telemetry field. `settings.json` gains one on/off value under a new name, which version 1.0.0 skips.
