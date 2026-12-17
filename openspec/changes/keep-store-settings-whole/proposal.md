# Proposal

## Why

With "Keep my settings and word lists" the wizard copies the Store copy's `settings.json` and `words.json` straight to their final names. If that copy is cut short (the wizard is killed, the PC loses power), a partial file stays under the final name. A retry takes it for the user's own file and skips it. The user then removes the Store copy, which deletes the originals, and the data is lost (CodeRabbit finding on PR #96).

## What Changes

- The wizard writes each file under a temporary name beside the target and gives it the final name only once it is whole.
- A temporary file left by an interrupted copy doesn't stop a retry, which replaces it.
- Unchanged: a file that already exists under the final name is never overwritten and is named to the user.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `install-wizard`: "Keep the Store copy's settings" says that a file appears only whole, and covers an interrupted copy.

## Impact

- `src/Navpaky.Setup/Install/StoreSettingsKeep.cs` and its tests. No new dependencies, no new UI text.
