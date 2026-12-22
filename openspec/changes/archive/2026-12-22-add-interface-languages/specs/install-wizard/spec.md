# Spec Delta

## MODIFIED Requirements

### Requirement: Wizard language
The Language page SHALL offer "Same as Windows" and every interface language (spec localization), each by its own name. The choice SHALL switch the wizard's texts at once, without restarting it, and SHALL become the app's interface language, except in the update mode of "Update the all-users install beside your own", where it affects only the wizard. "Same as Windows" SHALL be selected by default. When the wizard finds kept settings, their interface language SHALL be selected instead, so "Use previous settings" with every other default keeps it.

#### Scenario: Switch to English
- **WHEN** the wizard starts on a Ukrainian Windows and the user picks English on the first page
- **THEN** every text of the wizard is in English from then on
- **AND** after the install Navpaky's interface language is English, except in the update mode of "Update the all-users install beside your own", which leaves it as it was

#### Scenario: Keep the default
- **WHEN** the user leaves "Same as Windows" selected
- **THEN** Navpaky's interface language setting after the install is "Same as Windows"

#### Scenario: Language from kept settings
- **WHEN** kept settings from an earlier install chose English and the user runs the wizard on a Ukrainian Windows
- **THEN** English is selected on the Language page, and after the install Navpaky's interface language is English unless the user picked another

#### Scenario: Install in Polish
- **WHEN** the user picks Polski on the first page
- **THEN** every text of the wizard, its errors included, is in Polish from then on
- **AND** after the install Navpaky's interface language is Polish, except in the update mode of "Update the all-users install beside your own", which leaves it as it was
