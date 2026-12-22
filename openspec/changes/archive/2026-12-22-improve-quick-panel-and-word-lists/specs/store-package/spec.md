# Spec Delta

## MODIFIED Requirements

### Requirement: Store submission material
The repository SHALL hold the owner's Store submission steps: the developer account, the name reservation, where the three identity values go, the privacy policy URL, the listing text, and the certification note that explains why Navpaky needs `runFullTrust`. The note SHALL state that typed text never leaves the PC, and that Words are written to disk only in the user's word lists (Protected Words and Learned Words, in the app's own data folder), in the file the user picks when exporting those lists and, when the user turns it on, in the word-analysis log, and that Navpaky sends none of them anywhere.

#### Scenario: Owner prepares a submission
- **WHEN** the owner follows the submission steps with a built `Navpaky.msix`
- **THEN** every field Partner Center asks for has an answer or a link in the steps
