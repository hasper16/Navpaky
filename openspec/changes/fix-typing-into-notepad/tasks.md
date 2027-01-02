# Tasks

## 1. Undo Window (design D3)

- [x] 1.1 Failing test first in `tests/Navpaky.Core.Tests`: after a replacement that took 8 seconds, Ctrl+Z within 5 seconds of its end undoes it, and 6 seconds after its end does not. Then the change in `Engine`. Verify: the tests pass, and the time a Correction took is counted as before

## 2. Typing into Notepad (design D1, D2)

- [ ] 2.1 Failing test first in `ConsoleWindowsTests.cs`: the class `Notepad` has its own `TextTarget`. Then the value, with a failing test in `TextReplacerTests.cs` that Notepad text is still checked and selected. Verify: the tests pass
- [ ] 2.2 Failing tests first in `InputBuilderTests.cs`: a text becomes one call per letter, a surrogate pair stays together, and the erasing and the release of held modifiers come first. Then the change in `InputBuilder`. Verify: the tests pass
- [ ] 2.3 Failing tests first in `TextReplacerTests.cs`, through `Replace` and `TypeOver`: in Notepad a text with a space waits after every letter, the last one included; a trailing space counts; a single Word and every other target go out as before; a click between two letters stops the typing; held modifiers come back after the last wait; focus is asked once per part. Then the change in `SendInParts`. Verify: the tests pass, and each fails when its rule is broken

## 3. Freeze watchdog (design D3)

- [ ] 3.1 Failing test first: the heartbeat moves while a replacement waits between letters. Then the change in the worker's pause function. Verify: the test passes

## 4. Documents

- [ ] 4.1 A row in `docs/roadmap.md` between N9 and `add-typing-desktop-checks`. Verify: the order matches the merges
- [ ] 4.2 The result of the desktop test in D1, and in `docs/manual-tests/` with the commit and the rounds. Verify: the design has no open point

## 5. Verification

- [ ] 5.1 Release build, the tests that open no window and load no Layout locally, all others on CI. Verify: all pass at the head commit
- [ ] 5.2 Security review in guidance mode (key injection, text replacement), recorded in the PR body. Verify: it names the reviewed commit
- [ ] 5.3 After the merge, the orchestrator runs repeated Notepad rounds on the product and then all ten sets, once, at the head of `add-typing-desktop-checks` updated from main. Verify: no damaged round, and the results are in `docs/manual-tests/`
