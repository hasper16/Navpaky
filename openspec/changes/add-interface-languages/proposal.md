# Proposal

## Why

Navpaky's interface is only in English and Ukrainian, so most people who find it in the Microsoft Store meet a language that is not theirs. The owner decided on 2026-12-22 to add eleven interface languages in 1.1.0, with no Russian and no Belarusian interface.

## What Changes

- The app, the install wizard, notifications and the uninstall prompts are also available in German, Polish, Spanish, French, Kazakh (Cyrillic), Czech, Italian, Portuguese, Turkish, Greek and Bulgarian.
- By default the interface follows the Windows display language when it is one of the 13. Russian Windows keeps Ukrainian; every other language gets English.
- Settings, Welcome and the wizard offer the same list, each language under its own name, in place of three fixed choices.
- A choice of a new language does not make an older Navpaky throw the settings file away.
- Text with numbers follows each language's own plural rule.
- Headings use one typeface throughout, also where the heading font lacks letters (Greek, Kazakh).
- Windows, the quick panel and the wizard show every text whole in every language.
- The build check covers every language in the app and the wizard. It names the language and the key, and also compares placeholders, access keys and quoted button names with English.
- The Store package lists all interface languages, and packaging fails when a language's texts are missing.
- A README for each language, linked from every README; facts that are out of date in the English one are corrected first.
- A table of fixed translations of the glossary terms for translators.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `localization`: the interface languages, the default, the choice, old settings files, plural rules, completeness, whole texts and typefaces.
- `install-wizard`: the Language page offers every interface language.
- `onboarding`: Welcome offers every interface language when the wizard did not ask.
- `app-lifecycle`: the splash greets in every interface language.
- `store-package`: the package lists and carries every interface language.
- `tray-and-settings`: the "Remove data from this PC" messages are never cut off in any interface language.

## Impact

- `Navpaky.Core` (`UiLanguage`, `Settings`), `Navpaky.Ui` (language list, language box, heading font), `Navpaky.App` and `Navpaky.Setup` (pickers, plural rule, `Strings.*.resx`, layouts that clip).
- `packaging/store`, `tools/store`, `.github/workflows/ci.yml` and `release.yml`.
- READMEs, `docs/`, `docs/manual-tests/deferred-by-hand.md`.
- Download size grows by the text resources only; the measured figure goes in the pull request.
- Not in this change: the user guide, `privacy.md` and other documents stay in English; correcting words typed in the new languages is roadmap row N5.
