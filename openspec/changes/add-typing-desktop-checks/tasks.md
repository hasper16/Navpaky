# Tasks

## 1. Layouts for the session (design D1)

- [x] 1.1 Failing tests first in `LayoutRecordTests.cs`: a record reads back, a line cut short names no Layout, a Layout loaded twice is named once. Then `LayoutRecord`. Verify: the tests pass
- [x] 1.2 `SessionLayouts` with the guard, and CI-only tests: the worker sees each Layout and its end, another process's window takes it, the guard cleans up after a killed run, the registry stays. Verify: the tests pass on CI and are skipped elsewhere

## 2. Choosing Words (design D2)

- [x] 2.1 Failing tests first in `RehearsalTests.cs`: the three texts of the user guide, Undo, an Auto Correction and its Hotkey, a Word with a dead key and back. Then `Rehearsal`. Verify: the tests pass
- [x] 2.2 Failing tests first in `WordFinderTests.cs`: for each of the 19 Languages a Word in both directions, Armenian with a first letter on the number row, Polish with AltGr, the rare Ukrainian word, none twice. Then `KeyFinder` and `WordFinder`. Verify: the tests pass on the fixtures

## 3. Sets (design D3 to D6)

- [x] 3.1 Failing tests first in `OutcomeTests.cs` for the rule when a line is tried again. Then `Outcome`, the key input by scan code and the shared helpers. Verify: the tests pass, and each fails when its rule is broken
- [x] 3.2 `earlier-words`. Verify: Debug and Release builds pass; the run is the orchestrator's
- [x] 3.3 `altgr-and-dead-keys`. Verify: as in 3.2
- [x] 3.4 `typing-languages` and `restore-layouts`. Verify: as in 3.2

- [x] 3.5 After the first run, failing tests first: a Word typed at once may be dropped, the Ukrainian Layout of the PC is found, a text that differs says where and how, and a Word Navpaky did not evaluate does not pass. Verify: the tests pass, and those of the two rules fail when the rule is broken
- [x] 3.6 Keep every folder of the separate VS Code in the test folder, in `text-replacement` too, with a line that fails when the shared storage was written. Verify: a unit test on the arguments; the line itself on the desktop (5.2)
- [x] 3.7 After the second run, failing tests first in `LineTryTests.cs`: a line whose move came too late is played again, three tries at most, and no other result is; the summary counts late tries; every line has Words for three tries. Verify: the tests pass, and those of the rule fail when it is broken

## 4. Documents

- [x] 4.1 A page for the three sets; each item of the four sections of `deferred-by-hand.md` says which set covers it or why it stays by hand. Verify: no item is left without one of the two
- [x] 4.2 The typing-speed sentence in `add-auto-correction.md` and row N10 in `docs/roadmap.md`. Verify: N10 follows N9

## 5. Verification

- [x] 5.1 Release build, and the test projects that open no window and load no Layout locally (Core, DesktopChecks, Accuracy, ProfileBuilder, ReleaseSigning); CI runs all of them. Verify: both pass at the head commit
- [ ] 5.2 The orchestrator runs the three sets, and `text-replacement` as its VS Code start changed, on the pinned head. Verify: the results are in `docs/manual-tests/`
