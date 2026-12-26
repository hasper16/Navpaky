## MODIFIED Requirements

### Requirement: Undoing a learned correction removes the Learned Word
When the user undoes a Correction whose target Rendering is a Learned Word, Navpaky SHALL remove that Learned Word. The Undo of a Typo Correction SHALL remove no Learned Word (owner decision).

#### Scenario: Learned by mistake
- **WHEN** "кринж" is a Learned Word and the user undoes a Correction to "кринж"
- **THEN** "кринж" is no longer a Learned Word

#### Scenario: Undone Typo Correction
- **WHEN** a word is both in the Language Profile and a Learned Word, and the user undoes a Typo Correction to it
- **THEN** it is still a Learned Word

## ADDED Requirements

### Requirement: What a Typo Correction teaches
A Typo Correction SHALL add no Learned Word and mark none as used. Its Undo SHALL make the Word as typed a Protected Word (requirement "Protection learned from repeated Undos").

#### Scenario: Undo protects the typed Word
- **WHEN** Navpaky changed "wrold" to "world" and the user presses Ctrl+Z
- **THEN** "wrold" becomes a Protected Word and is not corrected again
