# Tasks

## 1. Store badge in the release notes and README

- [ ] 1.1 `tools/signing/New-ReleaseNotes.ps1` writes the badge linked to the Store listing above `## Downloads`. Verify: run the script with `-Root` on a temp folder of dummy assets before and after the change; the outputs differ only by the badge lines on top
- [ ] 1.2 `README.md`: badge in Install, the Store copy is available, the one-copy-per-user explanation kept, and a status note that matches `docs/user-guide.md`; `docs/roadmap.md` row. Verify: README renders the badge on the PR's GitHub page, and no "coming to the Microsoft Store" or "does not correct text yet" remains

## 2. Verification

- [ ] 2.1 Run `dotnet build Navpaky.slnx -c Release` and `dotnet test Navpaky.slnx -c Release --no-build`. Verify: 0 warnings, all tests pass at the head commit
- [ ] 2.2 After merge, add the badge on top of the v1.0.0 release body with `gh release edit v1.0.0 --notes-file`. Verify: the saved body before and the body after differ only by the prefix (byte comparison)
