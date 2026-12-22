# Design

## Context

- Opening the quick panel is a mouse click and a focus change. The engine clears the current Word, `_recent` and `_lastCorrection` on both, so nothing of what was typed is left when the panel is open.
- The worker thread owns the engine and the word lists. The UI sends requests through queues and thread messages, and follows worker events through `Dispatcher.BeginInvoke`.
- `WordList.Add` on a full list drops the least recently used automatic entry, and `WordListsJson.Parse` fails the whole file on one bad entry. Both are right for `words.json` and wrong for an import.
- `PausedUntil` is a point in time in `settings.json`, so it already survives a restart and a sign-out. The chosen preset (`ChosenPause`) lives in memory only.
- The panel sizes itself to its content and has no limit; Settings shows every word as a chip in a panel that isn't virtualised.

## Goals / Non-Goals

**Goals:** the behavior in the specs; typed text stays in the engine until the user acts; files stay readable by 1.0.0.

**Non-Goals:** what a repeated Hotkey does (N4); more typing languages (N5); replacing lists on import; merging `lastUsed`; week figures in the Statistics section; a tray menu item for Layouts or the last Word.

## Decisions

### D1. The engine keeps one last Word, apart from the Hotkey's memory

`Engine._lastWord` is a `(string Text, TimeSpan Time)` that only this feature reads. `_recent` and `_lastCorrection` keep their rules, so the Hotkey and Undo behave as before. It is captured where a Word ends (ending key, typing gap, click, focus change or loss, Layout switch after a gap, Hotkey), rendered in the Layout it was typed in, before the Word is cleared.

- An empty Word that ends changes nothing, so Tab and Space in the panel keep the last Word.
- A Word that ends but can't be rendered (lost keys, Layout switched inside) sets it to `null`; an older Word is never offered in its place.
- It is dropped on a Password Field or elevated focus, on `InputLost`, on a key typed with unknown or unconfirmed focus, and after 2 minutes. `FocusLost` alone keeps it: focus is often unknown for a moment while the taskbar takes it, and any character typed meanwhile drops it.
- Expiry needs a clock, and the engine only has events: while there is a last Word, the worker's poll (at most every 250 ms) sends `TimePassed`. The request itself is checked against the same limit.

Alternative: keep `_recent` across clicks. Rejected: it would change what the Hotkey corrects.

### D2. The panel learns the Word only after the user asks

`Engine.OffersLastWord` is a flag: there is a last Word, it has a letter and isn't protected yet. The worker raises `LastWordOffered(bool)` when it changes. The button sends `LeaveLastWordAlone` without text; the engine adds a Protected Word with source `User` and returns `LastWordLeftAlone(Text)`, whose text form shows only a length. The panel then names the Word, because a wrong one must be easy to notice, and "Take back" sends the existing `WordListEdited.Unprotect`. The named Word is dropped when the panel closes.

Alternative: show the Word on the button. Rejected: the last typed Word would be on screen every time the panel opens, for instance while the screen is shared.

With no last Word the button stays in place, disabled, with "There is no recent word." above it: a control that comes and goes would move the others.

### D3. Direct choice of a Layout

`InputWorker.SwitchWindowLayout(window, layout)` posts `WM_INPUTLANGCHANGEREQUEST` to the window the user typed in, as the existing "next Layout" does, after checking on the worker that the Layout is still installed. It then raises the existing `WindowLayoutShown`: with the chosen Layout once Windows has queued the request, otherwise with the window's real one. An app can still ignore a queued request; as with "next Layout", the panel then shows the chosen Layout until the user returns to the app, when its Layout is read again.

The chips use the Language's own name (`CultureInfo.NativeName` of the neutral culture). When two installed Layouts share a Language, both add the culture's region and the registry's `Layout Text`, such as "English (United States) – United States-Dvorak". `Layout Text` is documented, always present for Windows' own Layouts, and read when the panel opens. It isn't localised; `Layout Display Name` is, but needs `SHLoadIndirectString`, for a case few users have. The section is hidden with fewer than two Layouts.

### D4. Seven days, not a calendar week

The strip's second row shows the last 7 days including today: `StatsTotals.Of(document, today, 7)`, from the same counters as the Statistics window. It counts back in days as that window does with its 30, so no rule for the first day of the week is needed. It is labelled "corrected in 7 days".

### D5. Time saved is 5 seconds per kept Correction

