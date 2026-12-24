# wrong-layout-detection Specification

## Purpose
Decides, for each Word the user finishes typing, whether it was typed in the wrong Layout, which Layout and Rendering it should become, and when Navpaky must wait for more evidence instead of acting.

## Requirements

### Requirement: Render the Word in every active Layout
For a finished Word, Navpaky SHALL compute its Rendering in each Layout of an active Language (except as stated under "Layouts without a Rendering of a Word") from the recorded Keystrokes and their Shift, AltGr and Caps Lock state.

#### Scenario: Cyrillic from Latin keystrokes
- **WHEN** the user types the keys for "ghbdtn" in English (US) and Russian is active
- **THEN** the Russian Rendering is "привет"

#### Scenario: Punctuation keys that are letters elsewhere
- **WHEN** the user types ",tp" in English (US) and Russian is active
- **THEN** the Russian Rendering is "без"

#### Scenario: Caps Lock text
- **WHEN** the user types the key "2" with Caps Lock on
- **THEN** the Czech Rendering is "Ě"

### Requirement: Correct a clear wrong-layout Word
Navpaky SHALL decide to correct a Word when its Rendering in another active Layout is a common word of that Layout's Language and its Rendering in the current Layout is not a word of the current Language, unless a Keep rule applies (code, numbers and addresses, valid words, unrecognisable Words), the Word is an Ambiguous Word or a short Word, the stricter rules between same-script Layouts hold it back, or its Sensitivity needs more evidence (requirements below).

#### Scenario: English typed as Russian
- **WHEN** the current Layout is Russian and the user types "руддщ"
- **THEN** the Decision is to correct it to "hello" in English (US)

#### Scenario: Russian typed as English
- **WHEN** the current Layout is English (US) and the user types "ghbdtn"
- **THEN** the Decision is to correct it to "привет" in Russian

### Requirement: Keep valid words
Navpaky SHALL keep a Word whose Rendering in the current Layout is a word of the current Language when no Rendering in another active Layout is a word of its Language.

#### Scenario: Correctly typed word
- **WHEN** the current Layout is English (US) and the user types "hello"
- **THEN** the Decision is to keep it

### Requirement: Ambiguous Words wait for the next Word
When Renderings in two or more Layouts, the current one included, are different words of their Languages, Navpaky SHALL defer the Word towards each other Layout whose Rendering is a word and SHALL NOT correct it on its own (design decision: the next Word shows which Layout the user is typing in).

#### Scenario: Word valid in both Layouts
- **WHEN** a Word's English (US) Rendering and its Russian Rendering are both common words and the next Word is kept
- **THEN** the Word is kept as typed

#### Scenario: Word valid in two other Layouts
- **WHEN** the current Layout is English (US), the Word's Russian and Ukrainian Renderings are different words, and the next Word is corrected to Ukrainian
- **THEN** both Words are corrected to their Ukrainian Renderings

### Requirement: Keep unrecognisable Words
When no Rendering in another active Layout scores as plausible text in its Language, Navpaky SHALL keep the Word, whatever its Sensitivity and however its current Rendering scores.

#### Scenario: Random letters
- **WHEN** the user types "qzxv" in English (US) and no Rendering is plausible
- **THEN** the Decision is to keep it

### Requirement: Punctuation at the edges of a Word
Characters at the start or end of a Rendering that are not letters SHALL be rendered from their Keystrokes like letters but SHALL be ignored when the Rendering is scored (design decision). A letter that the Language does not have is a letter: a Rendering with one is not a word of that Language.

#### Scenario: Exclamation mark after a wrong-layout Word
- **WHEN** the current Layout is English (US) and the user types "ghbdtn!"
- **THEN** the Decision is to correct it to "привет!" in Russian

#### Scenario: Letter of another Language at the edge
- **WHEN** a Bulgarian Rendering is a common word followed by "э", which Bulgarian does not have
- **THEN** the Rendering is not a word

