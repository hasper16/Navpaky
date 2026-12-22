# Spec Delta

## ADDED Requirements

### Requirement: The last Word is remembered briefly
So that the user can protect it on request (spec `word-learning`), Navpaky SHALL remember the last Word that ended, as it was typed, in the engine's memory only, for at most 2 minutes after it was typed (design decision). A mouse click or a focus change SHALL NOT forget it, because opening the quick panel causes both. Remembering it MUST NOT write it to a file, a log, the clipboard or a window; the opt-in word-analysis log (spec `statistics-and-diagnostics`) keeps its own rules.

#### Scenario: Opening the quick panel
- **WHEN** the user types "ntcn" and clicks the tray icon
- **THEN** the current Word is empty and "ntcn" is still the last Word

#### Scenario: Two minutes
- **WHEN** more than 2 minutes have passed since the user typed the last Word
- **THEN** no last Word is remembered

#### Scenario: Keys in the quick panel
- **WHEN** the user types "ntcn", opens the quick panel and moves through it with Tab and Space
- **THEN** "ntcn" is still the last Word

### Requirement: An uncertain last Word is forgotten
Navpaky SHALL forget the last Word as soon as it can no longer know that it is the last one: focus moved to a Password Field or to a window with higher privileges, a key was typed that Navpaky does not keep because the focus was unknown or not confirmed, input was lost, or a newer Word ended that cannot be read in one Layout.

#### Scenario: Password Field
- **WHEN** the user types "ntcn" and then moves to a password box
- **THEN** no last Word is remembered

#### Scenario: Newer Word in two Layouts
- **WHEN** the user types "ntcn" and Space, then a Word during which the Layout changes, and Space
- **THEN** no last Word is remembered, and "ntcn" is not offered in its place
