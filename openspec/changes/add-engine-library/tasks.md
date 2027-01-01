# Tasks

Every task with logic starts with its failing test. Commit per group.

## 1. Decision

- [x] 1.1 ADR 0007 on the stack; the roadmap row `study-macos-and-linux` becomes the macOS and Linux changes in order. Verify: both name this change, and no other document still calls the stack open.

## 2. Project and messages

- [x] 2.1 `src/Navpaky.EngineLibrary` and its test project in `Navpaky.slnx` (D1). Verify: the Debug and Release builds of the solution have no warnings, and restoring the solution fetches no AOT compiler.
- [x] 2.2 Event messages: one per event of Core, strict reading, the type anywhere in the object (D2, D6, D8, D9). Verify: a test per message, per kind of invalid input and per setting; a test that finds every `InputEvent` of Core mapped.
- [x] 2.3 Layout numbers (D7). Verify: tests for two Layouts of one Language, a Layout without a Language, one that returns, and every Language against the bundled index.
- [x] 2.4 Answers: actions, state, `erase`, word lists (D10). Verify: a test per action; a test that finds every `EngineAction` mapped or named as left out; a letter with a combining mark counts as one.

## 3. Engines and exports

- [x] 3.1 Table of engines, statuses, busy flag (D3–D5). Verify: tests for each status, a call during a call, use after destroy, and a failure inside the engine.
- [x] 3.2 Same answers as an engine fed directly: Correction, Undo, Deferred Words, AltGr and dead keys, word lists. Verify: tests that compare both.
- [x] 3.3 Exports and the header `navpaky_engine.h`. Verify: the library publishes for win-x64 without warnings, and the smoke program of 4.1 links against the header.

## 4. Other systems

- [x] 4.1 `tests/engine-library-smoke/main.c`: a Correction, each status that one thread can cause, 1,000 Words with the limits of the spec. Verify: it passes on Windows, and fails when a limit or an expected text is changed.
- [x] 4.2 `.github/workflows/engine-library.yml` (D11). Verify: every job passes, and its log shows the smoke figures.
- [x] 4.3 `Navpaky.Core.Tests` on Linux and macOS, also with invariant globalization. Verify: the jobs pass; each test left out there says why.

## 5. Documents

- [x] 5.1 `docs/engine-library.md`: messages, rules, key table, how to build. Verify: each message in it is read by a test, and the macOS key numbers match Apple's header on the macOS runner.
- [x] 5.2 `AGENTS.md`, `openspec/config.yaml`, `docs/development.md`, `docs/architecture.md` and the security table of `docs/agents/orchestration.md`. Verify: each names the new project, and nothing says that Navpaky is for Windows only where that is no longer true.
- [x] 5.3 Security review in guidance mode. Verify: recorded in the PR body.
- [x] 5.4 Rules for Swift and Rust in `AGENTS.md`, the terms in `GLOSSARY.md`, and one change at a time per system in `AGENTS.md` and `docs/agents/orchestration.md`, as the owner approved them on 2027-01-01. Verify: the diff of the three files against `main` is the approved text, and no C# rule changed.
