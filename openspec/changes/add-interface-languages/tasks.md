# Tasks

Failing test first in every group. Tests use invented words.

## 1. Languages and settings (design D1, D3)

- [x] 1.1 Add the eleven `UiLanguage` values; keep `uiLanguage` readable by 1.0.0 and add `interfaceLanguage`. Verify: `SettingsTests` cover an old file, a new choice as 1.0.0 reads it, an unknown later language, and a round trip of every value; `InstallChoicesTests` pass
- [x] 1.2 One list in `UiCulture` with own names and the Windows default. Verify: `UiCultureTests` cover all 13, `de-AT`, `pt-BR`, `ru`, `be` and `nl`
- [x] 1.3 `LanguageBox` in Settings, Welcome and the wizard in place of the fixed choices. Verify: tests pick a language in each of the three and see the texts switch at once; "Same as Windows" itself follows the language

## 2. Language rules (design D4, D6)

- [x] 2.1 Plural rules per language. Verify: `PluralTests` cover 0–25, 100–122 and 1,000,000 for each rule
- [x] 2.2 Culture rules as build errors, the Layout name's capital, and tests under `tr-TR`. Verify: the Release build passes, and the Turkish tests pass and fail when the fix is undone

## 3. Checks (design D7, D8, D9)

- [ ] 3.1 One text checker for the app and the wizard: missing and extra keys, placeholders with formats, access keys, line breaks, quoted labels. Verify: its own tests name language and key for each kind of fault
- [ ] 3.2 Heading font by text, splash included, and a test that Inter has every letter used in the texts. Verify: `BrandFontsTests` cover a Kazakh, a Greek and a Ukrainian heading
- [ ] 3.3 Correct `TextFit` and add fit tests for every window and wizard page over all languages. Verify: they pass in English and Ukrainian and fail when a label is made too narrow

## 4. Translations (design D5, D10)

- [ ] 4.1 `docs/translation.md`: fixed terms per language, rules, and the note on native-speaker review. Verify: every term of the interface that `GLOSSARY.md` defines has a row
- [ ] 4.2 Translate the app and the wizard into the eleven languages. Verify: the text checker passes for all 13
- [ ] 4.3 Separate review pass per language against the English meaning, sensitive texts first. Verify: corrections are committed on their own
- [ ] 4.4 Fix the layouts that clip. Verify: the fit tests pass in all 13 languages

## 5. Packaging (design D11)

- [ ] 5.1 Check script, CI and release steps, Store manifest languages. Verify: the script passes on local publishes of the app, the folder wizard and a local `Navpaky.msix`, and names the language when one is removed; the manifest test passes
- [ ] 5.2 Measure the size before and after. Verify: figures in the pull request

## 6. Documents

- [ ] 6.1 Correct out-of-date facts in `README.md`, then write `README.<code>.md` for each language and link all from every README. Verify: a script finds the same headings, links and code spans in each
- [ ] 6.2 Update the English user guide's facts, `EXPERIENCE.md`, `DESIGN.md`, `store-submission.md`; add by-hand checks, native-speaker review included, to `deferred-by-hand.md`. Verify: no document still says the interface is only English and Ukrainian

## 7. Verification

- [ ] 7.1 Run `dotnet build Navpaky.slnx -c Release` and `dotnet test Navpaky.slnx -c Release --no-build`. Verify: both pass at the head commit
- [ ] 7.2 Security review of the diff in guidance mode and `/ponytail-review branch`. Verify: findings fixed or explained in the pull request