`StatsTotals.EstimatedTimeSaved` = 5 s × max(0, Corrections − Undos) of the same days. The 5 seconds stand for noticing the wrong Layout, deleting about six characters, switching and typing them again. It is an assumption, not a measurement, so the label says "estimate", the value starts with "≈", and the tooltip explains the formula. Nothing is stored or sent. Values show as seconds below a minute, then whole minutes, then hours and minutes.

### D6. A day is 24 hours, stored as the end time

`PausePreset.OneDay` sets `PausedUntil` to now + 24 hours. Nothing new is stored, and 1.0.0 honours the value. A restart, a sign-out, an update or a powered-off PC doesn't change the end.

The segments follow their checked state, not a click: a screen reader turns a `ToggleButton` over through UI Automation, which raises no `Click`, so until now it could not choose a Sensitivity or a Pause in the panel.

With more than 3 hours left, the tooltip and the panel show the end as local date and time (`CultureInfo.CurrentCulture`, short formats); otherwise minutes, as now. The panel shows Resume during every pause, since after a restart no preset chip is active.

Alternative: until the next morning. Rejected: the task and the menu's other presets speak of a length.

### D7. Import is a separate, strict reader

`WordListFile.Read(Stream)` (Core, any thread) reads at most 16 MiB + 1 byte, whatever length the file claims, and parses with `JsonDocument` at a small `MaxDepth`. It returns `null` for a file refused as a whole, or the valid entries and the count of rejected ones. Limits: 20,000 entries, because two full lists hold that many, and 16 MiB, because 20,000 words of 100 characters escaped as `\uXXXX` take under 15 MB. A test round-trips the largest export.

Each entry must have a string word of 1–100 characters without white space, control, format, surrogate, private-use or unassigned characters, with a non-empty `WordLists.Key`; a known `source` (absent counts as `user`); and for a Learned Word a known `language`. Numbers in place of names are rejected, since the enum converter would accept undefined values.

`words.json` keeps its lenient parser: it is Navpaky's own file.

### D8. The engine merges and never drops

`WordListsImported` carries the entries to the worker as one event, so held keys wait for one merge and one snapshot. `WordLists.Import` adds an entry only when it is new and the list has room; it bypasses `Add`, which would drop automatic entries. It returns the counts added, already there and without room, which come back as the `WordListsMerged` action and a worker event. `LastUsed` of added entries is the import time; the file's value is ignored, because a future time would keep an entry for ever.

After the merge the UI has `WordListsSaver.Flush` run off the UI thread and says so if saving failed.

Alternative: "replace my lists". Rejected: it loses data, and removing words is already possible.

### D9. Export writes the `words.json` format

`WordListFile.Write` reuses `WordListsJson.Write` with `LastUsed` set to the export time, so the file doesn't tell when a word was used. A new format would need a second parser and couldn't be read by 1.0.0. The file is written under a unique temporary name next to it and then moved over it: `JsonFile.WriteAtomically` uses `<name>.tmp`, which in the user's own folder could be a file of theirs. The temporary file is removed after a failure. The dialog is the only way a path gets in; no file name or path is logged.

When `words.json` was unreadable at start, the session doesn't save lists; import and export then only show why they are unavailable. The same holds when the keyboard hooks could not be installed: no worker runs, so nothing would merge an import.

### D10. Search and a cap of 100 chips

`WordsViewModel` filters its last snapshot on the UI thread by `Contains` on the normalised query and shows the first 100 words per list in alphabetical order, as now, with "{n} more" as a plural text. The filter stays when the worker sends a new snapshot. Virtualising a wrapping panel would need a custom panel.

### D11. The panel fits the screen

The content sits in a `ScrollViewer`; `MaxHeight` is the work area of the monitor under the pointer, and the panel is placed again when its height changes. Its top never goes above the work area.

### D12. Results are separate counted parts

"Added: {0}. Already on the lists: {1}. Not valid: {2}. No room: {3}." needs no plural agreement in 13 languages. Parts of zero other than "Added" are left out. The status is a live region (`AutomationProperties.LiveSetting`), as in the export window.

## Risks / Trade-offs

- [A typed Word stays in memory up to 2 minutes after a click] → one Word, never in a Password Field, purged by the poll, no text in events or logs; described in `docs/privacy.md`.
- [The last Word isn't the one the user means] → the panel names it and offers to take it back.
- [An exported file is plain text] → said next to the button and in the user guide.
- [The estimate is taken as a measurement] → "estimate", "≈" and the tooltip.
- [`WM_INPUTLANGCHANGEREQUEST` is ignored by some apps] → the real Layout is read when the user returns to the app; until then the panel shows the chosen one.
- [1.0.0 shows a one-day pause as up to 1440 minutes] → correct, only less readable.
