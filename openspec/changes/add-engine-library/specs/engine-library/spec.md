# Spec Delta

## Purpose

Lets a program that is not written in .NET, such as the macOS or the Linux app, use Navpaky's engine through a C interface, with the same Decisions as the Windows app.

## ADDED Requirements

### Requirement: Library for each system
Navpaky's engine SHALL be available as a shared library for Windows (x64), Linux (x64) and macOS (arm64 and x64) that a C program can load on a machine without the .NET runtime.

#### Scenario: Called from C
- **WHEN** a C program built against the published header loads the library on each system, installs English (US) and Russian, and sends the keys of "ghbdtn" and a held Space
- **THEN** the library asks it to replace "ghbdtn" with "привет"

### Requirement: Same Decisions as the Windows app
For the same settings, word lists and events, the library SHALL return the same actions in the same order as the engine of the Windows app.

#### Scenario: A Correction and its Undo
- **WHEN** a host sends the events of a Correction, its finished replacement and an Undo
- **THEN** the library returns the replacement, the Layout Switch, the reverse replacement and the switch back, as the engine does

#### Scenario: Typed with AltGr or a dead key
- **WHEN** a host sends a Key Map with AltGr texts, Caps Lock texts and dead keys, and a Word typed with them
- **THEN** the Word gets the same Renderings as in the engine

### Requirement: Interface version
The library SHALL report the version of its interface as a number that the header also states. The number SHALL change whenever a host built for the earlier interface could no longer work with the library.

#### Scenario: Versions match
- **WHEN** a host asks a library built with the same header for its version
- **THEN** it gets the number in the header

### Requirement: State a host needs between events
Every answer SHALL tell the host which Trigger Keys to hold back now, whether Auto Correction applies or why not, whether there is a last Word to leave alone, when the engine next needs to be told the time, and the active Languages.

#### Scenario: Trigger Key to hold
- **WHEN** focus moves from a text field to a Password Field
- **THEN** the answer names no Trigger Key to hold and gives the Password Field as the reason

#### Scenario: Time to forget
- **WHEN** a Word ends
- **THEN** the answer gives the time by which the host must report that time passed, so that the engine forgets the Word

### Requirement: Keys named by position
A key SHALL be named by its position, as the number that position has in scan code set 1, whatever the system. The reference SHALL give the number of each letter, digit, punctuation and Space key for macOS and Linux.

#### Scenario: Same position on each system
- **WHEN** the key labelled "G" on a US keyboard is pressed on Windows, Linux or macOS
- **THEN** each host sends the number 34 for it

### Requirement: Layouts named by the host
A host SHALL name a Layout by any non-empty text of its own that is unique among its Layouts, and by the Language it types. The library SHALL use that text in every answer. A Layout of no Language that Navpaky recognises SHALL take part in Layout Switches but not in Corrections.

#### Scenario: Two Layouts of one Language
- **WHEN** a host installs English and two Russian Layouts with different names and a Word is corrected to Russian
- **THEN** the answer names the Russian Layout whose Key Map gave the Rendering

#### Scenario: Language not recognised
- **WHEN** a host installs a Layout without a Language
- **THEN** the Hotkey can switch to it and no Word is corrected to it

### Requirement: Applications named by one text
A host SHALL name the focused application by one text, such as a bundle identifier or the path of its program. Auto Correction SHALL be off in an application whose text is among the Excluded Apps, without regard to case.

#### Scenario: Excluded App
- **WHEN** the Excluded Apps hold the focused application's bundle identifier or program path
- **THEN** the answer says that Auto Correction is off because of the Excluded App

### Requirement: Length to erase
A request to replace text SHALL give the number of characters to erase as the user sees them, so that one Backspace removes one of them, whatever the host's language counts as a character.

#### Scenario: Character made of two code points
- **WHEN** the text to replace ends in a letter followed by a combining mark
- **THEN** the two count as one character to erase

### Requirement: Invalid input changes nothing
When an event or the starting data is not valid, the library SHALL return an error status and no answer, and SHALL leave the engine as it was. Unknown message types, unknown fields, missing fields and values out of range are not valid.

#### Scenario: Damaged event in the middle of a Word
- **WHEN** a host sends half a Word, an invalid event and the rest of the Word
- **THEN** the invalid event gets the error status and the Word is corrected as if it had not been sent

### Requirement: Failures stay inside the library
No failure inside the library SHALL end the host's process or cross the interface as an exception. After an internal failure the engine SHALL refuse further events with its own status, so that the host creates a new one.

#### Scenario: Internal failure
- **WHEN** handling an event fails inside the engine
- **THEN** that call and every later event for this engine return the failure status, and a new engine works

### Requirement: Memory and lifetime
The library SHALL copy what it needs from the host's data before a call returns. Answers SHALL stay valid until the host frees them through the library. An engine that was destroyed or never existed SHALL be answered with an error status.

#### Scenario: Use after destroy
- **WHEN** a host sends an event to an engine it has destroyed
- **THEN** it gets the status for an unknown engine

### Requirement: One call at a time
A host MAY call an engine from any thread, one call at a time. A call that arrives while another is running for the same engine SHALL be refused with its own status and SHALL change nothing. Different engines SHALL work independently.

#### Scenario: Two threads at once
- **WHEN** a second thread sends an event while the engine handles another
- **THEN** the second call returns the busy status and the first one completes

### Requirement: Typed text stays between host and engine
The library SHALL write nothing to files, the network, standard output or a log. Error statuses SHALL be numbers without any text. Typed text SHALL appear only in the answers that need it: replacements, the word-analysis entry the user turned on, the Word left alone and the word lists.

#### Scenario: Invalid event with text
- **WHEN** an invalid event contains text
- **THEN** the host gets a number, and the library prints nothing

### Requirement: Word lists
A host SHALL be able to start an engine with Protected Words and Learned Words and to read both lists at any time. The library SHALL tell the host when they changed and SHALL NOT store them itself.

#### Scenario: Lists survive a restart
- **WHEN** a host reads the lists after an Undo protected a Word and starts a new engine with them
- **THEN** the new engine keeps that Word as typed

### Requirement: Speed
After the first Word, a key SHALL be answered in less than 1 ms and a Trigger Key that ends a Word in less than 5 ms, both as medians over a run of typing (design decision; the second is the limit of the Windows app).

#### Scenario: Typing
- **WHEN** the C program types 1,000 Words
- **THEN** both medians are below their limits
