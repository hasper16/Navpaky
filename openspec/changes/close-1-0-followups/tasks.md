# Tasks

## 1. The offer waits for Welcome (design D1)

- [x] 1.1 Failing tests first in `tests/Navpaky.App.Tests/Updates/DuplicateOfferTests.cs`: with Welcome due or open at 30 seconds, or opened during the check, the offer appears once after Welcome closes; it keeps waiting while Welcome stays open; nothing appears after an exit; the older-install window waits the same way. Then arm the timer again in `DuplicateOffer` when Welcome is the reason. Verify: `DuplicateOfferTests` pass; the real windows are a by-hand check deferred to `deferred-by-hand.md`

## 2. Import messages (design D2, D3)

- [ ] 2.1 Failing tests first in `tests/Navpaky.App.Tests/Updates/StoreImportMessagesTests.cs` for own data that couldn't be saved after the stop, a failed write of one and of several files, and own data that couldn't be saved before it. Move the choice of text from `App.xaml.cs` to `StoreConflictTexts`. Verify: the new tests pass and the Release build passes
- [ ] 2.2 Tests that pin the parts that couldn't be read: each part alone, damaged, locked or of an unknown version; and that messages and log lines hold no Word, window title or path from the files. Fix only what they reveal. Verify: `StoreImportMessagesTests` pass, and fail when the code is broken on purpose
- [ ] 2.3 Show each import message whole in English and Ukrainian in `tests/Navpaky.App.Tests/Views/QuietMessageFitTests.cs`. Verify: `QuietMessageFitTests` pass

## 3. Documents

- [ ] 3.1 In `docs/manual-tests/deferred-by-hand.md`, record at check 3.1 of `fix-store-ui-texts` what tests cover and what still needs a person, and add this change's by-hand checks. Verify: check 3.1 is still open and no by-hand check is marked done
- [ ] 3.2 Add the 1.1.0 section to `docs/roadmap.md`. Verify: five rows in the agreed order, with the eleven interface languages

## 4. Verification

- [ ] 4.1 Run `dotnet build Navpaky.slnx -c Release` and `dotnet test Navpaky.slnx -c Release --no-build`. Verify: both pass at the head commit
