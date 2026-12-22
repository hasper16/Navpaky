# Design

## Context

Texts live in `Strings.resx` / `Strings.uk.resx` of `Navpaky.App` and `Navpaky.Setup`, served live by the shared `Localizer`. `UiLanguage` (Core) is the saved choice and `UiCulture` (Ui) maps it to a culture. Welcome and the wizard each have one boolean property per language. `Plural` knows English and Ukrainian. Inter covers every letter of the 13 languages; the heading font Grunt Grotesk has no Greek and lacks the nine Kazakh letters outside the shared Cyrillic. No Win32 or UIA API is added; everything here runs on the UI thread, except reading settings, which stays where it is.

## Goals / Non-Goals

**Goals:** adding a fourteenth language needs one enum value, one list row, its plural rule and its two `.resx` files, and the tests then cover it.

**Non-Goals:** the user guide in other languages; correcting words typed in the new languages (N5); translating the names of languages and Layouts Windows supplies; right-to-left layout; separate `pt-BR` and `pt-PT` texts.

## Decisions

### D1. One list of languages
`UiCulture.Languages` in `Navpaky.Ui` lists `(UiLanguage, culture tag, own name)`. The default, Settings, Welcome, the wizard and the tests read it. Own names are written out ("Čeština", "Қазақ тілі"), because `CultureInfo.NativeName` is lower case for most languages and depends on the globalization data. Order: English, Українська, then the others by own name, Latin, Greek, Cyrillic.

"Same as Windows" compares the two-letter code of the Windows display language with the list; `ru` maps to `uk` (owner decision of `add-ui-localization`); the rest get `en`.

### D2. One control
`LanguageBox`, a `ComboBox` in `Navpaky.Ui`, holds the list and a `UiLanguage` in `SelectedValue`. Fourteen pills would push the content of Welcome's first step out of view, so Welcome and the wizard use the box Settings already uses. The per-language boolean properties go away. Only "Same as Windows" is translated and follows the language live.

### D3. Settings an older version can read
Version 1.0.0 fails on an unknown `uiLanguage`, moves the whole settings file to `.bak` and starts with defaults: the Hotkey, Excluded Apps and consent are lost. Two copies of different versions can share the settings folder (all-users beside per-user, portable data in the profile, the Store copy's import), so this is a real case.

- `uiLanguage` keeps to the values 1.0.0 knows; for a new language it says `en`.
- `interfaceLanguage` is a new optional field with the new language. Version 1.0.0 ignores unknown fields and drops this one when it next saves, so a choice made there wins afterwards.
- An `interfaceLanguage` this version doesn't know is ignored, so the next new language costs nothing either.

The hand-off file of the wizard keeps the plain value: the wizard and the app inside it are always the same version.

Alternative: write the new value into `uiLanguage` and accept the reset. Rejected: it loses user data to save a few lines.

### D4. Plurals
`Plural.Select` implements CLDR for whole numbers:
- uk: one / few / many (unchanged); pl: one only for 1, few for 2–4 except 12–14, otherwise many;
- cs: one for 1, few for 2–4 only, otherwise other;
- fr and pt: one for 0 and 1; es, it, fr and pt: many for whole millions;
- en, de, tr, kk, el, bg: one for 1, otherwise other.

CLDR's `pt` (Brazil) treats 0 as one and `pt-PT` as other; the text is `pt`, and no Navpaky text counts 0 with a plural. Every file has all four variants, so key sets stay equal; variants a language never selects repeat its Other text. Labels under a bare number (quick panel, statistics) are worded without agreement.

### D5. Portuguese
Neutral wording where one exists. Where the two norms differ and a word must be chosen, the Brazilian one is used ("arquivo", "usuário"), because it reaches far more Windows users and is understood in Portugal. The Store manifest declares `pt-br` and `pt-pt`.

### D6. Case and culture
CA1304, CA1305, CA1310 and CA1311 become build errors, so a call that silently takes the user's culture does not compile. A language's name takes its capital from that language's own rules. Core tests that read settings, Hotkey names and Language Profiles also run under `tr-TR`.

### D7. Heading font
The `HeadingText` style picks the font from its own text: Grunt Grotesk when it has every letter, otherwise Inter for the whole text. Choosing by text rather than by interface language also covers the quick panel's Layout name, which can be Greek under an English interface. WPF's own per-letter fallback would mix two fonts inside a Kazakh word. The splash needs nothing: Cascadia Mono and Consolas have every letter of its greeting.

### D8. Fit
`TextFit` skips text that is not visible and stops its ancestor check at scrolling content. New tests open Settings (each page), Welcome (each step), the quick panel (working, paused, off, paused itself), Statistics, Export, the portable windows and every wizard page and state in all 13 languages. Layouts are fixed where they clip, by wrapping or sizing to content, not by shortening a translation into something unclear. Windows' own message boxes size themselves.

### D9. Checks of the texts
One checker reads the `.resx` files of the app and the wizard and reports missing and extra keys, placeholders with their formats, `_` access keys and line breaks. A second test holds the pairs "text that quotes a label → label".

### D10. Translations
Our own, from Navpaky's English and Ukrainian texts (ADR 0003), in the polite form Windows uses in that language. `docs/translation.md` holds the fixed terms, the rules, and the note that no native speaker has reviewed the texts yet. A second pass compares each language with the English meaning, first the privacy, uninstall, data deletion and security texts.

### D11. Packaging
Satellite assemblies already travel with a publish. `tools/Assert-InterfaceLanguages.ps1` derives the languages from the `Strings.*.resx` files and checks a published folder; CI runs it on the app and the folder wizard, the release workflow on the publish it packs, and `New-StorePackage.ps1` on the unpacked package together with its manifest. The one-file wizard is published from the same project; the release workflow has nothing to look into there, so a by-hand check starts it in a new language. A unit test compares the manifest template with the language list.

## Risks / Trade-offs

- [No native-speaker review] → stated in `docs/translation.md`, and a by-hand check per language in `deferred-by-hand.md`.
- [Partner Center lists the package's languages and may show unfinished listings] → only one Store listing is required; `docs/store-submission.md` says to remove the others or fill them in.
- [Longer texts make windows taller] → they stay within the work area and scroll.
- [Fit tests take longer: 13 languages] → one window per page is reused while the language switches, which also tests live switching.
