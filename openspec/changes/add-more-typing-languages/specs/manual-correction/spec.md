## MODIFIED Requirements

### Requirement: Each earlier Word counts as one Manual Correction
Statistics and word learning (spec `word-learning`, rare words included) SHALL treat each Correction of an earlier Word as a Manual Correction of that Word alone, and its Undo as an Undo of that Word alone.

#### Scenario: Two presses
- **WHEN** statistics are on and the user corrects "vbh" and then the earlier "ghbdtn"
- **THEN** two Manual Corrections are counted

#### Scenario: Earlier rare word
- **WHEN** the user corrects an earlier Word to a rare word that Auto Correction would only defer
- **THEN** that word becomes a Learned Word
