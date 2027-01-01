# Proposal

## Why

The desktop-check sets were run on main (3530f7a) before the 1.1.0 release. Two of them did not pass, and part of the reason is the tool, not Navpaky:

- `text-replacement` undoes "ghbdtn" in the middle of the run. Since `add-word-learning` one Undo makes that Word a Protected Word, so every later line that types it finds nothing corrected.
- Some lines pass although the thing they are about never happened. Three "Ctrl+Z that is no Undo" lines passed with no Correction before the Ctrl+Z.
- Three sets start the real app and leave its data files changed: Incidents of forced failures in `incidents.jsonl`, the tool's Words in `stats.json`. The app also deletes the word-analysis log when it starts with that log off, and the tool starts it with default settings.
- The VS Code line fails because a key was not confirmed, and the output does not say why. The same is possible in every line that types a Word: at 499ee1d two lines of `auto-correction` failed without a printed cause.

## What Changes

- `text-replacement` and `manual-correction` do their Undo last.
- A line passes only when the thing it is about happened in that run. The lines found by reading every set are listed in design D2.
- The sets that start the app save every file in its data folders first and put them back at the end, once the app has exited. The copy is on disk, so a run that is killed half-way can be undone with the new command `restore-data`, or the copy dropped with `discard-data`.
- For each Word of the VS Code line the tool prints how many keys were not confirmed, by cause, and the slowest Password Field check in ms. The lines that type a Word in `auto-correction`, `manual-correction` and `typo-correction` print the same.
- A Word that an unconfirmed key dropped is typed again, a bounded number of times, and only then; the VS Code line follows the same rule.
- `auto-correction` types one Word before line 2.1 without judging it.
- The documents of the sets say what the tool does now, and `docs/roadmap.md` gets row N9.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

None. The change touches the checks only, so it declares `skip_specs`. No product fix joins it: compared on the same day, 1.0.0 and 1.1.0 corrected the same Words.

## Impact

- `tools/Navpaky.DesktopChecks`, `tests/Navpaky.DesktopChecks.Tests` and documents. Nothing under `src/`.
- While a set that starts the app runs, copies of Navpaky's data files, which can hold typed Words, lie in the user's temp folder with the originals' access rights. They are deleted at the end; after a killed run they stay until `restore-data` or `discard-data`.
- No new dependency and no network call.
