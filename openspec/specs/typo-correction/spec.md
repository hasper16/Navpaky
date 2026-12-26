# typo-correction Specification

## Purpose
Defines when Navpaky corrects a typo in a Word typed in the right Layout, which kinds of typos it knows, which Words it leaves alone, and how often it may be wrong.

## Requirements

### Requirement: Correct a typo without a Layout Switch
When a kind of Typo Correction is on, Navpaky SHALL replace a mistyped Word with the word of the same Language that fits, and SHALL NOT switch the Layout. Each kind SHALL have its own switch, and all SHALL be off by default (owner decision). While all are off, Navpaky SHALL behave exactly as without this feature.

#### Scenario: Swapped letters
- **WHEN** the kind "swapped letters" is on and the user types "the wrold" and Space in English (US)
- **THEN** the text reads "the world " and the Layout stays English (US)

#### Scenario: Off by default
- **WHEN** Navpaky is freshly installed and the user types "the wrold" and Space
- **THEN** the text stays "the wrold "

### Requirement: Kinds of typos
Navpaky SHALL know three kinds: two neighbouring letters swapped; a letter of a neighbouring key of the current Layout instead of the right one; "е" instead of "и" or the reverse. The last two are experimental and SHALL NOT change the last two letters of a Word, because Ukrainian endings such as "-те" and "-ти" are both right words (owner decision).

#### Scenario: Neighbouring key
- **WHEN** the kind "neighbouring key" is on and the user types "the wprld" and Space in English (US)
- **THEN** the text reads "the world "

#### Scenario: Ukrainian е and и
- **WHEN** the kind "е/и" is on and the user types "це виликий" and Space in the Ukrainian Layout
- **THEN** the text reads "це великий "

#### Scenario: Ending
- **WHEN** the kind "е/и" is on and a Word differs from a Ukrainian word only in one of its last two letters
- **THEN** the Word stays as typed

### Requirement: Languages of each kind
Swapped letters SHALL be corrected in Ukrainian, English, Russian, Kazakh, Polish, German, Spanish, Italian, Slovak, Romanian, Portuguese, Belarusian, Bulgarian, Greek, Armenian, French, Hungarian, Czech, Turkish and Lithuanian; a neighbouring key in Ukrainian and English; "е/и" in Ukrainian (owner decision). The Language SHALL be that of the current Layout.

#### Scenario: Language without typo correction
- **WHEN** all kinds are on and the user types in the Hebrew or the Georgian Layout
- **THEN** no Typo Correction happens

### Requirement: Only on Space and Tab
A Typo Correction SHALL happen only when Space or Tab ends the Word and that key is a Trigger Key. It MUST NOT happen on Enter, because an Enter cannot be taken back (owner decision).

#### Scenario: Enter
- **WHEN** Enter is a Trigger Key and the user types "the wrold" and Enter
- **THEN** the text stays "the wrold"

### Requirement: The wrong-layout Decision comes first
Navpaky SHALL look for a typo only in a Word whose Decision is to keep it. A Word that a Correction changes, a Protected Word and a Deferred Word SHALL get no Typo Correction, a Deferred Word also not later.

#### Scenario: Wrong Layout
- **WHEN** all kinds are on and the user types "ghbdtn" and Space in English (US)
- **THEN** the text becomes "привет " as without them

#### Scenario: Deferred Word
- **WHEN** a Word was deferred and the next Word does not confirm it
- **THEN** the deferred Word stays as typed

### Requirement: Words that may hold a typo
Navpaky SHALL look for a typo only in a Word of 4 to 40 letters, all of them lower-case letters of the Language; in Ukrainian and Belarusian an apostrophe may stand inside. Punctuation around the Word SHALL stay as typed. A Word with a capital, a digit, a hyphen, a symbol or a code character, except a colon at its end, SHALL stay as typed (owner decision; the lengths are a design decision).

#### Scenario: Name
- **WHEN** all kinds are on and the user types "the Wrold" and Space
- **THEN** the text stays "the Wrold "

#### Scenario: Comma
- **WHEN** swapped letters are on and the user types "the wrold," and Space
- **THEN** the text reads "the world, "

#### Scenario: Code
- **WHEN** all kinds are on and the user types "the #wrold", "the wrold()" or "the my_wrold" and Space
- **THEN** the text stays as typed

### Requirement: Known words are left alone
A Word SHALL stay as typed when it is a word or a Learned Word of any active Language, or a word of English.

#### Scenario: Word of another active Language
- **WHEN** Russian and Ukrainian are active and the user types a Russian word in the Ukrainian Layout
- **THEN** no Typo Correction changes it

### Requirement: Only after a common word
A Typo Correction SHALL need a common word right before the Word: one of the 5,000 most common words of the Language, or one of its listed one- and two-letter words (design decision). A capital letter or punctuation at the edges of that word SHALL NOT matter. Text of a Language that is not active thus stays mostly as typed.

#### Scenario: First Word
- **WHEN** all kinds are on and the user clicks into a text and types "wrold" and Space
- **THEN** the text stays "wrold "

### Requirement: Only one clear candidate
The new word SHALL be among the 20,000 most common words of the Language, or the 5,000 most common for a neighbouring key. If a kind finds more words, the most common one SHALL count only when it stands at least 10 times higher in the list than the next; for "е/и" and a neighbouring key in Ukrainian there SHALL be one word only. When two kinds give different words, the Word SHALL stay as typed (design decisions).

#### Scenario: Two candidates
- **WHEN** two words of about the same frequency each differ from the typed Word by one pair of swapped letters
- **THEN** the Word stays as typed

### Requirement: Letters typed by the user survive
Navpaky SHALL make the change in the text as typed, not put in the form of the word list, so "ё", accents and apostrophes stay as the user typed them.

#### Scenario: Russian ё
- **WHEN** swapped letters are on and the user types "ещё зелёынй" and Space in the Russian Layout
- **THEN** the text reads "ещё зелёный "

### Requirement: Limits for right text
On the fixed test text, each kind in each of its Languages SHALL change at most 0.05% of the right Words, at most 0.05% of those of technical English prose, and at most 0.25% of the right Words of a related Language that is not active. With all kinds on, typo and wrong-layout correction together SHALL change at most 0.5% (owner decision, 2026-12-25). A Language that breaks a limit for a kind SHALL NOT have that kind.

#### Scenario: Limits for right text kept
- **WHEN** the accuracy tool runs with its typo mode and check option
- **THEN** it reports these measures per kind and Language, and fails when one is broken

### Requirement: Limits for typos
Over every typo that the Words of the fixed test text can have, each kind SHALL turn at most 0.2% of the typos it is for into another word. It SHALL do so with at most 0.6% of the typos of each other sort in Ukrainian and 2.5% in English. Swapped letters SHALL be corrected in at least 30% of the Ukrainian and 42% of the English Words that have them (owner decision, 2026-12-25).

#### Scenario: Limits for typos kept
- **WHEN** the accuracy tool runs with its typo mode and check option
- **THEN** it reports these measures per kind and Language, and fails when one is broken

### Requirement: Speed of a typo check
Looking for a typo SHALL keep the whole Decision within the limit of the spec `wrong-layout-detection`, "Decision speed".

#### Scenario: Long Word
- **WHEN** all kinds are on and a Word of 30 letters ends
- **THEN** the Decision, the typo check included, takes less than that limit