### Requirement: Keep Words that look like code, numbers or addresses
Navpaky SHALL keep a Word containing digits, a Word containing any of `@ / \ _ : #` with another character on each side, or a Word with an upper-case letter that follows a lower-case one and is not the last character. Punctuation at the edges of a Word does not make it look like code (design decision: the Russian period, comma and quote keys type `/`, `?` and `@` in English (US)).

Such a Word SHALL still become its Rendering in another active Layout when that Rendering is a word of its Language and none of these places looks like code there: a digit is a letter or punctuation, one of `@ / \ _ : #` is a letter, and an upper-case letter is a letter that is not upper-case (design decision: Kazakh and Armenian Layouts have letters and punctuation on the digit keys, Bulgarian has "б" on the slash key, and Georgian (QWERTY) types seven letters with Shift).

- When the only such place is a last digit that is punctuation in the other Layout, the Rendering need not be a word: the Word is evaluated like one without the digit.
- A Word of digits without any letter SHALL never be corrected on its own. When its Rendering is a word, it is deferred at every Sensitivity (design decision: the 1 key types "է", "is", in Armenian Phonetic).

#### Scenario: Email address
- **WHEN** the user types "user@example.com"
- **THEN** the Decision is to keep it

#### Scenario: Identifier
- **WHEN** the user types "getValue"
- **THEN** the Decision is to keep it

#### Scenario: Sentence end typed in the wrong Layout
- **WHEN** the current Layout is English (US) and the user types "ltkf/"
- **THEN** the Decision is to correct it to "дела." in Russian

#### Scenario: Letters on the digit keys
- **WHEN** the current Layout is English (US), Kazakh is active and the user types "c2ktv"
- **THEN** the Decision is to correct it to "сәлем" in Kazakh

#### Scenario: Letter typed with Shift
- **WHEN** the current Layout is English (US), Georgian (QWERTY) is active and the user types "naSromi"
- **THEN** the Decision is to correct it to "ნაშრომი" in Georgian

#### Scenario: Code with digits
- **WHEN** English (US) and Kazakh are active and the user types "mp3" or "x64" in English (US)
- **THEN** the Decision is to keep it

#### Scenario: Number whose key types a word
- **WHEN** English (US) and Armenian Phonetic are active and the user types "1" in English (US)
- **THEN** the Decision is to defer it: it becomes "է" only when the next Word is corrected to Armenian

#### Scenario: Full stop on a digit key
- **WHEN** the current Layout is English (US), Kazakh is active and the user types "c2ktv7"
- **THEN** the Decision is to correct it to "сәлем." in Kazakh

### Requirement: Preserve letter case
A correction SHALL produce the Rendering with the same Shift and Caps Lock state per key, so capitalisation follows what the user typed.

#### Scenario: Capitalised word
- **WHEN** the user types "Ghbdtn" in English (US)
- **THEN** the correction text is "Привет"

#### Scenario: Caps Lock on
- **WHEN** the user types "GHBDTN" with Caps Lock on in English (US)
- **THEN** the correction text is "ПРИВЕТ"

### Requirement: Sensitivity levels
Navpaky SHALL support three Sensitivity levels. They apply only when no Keep rule applies and no rule defers the Word at every Sensitivity (Ambiguous Words, numbers, rare same-script words). Cautious corrects only on a common-word match and defers otherwise. Balanced (default) corrects on a common-word match and defers when only letter-frequency evidence exists. Aggressive also corrects on strong letter-frequency evidence. Between same-script Layouts, letter frequency alone is no evidence.

#### Scenario: Rare word under Cautious
- **WHEN** Sensitivity is Cautious and a wrong-layout Word's target Rendering is plausible text but not a common word
- **THEN** the Decision is to defer it

#### Scenario: Rare word under Aggressive
- **WHEN** Sensitivity is Aggressive and a wrong-layout Word's target Rendering is not a common word but its letter-frequency score clears the Aggressive threshold
- **THEN** the Decision is to correct it

### Requirement: Short words need confirmation
Outside Aggressive Sensitivity, when no Keep condition applies, a Word of one or two letters SHALL NOT be corrected on its own; it SHALL be deferred. Under Aggressive, it SHALL be corrected when its target Rendering is a valid short word, its current Rendering is not, and no rule defers it at every Sensitivity (requirement "Sensitivity levels").

