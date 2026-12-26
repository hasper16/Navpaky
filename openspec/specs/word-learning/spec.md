# word-learning Specification

## Purpose
Lets Navpaky adapt to the individual user: words the user wants left alone become Protected Words, and words the user confirms become Learned Words that Navpaky recognises in their Language.

## Requirements

### Requirement: Protected Words are never auto-corrected
Navpaky SHALL NOT auto-correct a Word whose Rendering in the current Layout matches a Protected Word, ignoring case. A deferred run containing a Protected Word SHALL NOT be corrected.

#### Scenario: Protected brand name
- **WHEN** "ntcn" is a Protected Word and the user types "ntcn" followed by Space in English (US)
- **THEN** the text stays "ntcn "

#### Scenario: Run with a Protected Word
- **WHEN** a deferred run would correct "yt ntcn" and "ntcn" is a Protected Word
- **THEN** neither Word is corrected

### Requirement: Manual Correction ignores protection
The Hotkey SHALL correct a Protected Word when the user asks for it explicitly, right after typing it. When a repeated Hotkey goes back over earlier Words, it SHALL pass over Protected Words (design decision), because the press is aimed at the Words around them.

#### Scenario: User insists
- **WHEN** "ntcn" is a Protected Word and the user performs the Hotkey after typing it
- **THEN** the Word is corrected

#### Scenario: Protected Word on the way back
- **WHEN** a repeated Hotkey fixes the previous Word, "ntcn" is a Protected Word, and the user types "ghbdtn ntcn vbh" and performs the Hotkey twice
- **THEN** the text reads "привет ntcn мир"

### Requirement: Protection learned from repeated Undos
When the user undoes a Correction, Navpaky SHALL add the Word to the Protected Words, as the original does after one Undo. Words shorter than 3 letters SHALL NOT be protected automatically (the original skips short words; the length is a design decision).

#### Scenario: Undo protects the Word
- **WHEN** the user undoes the Correction of "ntcn"
- **THEN** "ntcn" becomes a Protected Word
- **AND** the next "ntcn" followed by Space is not corrected

#### Scenario: Short word
- **WHEN** the user undoes the Correction of "yt"
- **THEN** "yt" does not become a Protected Word

### Requirement: Learned Words from Manual Correction
When the user manually corrects a Word whose new Rendering is not a word of the target Language, Navpaky SHALL add that Rendering as a Learned Word of that Language. A Correction to a Learned Word, except a Typo Correction, SHALL count as a use of it, also when the Language Profile has the word. A Learned Word SHALL count as a common word of its Language in later Decisions.

#### Scenario: New slang word
- **WHEN** the user manually corrects "rhby;" to "кринж" and "кринж" is not in the Russian Language Profile
- **THEN** "кринж" becomes a Learned Word of Russian
- **AND** the next time "rhby;" is typed in English (US), Auto Correction corrects it to "кринж"

### Requirement: Rare words learned from Manual Correction
When the user manually corrects a Word to a rare word of the target Language that Auto Correction would only defer for being rare (spec `wrong-layout-detection`, "Stricter rules between same-script Layouts"), Navpaky SHALL add that word as a Learned Word of that Language (owner decision).

#### Scenario: Rare word that would wait
- **WHEN** Russian, Ukrainian and Belarusian are active, a Word typed in the Russian Layout would be deferred because its Ukrainian Rendering is a rare word, and the user corrects it to that word with the Hotkey
- **THEN** the word becomes a Learned Word of Ukrainian
- **AND** the next time Auto Correction corrects it at once

#### Scenario: Common word
- **WHEN** the user manually corrects "ghbdtn" to "привет", which is a common word of Russian
- **THEN** no word is learned

#### Scenario: Undone
- **WHEN** the user undoes the Manual Correction that taught a rare word
- **THEN** it is no longer a Learned Word, and the next time it is deferred again unless the typed text is protected

### Requirement: Undoing a learned correction removes the Learned Word
When the user undoes a Correction whose target Rendering is a Learned Word, Navpaky SHALL remove that Learned Word. The Undo of a Typo Correction SHALL remove no Learned Word (owner decision).

#### Scenario: Learned by mistake
- **WHEN** "кринж" is a Learned Word and the user undoes a Correction to "кринж"
- **THEN** "кринж" is no longer a Learned Word

#### Scenario: Undone Typo Correction
- **WHEN** a word is both in the Language Profile and a Learned Word, and the user undoes a Typo Correction to it
- **THEN** it is still a Learned Word

### Requirement: Users manage both lists
The user SHALL be able to view, search, add and remove Protected Words and Learned Words in settings. Changes SHALL take effect for the next Word. The search SHALL match any part of a word, ignoring case. Each list SHALL show at most its first 100 matching words (design decision) and SHALL say how many more there are; when nothing matches, it SHALL say so.

#### Scenario: Remove protection
- **WHEN** the user removes "ntcn" from Protected Words
- **THEN** the next "ntcn" followed by Space is evaluated as usual

#### Scenario: Search
- **WHEN** "ntcn" and "zorbit" are Protected Words and the user types "ORB" in the search field
- **THEN** the Protected Words show "zorbit" only

#### Scenario: Long list
- **WHEN** there are 10,000 Protected Words and the user opens Settings
- **THEN** 100 of them are shown with a note that 9,900 more can be found with the search

