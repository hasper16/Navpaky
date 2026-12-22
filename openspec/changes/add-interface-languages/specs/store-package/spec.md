# Spec Delta

## ADDED Requirements

### Requirement: Package languages
The Store package SHALL declare every interface language in its manifest, Portuguese for both Portugal and Brazil, and SHALL carry the texts of each. Packaging MUST fail and name the language when either is missing. The GitHub package, the portable copy and the install wizard SHALL carry the texts of every interface language too, and the build MUST fail when one is missing.

#### Scenario: Languages in the Store
- **WHEN** the built package's manifest is read
- **THEN** it lists every interface language and no Russian or Belarusian

#### Scenario: A language left out
- **WHEN** a build lacks the Kazakh texts
- **THEN** the build fails and names Kazakh
