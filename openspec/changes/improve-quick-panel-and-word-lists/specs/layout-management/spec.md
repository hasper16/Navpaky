# Spec Delta

## ADDED Requirements

### Requirement: Switch a window to a chosen Layout
On request Navpaky SHALL switch the window the user typed in, which need not be in front, to any installed Layout the user names. When that Layout is no longer installed or Windows refuses the request, Navpaky SHALL keep showing the window's real Layout.

#### Scenario: Chosen Layout
- **WHEN** English (US), Russian and Ukrainian are installed, Notepad uses English (US), and the user asks for Ukrainian
- **THEN** Notepad's Layout becomes Ukrainian without passing through Russian

#### Scenario: Layout removed meanwhile
- **WHEN** the user asks for a Layout that was just removed in Windows Settings
- **THEN** the window keeps its Layout and Navpaky shows that one
