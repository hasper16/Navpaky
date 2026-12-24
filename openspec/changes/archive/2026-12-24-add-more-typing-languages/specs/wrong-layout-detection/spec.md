## MODIFIED Requirements

### Requirement: Stricter rules between same-script Layouts
Between two Layouts whose Languages share a script (such as Russian and Ukrainian, or German and French), Navpaky SHALL correct only when the Word contains a key that produces different letters in the two Layouts, the target Rendering is a common word, and the current Rendering is not a word. A key that produces different punctuation or digits, but no different letters, SHALL NOT count. Neither SHALL a Rendering in which a letter that the target Language also has becomes an apostrophe (design decision: the Turkish "i" is on the key of the English apostrophe).

A Word whose text is also a word of another active Language, all of whose letters the current Layout types, SHALL count as a word as typed, towards every Layout (design decision: people type Russian in the Kazakh Layout). For this rule English SHALL count as active whenever a Language with Latin letters is (owner decision: English words are typed in every Latin Layout). A Word joined by hyphens SHALL count as a word as typed when each of its parts is a word of one such Language.

When the active Layouts type three or more Languages of the current Layout's script, a Word SHALL be deferred instead of corrected, at every Sensitivity, if its current Rendering is plausible text and its target Rendering in a Language of that script is a rare word that does not read clearly better by letter frequency. With ten or more active Languages the target may be a rare word of any script. A Learned Word SHALL NOT count as rare. (Design decision: a right word missing from its own list can be a rare word of a similar Language.)

#### Scenario: Ukrainian typed in Russian Layout
- **WHEN** English (US), Russian and Ukrainian are active, the current Layout is Russian and the user types "привыт"
- **THEN** the Decision is to correct it to "привіт" in Ukrainian

#### Scenario: No differing key
- **WHEN** a Word typed in the Russian Layout uses only keys that give the same letters in Ukrainian
- **THEN** the Decision is to keep it

#### Scenario: Only the punctuation differs
- **WHEN** the current Layout is Kazakh, Russian is active and the user types "привет,"
- **THEN** the Decision is to keep it

#### Scenario: Russian typed in the Kazakh Layout
- **WHEN** the current Layout is Kazakh, English (US) and Russian are active, and the user types a Russian word whose keys also spell an English word
- **THEN** the Decision is to defer it, not to correct it

#### Scenario: Rare word among three similar Languages
- **WHEN** Russian, Ukrainian and Belarusian are active, and a Word typed in the Russian Layout is no Russian word but reads as plausible Russian, and as a rare Ukrainian word
- **THEN** the Decision is to defer it

#### Scenario: Rare word of another script among many Languages
- **WHEN** ten Languages are active, three of them with Latin letters, and a Word that is no word but reads as plausible text in its Latin Layout reads as a rare Greek word
- **THEN** the Decision is to defer it

#### Scenario: Rare word the user taught Navpaky
- **WHEN** the same Word is a Learned Word of Ukrainian
- **THEN** the Decision is to correct it to the Ukrainian word

#### Scenario: English in a Layout without English
- **WHEN** only German and Ukrainian Layouts are installed and the user types "the" in German
- **THEN** the Decision is not to correct it to "еру"

#### Scenario: Letter that becomes an apostrophe
- **WHEN** English (US) and Turkish are active, the current Layout is Turkish, and a Word that is no Turkish word ends in "i", whose key is the apostrophe in English (US), after an English word
- **THEN** the Decision is to keep it

#### Scenario: Words joined by a hyphen
- **WHEN** English (US) and Italian are active, the current Layout is English (US), and the user types "lower-case", which the Italian "-" key would turn into "lower'case"
- **THEN** the Decision is not to correct it

#### Scenario: French typed in the English Layout
- **WHEN** English (US) and French are active, the current Layout is English (US), and a Word of three or more letters is no English word but its French Rendering, with other letters, is a common word
- **THEN** the Decision is to correct it to French

### Requirement: Measured accuracy
Default thresholds SHALL be chosen so that, on the project's held-out accuracy corpus under Balanced Sensitivity, at most 0.5% of correctly typed Words are corrected and at least 95% of wrong-layout Words end up as the intended text, directly or through deferral (design decision). A wrong-layout Word counts only when its Rendering in the Layout it was typed in differs from the intended text.

The limits SHALL hold for English, Russian and Ukrainian together, and for each other Language, in every Layout its Language Profile lists, together with a Language of another script: English for those without Latin letters, Russian and Ukrainian for those with them (Ukrainian in the default Layout). Between Languages that share a script the share of corrections is reported, not limited (owner decision: their text is often the same, or a word as typed), but in every set of Languages at most 0.5% of the correctly typed Words of each SHALL be corrected, English words typed in another Latin Layout and text typed without its accents included. A Language that does not meet the limits SHALL NOT ship, except for three pairs of Layouts.

These pairs correct fewer than 95% of the wrong-layout Words and ship by the owner's decision of 2026-12-24. Each SHALL keep its own floor, so that a later drop is seen:

| Pair | Measured | Floor |
|---|---:|---:|
| Polish (Programmers) with Ukrainian | 94.13% | 94.1% |
| Czech (Programmers) with Russian | 93.22% | 93.2% |
| Romanian (Programmers) with Russian | 94.67% | 94.6% |

The cause is AltGr: these Layouts type accents with it, and the Russian and Ukrainian Layouts have nothing on those keys. The letter never reaches the text, so its Word cannot be corrected and does not confirm the short Word before it. The limit of 0.5% false corrections SHALL hold for these pairs too.

#### Scenario: Accuracy run
- **WHEN** the accuracy harness runs on the held-out corpus with Balanced Sensitivity
- **THEN** it reports a false-correction rate of at most 0.5% for every set, and a correction rate of at least 95% for each set with that limit, or of at least its own floor for each of the three pairs above

#### Scenario: Languages that share a script
- **WHEN** the accuracy harness runs with English, Russian and Belarusian active
- **THEN** at most 0.5% of the correctly typed Words of each Language are corrected

#### Scenario: Latin Language with Ukrainian
- **WHEN** the accuracy harness runs with only German and Ukrainian active
- **THEN** it reports at most 0.5% false corrections in each stream, English typed in the German Layout included, and at least 95% corrections

#### Scenario: Pair with its own floor
- **WHEN** the accuracy harness runs with only Polish and Ukrainian active and fewer than 94.1% of the wrong-layout Words are corrected
- **THEN** it reports that the limits are broken

### Requirement: Decision speed
Navpaky SHALL reach a Decision within 5 ms for a Word of up to 30 Keystrokes on a typical laptop CPU (design decision).

#### Scenario: Long word
- **WHEN** a Word of 30 Keystrokes is evaluated with all Languages active
- **THEN** the Decision is returned within 5 ms
