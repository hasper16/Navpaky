# Tasks

## 1. Whole files only (design D1, D2)

- [x] 1.1 `StoreSettingsKeep.Copy` writes `<name>.tmp`, flushes it and moves it to the final name without overwriting; failing tests first in `tests/Navpaky.Setup.Tests/StoreSettingsKeepTests.cs` (the final name appears by rename; a copy that fails part way leaves no final file and a retry over the leftover copies the whole file); verify `dotnet test tests/Navpaky.Setup.Tests` passes

## 2. Verification

- [x] 2.1 Run `dotnet build Navpaky.slnx -c Release` and `dotnet test Navpaky.slnx -c Release --no-build` and record the SHA and results in the PR body
- [x] 2.2 Run `/ponytail-review branch` and check the diff against the security table of `docs/agents/orchestration.md`; record the result in the PR body
