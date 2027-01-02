# Tasks

The owner accepted this specification on 2027-01-01. On 2027-01-02 the owner allowed the code to start before 1.1.0 is released, on this branch and checked only on GitHub, so `add-engine-library` ([hasper16/Navpaky#140](https://github.com/hasper16/Navpaky/pull/140)) is merged into this branch. It is merged into `main` before this change is. Every task with logic starts with its failing test.

## 1. Package

- [ ] 1.1 `macos/` package with the engine library as a C module, and `.github/workflows/macos.yml`. Verify: a Swift test creates an engine and reads its version on the runner; format check, warnings as errors and CodeQL run, and a wrong format fails the job.
- [ ] 1.2 The rules for Swift come with `add-engine-library` (D8); nothing is written here. Verify: `AGENTS.md` and the security table name `macos/`, before 1.1 on this branch (done on 2027-01-02) and again on `main` after that change is merged.
- [x] 1.3 Types for the messages used here, `Encodable` for what the library reads and `Decodable` for what it writes. Verify: each JSON example of `docs/engine-library.md` for them is written or read the same.

## 2. Layouts

- [x] 2.1 Key numbers with the ISO swap. Verify: a test per row of the table and for both keyboard types.
- [x] 2.2 Key Map of an input source (D4). Verify: US, Russian, Ukrainian, Polish and Czech give the expected text with Shift, Option, Caps Lock and a dead key; an input method gives no keys.
- [x] 2.3 List, watch and switch Layouts on the main thread. Verify: a switch to Russian and back is reported on the runner.

## 3. Keys

- [ ] 3.1 Permission states and their names per macOS version (D2). Verify: tests for each missing permission and for 26, 27.2 and 27.3 with a stand-in for macOS; the name and the missing state on 27.3 in by-hand part A, prompts in part B.
- [x] 3.2 Event tap with the queue, held keys and re-enabling (D3). Verify: posted keys arrive in order; a disabled tap comes back and sends `inputLost`; the callback's median is below 1 ms; a withdrawn permission removes the tap (stand-in).
- [x] 3.3 Focus, Password Fields and secure input (D6). Verify: no key of the secure field reaches the engine in the test window.
- [x] 3.4 The keyboard survives the program (D3a). Verify: while the program holds a key, a second process kills it, stops it (`SIGSTOP`), or its worker is blocked; a key posted after 0.5 and after 5 seconds reaches the text field, and the test fails without the watchdog.

## 4. Correction

- [x] 4.1 Replacement and marked events (D5). Verify: the text field holds the Correction, and no marked event reaches the engine.
- [x] 4.2 The whole way from key to Layout Switch. Verify: the end-to-end test of D7, also with letters typed during the replacement.
- [x] 4.3 Output without text. Verify: a test searches the whole output of 4.2 for the typed and corrected Word.

## 5. App for the checks

- [x] 5.1 Window with permission states, Layout list and switch, a text field and the results without text. Verify: a test that the steps without permissions run when all are missing.
- [x] 5.2 Signed ad hoc, one archive per processor as a workflow artifact (D2a). Verify: the job unpacks it into a user folder, checks the signature and the minimum macOS version in `Info.plist`, and starts it, the x64 one under Rosetta.

## 6. Report

- [x] 6.1 `docs/manual-tests/add-macos-typing-prototype.md` with parts A and B, and a section in `deferred-by-hand.md`. Verify: each row of the proposal's table that CI cannot prove has a step, the build is named (arm64 for part A), and "not done" is a possible result.
- [ ] 6.2 `docs/research/macos-typing.md`: figures, permissions as observed per version, applications that ignore the posted text, and what the app must do differently. Verify: each assumption of the design is proven, refuted or named as open.
- [ ] 6.3 `/ponytail-review branch` and the security review in guidance mode. Verify: recorded in the PR body.
