# Proposal

## Why

The Protected Words and Learned Words can only be edited one at a time: there is no way to move them to another PC, keep a copy or find a word in a long list. The quick panel lacks four things users reach for: leaving the last Word alone once the Undo Window has passed, going straight to one Layout of several, seeing what Navpaky did this week, and a Pause longer than three hours. The owner put both into 1.1.0 (roadmap N3).

## What Changes

- Settings → Apps and words can search both word lists, save them to a file the user picks, and add the words of such a file. An import only ever adds: a bad or partial file changes nothing, and the result is told in counts (added, already there, not valid, no room).
- A long word list shows its first 100 words and says how many more there are, so a large import doesn't freeze Settings.
- The quick panel offers "Never correct the last word I typed". The Word becomes a Protected Word, the panel then names it, and one click takes it back.
- The quick panel shows every installed Layout, and a click switches the app the user typed in to it.
- The quick panel's statistics strip gains the Corrections of the last 7 days and the time they saved, labelled as an estimate.
- Pause gains "1 day" (24 hours) in the quick panel and the tray menu. A Pause with more than 3 hours left shows when it ends, and the quick panel has a Resume button during every Pause.
- The quick panel never grows taller than the screen: it scrolls instead.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `word-learning`: search, export and import of the word lists; protecting the last Word on request.
- `tray-and-settings`: the Pause presets, how the end of a Pause is shown, and the quick panel's Layouts, last Word, statistics strip, Resume and height.
- `auto-correction`: a Pause of one day and what a restart or sign-out does to it.
- `statistics-and-diagnostics`: how the time saved is estimated.
- `keyboard-capture`: how long the last Word is remembered and what makes Navpaky forget it.
- `layout-management`: switching the window the user typed in to a chosen Layout.

## Impact

- `Navpaky.Core`: the engine (last Word, import), word lists, a word-list file reader and writer, the time estimate.
- `Navpaky.Win32`: `InputWorker` requests and events, names of Layouts.
- `Navpaky.App`: quick panel, tray menu, Apps and words page, `Strings.*.resx` in 13 languages.
- `docs/`: user guide, privacy, architecture, experience, by-hand checks.
- No new dependency, network call or telemetry field. `settings.json` and `words.json` keep their format; version 1.0.0 reads both, a one-day Pause included.
