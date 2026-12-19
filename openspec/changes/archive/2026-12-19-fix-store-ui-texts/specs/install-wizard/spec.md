## MODIFIED Requirements

### Requirement: No install beside the Store copy
Before it installs, the wizard SHALL check whether the current user has the Microsoft Store copy of Navpaky. When it finds one, the wizard SHALL NOT install, SHALL say that Navpaky can't have two installed copies, and SHALL tell the user to remove the Microsoft Store copy in Windows Settings first, warning that removing it deletes its settings, word lists and statistics. It SHALL offer "Keep my settings and word lists", selected by default, and buttons to open that page and to close. The window SHALL show its check box label and its buttons whole in every UI language.

#### Scenario: Store copy present
- **WHEN** the user has the Store copy and runs the wizard
- **THEN** the wizard shows the explanation before any install page, and installs nothing

#### Scenario: Store copy removed later
- **WHEN** the user closes the page and runs the wizard after removing the Store copy
- **THEN** the wizard installs as usual

#### Scenario: Ukrainian labels fit
- **WHEN** the wizard's UI language is Ukrainian and it shows this window
- **THEN** the check box label and the "Відкрити «Установлені програми»" button show their whole text
