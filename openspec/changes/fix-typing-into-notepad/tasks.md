# Tasks

## 1. The way of typing (design D1)

- [ ] 1.1 Enter the result of the desktop test and the choice in D1, and adapt the tasks of group 2 if it is not the leading option. Verify: the design has no open point

## 2. Typing into Notepad (design D1, D2), written for the leading option

- [ ] 2.1 Failing test first in `ConsoleWindowsTests.cs`: the class `Notepad` has its own `TextTarget`. Then the value, and failing tests in `TextReplacerTests.cs` that Notepad text is still checked and selected. Verify: the tests pass
- [ ] 2.2 Failing tests first in `InputBuilderTests.cs`: a text becomes one call per letter, a surrogate pair stays together, the erasing and the release of held modifiers come first, pressing them again comes last. Then the change in `InputBuilder`. Verify: the tests pass
- [ ] 2.3 Failing tests first in `TextReplacerTests.cs`, through `Replace` and `TypeOver`: in Notepad a text with a space waits after every letter, the last one included; a trailing space counts; a single Word and every other target go out as before; a click between two letters stops the typing and the held modifiers come back; focus is asked once per part. Then the change in `SendInParts`. Verify: the tests pass, and each fails when its rule is broken

## 3. Long texts (design D3)

- [ ] 3.1 Failing test first: the heartbeat moves while a replacement waits between letters. Then the change in the worker's pause function. Verify: the test passes, and the freeze watchdog reports nothing for a replacement of 10 seconds with waiting input
- [ ] 3.2 If D3 decides to count the Undo Window from the end of the typing: the delta of "Undo within 5 seconds" and a failing test in the engine's tests first, then the change. Verify: the test passes

## 4. Documents

- [ ] 4.1 A row in `docs/roadmap.md` between N9 and `add-typing-desktop-checks`. Verify: the order matches the merges
- [ ] 4.2 A page in `docs/manual-tests/` with the desktop test and its result. Verify: it names the commit and the rounds

## 5. Verification

- [ ] 5.1 Release build, the test projects that open no window and load no Layout locally, all others on CI. Verify: all pass at the head commit
- [ ] 5.2 Security review in guidance mode (key injection, text replacement), recorded in the PR body. Verify: it names the reviewed commit
- [ ] 5.3 The orchestrator runs the desktop test and `text-replacement`, `manual-correction` and `typo-correction` on the pinned head. Verify: no damaged round, and the results are in `docs/manual-tests/`
