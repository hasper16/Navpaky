# Proposal

## Why

Navpaky already sees each finished Word and holds the word lists of 22 Languages, but it leaves a mistyped Word such as "wrold" as it is. The owner put typo correction into 1.1.0 (roadmap N8) and on 2026-12-25 accepted the eight suggestions of the study that measured it: which kinds are safe with today's word lists, and under which limits.

## What Changes

- Navpaky can correct a typo in a Word without a Layout Switch, in three kinds, each with its own switch in Settings → Correction, all off by default:
  - swapped neighbouring letters, in Ukrainian, English and 18 further Languages;
  - a neighbouring key, in Ukrainian and English, marked experimental;
  - "е" for "и" or the reverse, in Ukrainian, marked experimental.
- It happens only on Space or Tab, only for a lower-case Word that no active Language knows, only after a common word, and only when one word clearly fits. Otherwise the Word stays as typed.
- It follows Auto Correction: off, paused, in an Excluded App or after the user's own Layout Switch there is none. A wrong-layout Decision always comes first.
- Ctrl+Z and the Hotkey bring the typed text back and make it a Protected Word. No Layout changes either way, and no Learned Word is lost.
- Statistics count Typo Corrections apart; the opt-in word-analysis log shows them.
- CI measures each kind and Language against fixed limits.
- Not in this change: the missing space between Words. It needs a dictionary that knows compounds and prefixed verbs, so it moves to "After 1.1.0" in the roadmap. Hebrew and Georgian get no typo correction, because their mistakes are over the limit.

## Capabilities

### New Capabilities

- `typo-correction`: which typos are corrected, when, in which Languages, and how well it must work.

### Modified Capabilities

- `auto-correction`: which rules of Auto Correction cover Typo Corrections.
- `keyboard-capture`: the yes/no flag about the Word before.
- `text-replacement`, `manual-correction`: an Undo that switches no Layout.
- `word-learning`: what the Undo of a Typo Correction teaches.
- `statistics-and-diagnostics`: a counter of its own, the log entry, the sum of Corrections.
- `tray-and-settings`: the three switches and what they say.

## Impact

- `Navpaky.Core`: a new pure class for typos, the engine, three settings, one counter, one field of the log entry.
- `Navpaky.Win32`: the format of the word-analysis log.
- `Navpaky.App`: the Correction section, the statistics window, `Strings.*.resx` in 13 languages.
- `tools/Navpaky.Accuracy`, `tools/Navpaky.DesktopChecks`, `data/accuracy` (a fixed sample of the repository's own English prose), CI.
- Documents: user guide, privacy, accuracy, glossary, Store text, roadmap, checks by hand.
- No new dependency, download at run time, file or network call. The settings gain three on/off values under new names, which version 1.0.0 skips.
