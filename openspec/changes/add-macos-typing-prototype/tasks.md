# Tasks

Starts after `add-engine-library` is merged. Every task with logic starts with its failing test.

## 1. Package

- [ ] 1.1 `macos/` package with the engine library as a C module, and `.github/workflows/macos.yml`. Verify: a Swift test creates an engine and reads its version on the runner.
- [ ] 1.2 `Codable` types for the messages used here. Verify: each JSON example of `docs/engine-library.md` for them is written and read the same.

## 2. Layouts

- [ ] 2.1 Key numbers with the ISO swap. Verify: a test per row of the table and for both keyboard types.
- [ ] 2.2 Key Map of an input source (D4). Verify: US, Russian, Ukrainian, Polish and Czech give the expected text with Shift, Option, Caps Lock and a dead key; an input method gives no keys.
- [ ] 2.3 List, watch and switch Layouts on the main thread. Verify: a switch to Russian and back is reported on the runner.

## 3. Keys

- [ ] 3.1 Permission checks and their messages (D2). Verify: tests for each missing permission with a stand-in for macOS; prompts by hand on a Mac.
- [ ] 3.2 Event tap with the queue, held keys and re-enabling (D3). Verify: posted keys arrive in order; a disabled tap comes back and sends `inputLost`; the callback's median is below 1 ms.
- [ ] 3.3 Focus, Password Fields and secure input (D6). Verify: no key of the secure field reaches the engine in the test window.

## 4. Correction

- [ ] 4.1 Replacement and marked events (D5). Verify: the text field holds the Correction, and no marked event reaches the engine.
- [ ] 4.2 The whole way from key to Layout Switch. Verify: the end-to-end test of D7, also with letters typed during the replacement.
- [ ] 4.3 Output without text. Verify: a test searches the whole output of 4.2 for the typed and corrected Word.

## 5. Report

- [ ] 5.1 `docs/manual-tests/add-macos-typing-prototype.md`: the real-Mac column of the proposal as steps. Verify: each row has a step.
- [ ] 5.2 `docs/research/macos-typing.md`: figures, permissions as observed, applications that ignore the posted text, and what the app must do differently. Verify: each open question of the design is answered or named as open.
- [ ] 5.3 `AGENTS.md` and the security table. Verify: both name `macos/`.
- [ ] 5.4 Security review in guidance mode. Verify: recorded in the PR body.