### Requirement: Lists persist and stay bounded
Protected Words and Learned Words SHALL persist across restarts. Each list SHALL hold up to 10,000 entries (design decision). When a word is added to a full list, the least recently used automatic entry is dropped first and user-added entries are never dropped; an import drops nothing (requirement "Import word lists").

#### Scenario: Restart
- **WHEN** Navpaky restarts
- **THEN** all Protected Words and Learned Words are still present

### Requirement: Protect the last Word on request
When the user asks to leave the last Word alone (spec `tray-and-settings`), Navpaky SHALL add it, as it was typed, to the Protected Words as an entry the user added, whatever its length. It SHALL NOT change the text on screen. When a Correction covered several Words, only the last one is protected.

#### Scenario: Corrected Word
- **WHEN** Navpaky corrected "ntcn" to "тест" and the user asks to leave the last Word alone
- **THEN** "ntcn" becomes a Protected Word and "тест" stays on screen

#### Scenario: Corrected run
- **WHEN** Navpaky corrected "yt ntcn" and the user asks to leave the last Word alone
- **THEN** "ntcn" becomes a Protected Word and "yt" does not

#### Scenario: The Word was forgotten meanwhile
- **WHEN** the user asks after Navpaky has forgotten the last Word
- **THEN** no word list changes

### Requirement: Export the word lists
Navpaky SHALL write both word lists to a file only when the user asks and picks the file. The file SHALL hold each word, its Language for a Learned Word, and who added it; it SHALL NOT tell when a word was used. It SHALL have the format of `words.json`, which version 1.0.0 also reads. When writing fails, an existing file SHALL stay as it was, no partial copy SHALL stay behind, and the user SHALL be told.

#### Scenario: Move to another PC
- **WHEN** the user exports the lists and imports the file on another PC with empty lists
- **THEN** both lists hold the same words there

#### Scenario: Failed export
- **WHEN** the chosen file cannot be written
- **THEN** the user is told, and a file that was there before is unchanged

### Requirement: Import word lists
Navpaky SHALL add the words of a file the user picks to the word lists. The file is untrusted. An import SHALL only add: it SHALL NOT remove, replace or reorder an existing entry, also when a list is full. Added words count as last used at the time of the import. The user SHALL be told how many words were added, were already there, were not valid and found no room.

#### Scenario: Mixed file
- **WHEN** "zorbit" is a Protected Word and the user imports a file with the Protected Words "zorbit", "plumvex" and "two words"
- **THEN** "plumvex" is added, and the result says 1 added, 1 already there and 1 not valid

#### Scenario: Full list
- **WHEN** the Protected Words hold 9,999 entries, some of them learned by Navpaky, and the user imports 3 new ones
- **THEN** 1 is added, 2 are reported as finding no room, and every earlier entry is still there

#### Scenario: Largest own file
- **WHEN** both lists hold 10,000 words and the user exports them
- **THEN** the exported file can be imported again

### Requirement: Refused import files
Navpaky SHALL refuse a file as a whole, changing nothing and saying so, when it is larger than 16 MB, names more than 20,000 words (both design decisions), cannot be read, or is not a complete word-list file.

#### Scenario: Truncated file
- **WHEN** the user imports the first half of an exported file
- **THEN** both word lists stay as they were and the user is told that nothing was imported

#### Scenario: Too many words
- **WHEN** the file names 20,001 words
- **THEN** both word lists stay as they were and the user is told that nothing was imported

### Requirement: Each imported word is checked
In an accepted file Navpaky SHALL check each entry on its own and reject it when its word is empty, is longer than 100 characters (design decision), holds a space, a control or an invisible character, has no letter or digit, or when its Language or origin is unknown. A rejected entry SHALL NOT stop the others.

#### Scenario: Language of a later version
- **WHEN** a file holds a Learned Word of a Language this version does not know
- **THEN** that word counts as not valid and the others are added

#### Scenario: Invisible characters
- **WHEN** a file holds a Protected Word with a line break or a text-direction mark in it
- **THEN** that word counts as not valid

### Requirement: No transfer without the stored lists
When Navpaky could not open its stored word lists or watch the keyboard at start, it SHALL offer neither import nor export and SHALL say why, since an import would be lost and an export could be incomplete.

#### Scenario: Locked file at start
- **WHEN** `words.json` was locked by another program when Navpaky started and the user chooses Import or Export
- **THEN** nothing is imported or exported, and the section asks the user to restart Navpaky

### Requirement: Word lists shared with other versions
Navpaky SHALL save and export the word lists so that version 1.0.0 reads every Protected Word and every Learned Word of English, Russian and Ukrainian from them, whatever other Languages have Learned Words. When a stored list holds a Learned Word of a Language this version does not know, Navpaky SHALL leave out that word alone.

#### Scenario: Back to version 1.0.0
- **WHEN** the lists hold Protected Words, a Russian Learned Word and a Georgian Learned Word, and the user goes back to version 1.0.0
- **THEN** version 1.0.0 starts with the Protected Words and the Russian Learned Word, and its settings are unchanged

#### Scenario: Learned Word of a later version
- **WHEN** the stored lists hold a Learned Word of a Language this version does not know
- **THEN** every other word is loaded

### Requirement: What a Typo Correction teaches
A Typo Correction SHALL add no Learned Word and mark none as used. Its Undo SHALL make the Word as typed a Protected Word (requirement "Protection learned from repeated Undos").

#### Scenario: Undo protects the typed Word
- **WHEN** Navpaky changed "wrold" to "world" and the user presses Ctrl+Z
- **THEN** "wrold" becomes a Protected Word and is not corrected again
