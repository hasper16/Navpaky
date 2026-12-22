# Spec Delta

## ADDED Requirements

### Requirement: Welcome offers every interface language
When the welcome window asks the interface language, it SHALL offer "Same as Windows" and every interface language (spec localization), each by its own name, and SHALL switch its own texts at once.

#### Scenario: Pick Italian in Welcome
- **WHEN** the welcome window opens in English and the user picks Italiano on step 1
- **THEN** the welcome window shows Italian at once