#### Scenario: Short word under Balanced
- **WHEN** Sensitivity is Balanced and the user types "yt" in English (US)
- **THEN** the Decision is to defer it

#### Scenario: Short word under Aggressive
- **WHEN** Sensitivity is Aggressive and the user types "yt" in English (US)
- **THEN** the Decision is to correct it to "не"

### Requirement: Deferred Words are confirmed by the next Word
The deferred Words waiting together SHALL be corrected with the next Word when that Word is corrected to a Layout in which every waiting Word reads as plausible text; each is then typed as it reads in that Layout. They SHALL be kept when the next Word is kept or corrected to a Layout in which any of them does not read as plausible text. A newly deferred Word that shares no such Layout with the waiting Words SHALL leave them as typed and start a new run. At most 3 Words SHALL wait at once (design decision); the oldest is kept when a fourth is deferred.

#### Scenario: Confirmed run
- **WHEN** Sensitivity is Balanced and the user types "yt" then "pyf.", both in English (US)
- **THEN** both Words are corrected together to "не знаю"

#### Scenario: Not confirmed
- **WHEN** a Word was deferred and the next Word is kept
- **THEN** the deferred Word is kept as typed

#### Scenario: Mixed run
- **WHEN** one deferred Word reads as plausible text only in Russian, a second reads as plausible text in Russian and Ukrainian, and the next Word is corrected to Ukrainian
- **THEN** both deferred Words are kept as typed and only the next Word is corrected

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

### Requirement: Decision speed
Navpaky SHALL reach a Decision within 5 ms for a Word of up to 30 Keystrokes on a typical laptop CPU (design decision).

#### Scenario: Long word
- **WHEN** a Word of 30 Keystrokes is evaluated with all Languages active
- **THEN** the Decision is returned within 5 ms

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

### Requirement: Dead keys in a Rendering
A dead key SHALL be combined with the character after it as that Layout does; when the two do not combine, the Rendering has the accent and the character, also when that character is the accent of another dead key. A dead key at the end of the Word SHALL be rendered as the character it gives with Space, usually its accent, except in the current Layout, where it is not on screen yet: that Word SHALL be kept.

#### Scenario: Dead key of the other Layout
- **WHEN** the user types "caf'e" in English (US)
- **THEN** the Spanish Rendering is "café"

#### Scenario: Dead key of the current Layout
- **WHEN** the user types the keys d, o, n, apostrophe, t in the Spanish Layout, which shows "don´t"
- **THEN** the English (US) Rendering is "don't"

### Requirement: Layouts without a Rendering of a Word
A Word SHALL have no Rendering in a Layout where one of its Keystrokes types nothing with AltGr, types a combining or invisible mark with AltGr, or is a dead key whose combinations Navpaky does not know.

#### Scenario: Word with AltGr
- **WHEN** the user types "są" in Polish (Programmers)
- **THEN** the Word has no English (US) Rendering and is not corrected to English

### Requirement: Words joined by a dead key
When a Space completed a dead key in the current Layout, the Word goes on, and its Rendering in another Layout can hold several words separated by spaces. Navpaky SHALL score such a Rendering word by word: it SHALL count as a word only when every part is one, and as plausible only when every part is (design decision).

#### Scenario: Ukrainian typed in the Spanish Layout
- **WHEN** the current Layout is Spanish, Ukrainian is active, and the user types the keys of "всіх привіт" and Space, where the Space after "всіх" only completes a dead key
- **THEN** the Decision is to correct the text to "всіх привіт"

### Requirement: The look of code is compared key by key
Where a character of the typed text looks like code, Navpaky SHALL compare it with what the same Keystroke types in the other Layout, also when dead keys make the two Renderings differ in length.

#### Scenario: Digit key and dead key in one Word
- **WHEN** the current Layout is English (US) and a Word has a digit key and a dead key of the other Layout, whose Rendering there is a common word with letters in both places
- **THEN** the digit does not make Navpaky keep the Word
