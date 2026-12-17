# Design

## Context

`StoreSettingsKeep.Copy` runs on the wizard's UI thread when the user leaves the Store-copy window. It handles two small JSON files, and its caller already turns an I/O error into "settings not kept". No Win32 or UIA API is called.

## Decisions

### D1. Write `<name>.tmp`, flush, then rename without overwriting

The copy goes to `<name>.tmp` in the target folder, is flushed to disk, and is then moved to the final name. The folder is the same, so the move is a rename and the final name never holds part of a file. The flush comes first so that a power loss can't leave an empty file under the final name. The move doesn't overwrite, so a file that appears meanwhile survives and the copy fails as any I/O error does.

`JsonFile.WriteAtomically` in `Navpaky.Core` isn't reused: it replaces an existing target, which this requirement forbids, and it is internal to Core.

### D2. A leftover temporary file is replaced, not cleaned up

The name is fixed, so a retry overwrites the leftover. It is also the name Navpaky's own stores use for the same files, so a later install's first save replaces it too. "Welcome back" looks only at the final names.
