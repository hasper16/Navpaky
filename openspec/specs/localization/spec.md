# localization Specification

## Purpose
Defines the interface languages Navpaky offers, how the interface language is chosen, and the rules that keep translated text complete and grammatically correct.

## Requirements

### Requirement: Interface languages
Navpaky's interface SHALL be available in English, Ukrainian, German, Polish, Spanish, French, Kazakh (Cyrillic script), Czech, Italian, Portuguese, Turkish, Greek and Bulgarian, covering the tray icon tooltip and menu, all windows, notifications, the install wizard and uninstall prompts. One Portuguese text SHALL serve both Portugal and Brazil.

#### Scenario: Ukrainian interface
- **WHEN** the interface language is Ukrainian
- **THEN** the tray menu, settings, statistics and welcome windows show Ukrainian text

#### Scenario: Greek interface
- **WHEN** the interface language is Greek
- **THEN** the tray menu, settings, statistics and welcome windows show Greek text

### Requirement: Interface apart from corrected Languages
The interface SHALL NOT offer Russian or Belarusian (owner decision, 2026-12-22). Russian layout detection and correction are not affected by this requirement: the interface language SHALL NOT change which Languages Navpaky corrects.

#### Scenario: Russian Layout with a German interface
- **WHEN** the interface is German and a Word meant for the Russian Layout is typed in English (US)
- **THEN** Navpaky corrects it as with an English interface, and the language list offers no Russian

### Requirement: Language follows Windows by default
By default the interface language SHALL be the Windows display language when it is one of the interface languages, whatever its region. It SHALL be Ukrainian when the Windows display language is Russian, and English for every other language.

#### Scenario: Ukrainian Windows
- **WHEN** Windows display language is Ukrainian and the user has not chosen a language
- **THEN** Navpaky's interface is Ukrainian

#### Scenario: Russian Windows
- **WHEN** Windows display language is Russian and the user has not chosen a language
- **THEN** Navpaky's interface is Ukrainian

#### Scenario: German Windows
- **WHEN** Windows display language is German (Austria) and the user has not chosen a language
- **THEN** Navpaky's interface is German

#### Scenario: Brazilian Windows
- **WHEN** Windows display language is Portuguese (Brazil) and the user has not chosen a language
- **THEN** Navpaky's interface is Portuguese

#### Scenario: Windows in another language
- **WHEN** Windows display language is Belarusian or Dutch and the user has not chosen a language
- **THEN** Navpaky's interface is English

### Requirement: User override without restart
The user SHALL be able to choose the interface language in settings from "Same as Windows" and every interface language, each shown by its own name whatever the current interface language is. The change SHALL apply to all open windows and the tray menu without restarting Navpaky. Settings, the welcome window and the install wizard SHALL offer the same languages in the same order.

#### Scenario: Switch to English
- **WHEN** the interface is Ukrainian and the user selects English in settings
- **THEN** the settings window and tray menu show English immediately

#### Scenario: Find your language in a foreign interface
- **WHEN** the interface is Turkish and the user opens the language list
- **THEN** Greek is listed as "Ελληνικά" and German as "Deutsch"

### Requirement: Correct plural forms
Text with numbers SHALL use the CLDR plural rule of the interface language.

#### Scenario: Ukrainian minutes
- **WHEN** the interface is Ukrainian and a pause has 1, 2 or 5 minutes left
- **THEN** the tooltip says "1 хвилина", "2 хвилини" and "5 хвилин" respectively

#### Scenario: Polish minutes
- **WHEN** the interface is Polish and a pause has 1, 2, 5, 21 or 22 minutes left
- **THEN** the tooltip says "1 minuta", "2 minuty", "5 minut", "21 minut" and "22 minuty" respectively

#### Scenario: Czech minutes
- **WHEN** the interface is Czech and a pause has 1, 2, 5 or 22 minutes left
- **THEN** the tooltip says "1 minuta", "2 minuty", "5 minut" and "22 minut" respectively

### Requirement: Complete translations
Every interface string of the app and of the install wizard SHALL exist in every interface language, with the same placeholders, number formats and access keys as in English, and a text that quotes a button or option SHALL quote its label in the same language. The build check MUST fail and name the language and the key when a string is missing or its placeholders, number formats or access keys differ, and MUST fail when a known pair of quoting text and label disagrees. A new text that quotes a label SHALL be added to those pairs.

#### Scenario: Missing string
- **WHEN** a new English string is added without a Polish version
- **THEN** the CI build fails and names Polish and the missing key

#### Scenario: Lost placeholder
- **WHEN** a Czech string lacks the "{0}" its English version has
- **THEN** the CI build fails and names Czech and the key

### Requirement: Settings shared with an older version
Settings saved by any earlier version SHALL keep their interface language. A settings file in which the user chose a language that version 1.0.0 does not know SHALL still be readable by version 1.0.0, which then shows English and keeps every other setting. A language value that this version does not know SHALL NOT cost the user any other setting.

#### Scenario: Settings of version 1.0.0
- **WHEN** Navpaky starts with settings in which version 1.0.0 saved Ukrainian
- **THEN** the interface is Ukrainian

#### Scenario: Back to version 1.0.0
- **WHEN** the user chose German and then starts version 1.0.0 with the same settings
- **THEN** version 1.0.0 shows English and keeps the Hotkey, Excluded Apps and other settings

#### Scenario: A language from a later version
- **WHEN** the settings name an interface language this version does not have
- **THEN** Navpaky keeps every other setting and shows the language an older version would show

### Requirement: Whole texts in every language
In every interface language, every text in Navpaky's windows, the quick panel and the install wizard SHALL be shown whole: it wraps, or its window or control makes room. A page that is taller than its window SHALL scroll.

#### Scenario: Longer words in the quick panel
- **WHEN** the interface is in any interface language and the user opens the quick panel
- **THEN** every label and button text in it is whole

### Requirement: One typeface per text
A heading SHALL be drawn in one typeface. When the heading font lacks a letter of a heading, the whole heading SHALL use Navpaky's text font. The text font SHALL have every letter the interface texts use.

#### Scenario: Kazakh heading
- **WHEN** the interface is Kazakh and a heading holds the letter "қ"
- **THEN** the whole heading is in the text font, with no letter from another font

### Requirement: Case rules independent of the user's language
Navpaky SHALL read settings, key names, Language codes and files the same way in every Windows display language and region, Turkish included.

#### Scenario: Turkish Windows
- **WHEN** the Windows display language and region are Turkish
- **THEN** settings, Language Profiles and the Hotkey work as on English Windows
- **AND** a Layout's language name starts with the capital letter of that language, such as "Italiano"
