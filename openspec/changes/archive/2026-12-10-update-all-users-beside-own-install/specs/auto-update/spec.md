## MODIFIED Requirements

### Requirement: Versions that allow removal
Navpaky SHALL offer and start the removal only when the version in the all-users install's files is the same as or newer than the per-user install's. If either version can't be read, it SHALL offer nothing. This keeps an older version from taking over newer data through this flow. When the all-users install is older, Navpaky SHALL show the window in "Explain an older all-users install" instead of the offer.

#### Scenario: Same or newer
- **WHEN** both installs have version 0.2.0, or the per-user one has 0.2.0 and the all-users one 0.3.0
- **THEN** the removal can be offered

#### Scenario: Older all-users install
- **WHEN** the per-user install has version 0.3.0 and the all-users one 0.2.0
- **THEN** nothing is offered or removed until the all-users install has caught up, and the window that explains this can appear

#### Scenario: Version can't be read
- **WHEN** the version of either install can't be read
- **THEN** neither the offer nor the window appears

## ADDED Requirements

### Requirement: Explain an older all-users install
When Navpaky detects two installs under the same conditions as for the offer, but the all-users install is older, it SHALL show a window instead of the offer, at the same time and with the same 7-day wait as the offer (see "When the offer appears"), and it SHALL stay out of the way as the offer does (see "Offer stays out of the way"). Nothing SHALL be removed from this window.

#### Scenario: Per-user copy newer
- **WHEN** Navpaky starts from the per-user install of 0.3.0 beside an all-users install of 0.2.0, the other conditions for the offer are met and no wait is set
- **THEN** after 30 seconds the window appears without taking focus, and no removal is offered

### Requirement: Text of the older-install window
The window for an older all-users install SHALL say that the copy for all users is older, so removal can't be offered yet; that updating it needs the new version, the install wizard with "For all users", "Use previous settings" if the wizard offers it, and an administrator's approval; and that after the update and the next start Navpaky can offer to remove the user's copy.

#### Scenario: What the window says
- **WHEN** the window for an older all-users install appears
- **THEN** it names "For all users", "Use previous settings" and the administrator's approval, and says that the removal can be offered after the update and the next start

### Requirement: Buttons of the older-install window
The window for an older all-users install SHALL have "Get the new version" and "Not now". "Get the new version" SHALL open the fixed releases page and SHALL start no update and set no wait. "Not now", or closing the window, SHALL set the same 7-day wait as the offer.

#### Scenario: Get the new version
- **WHEN** the user presses "Get the new version"
- **THEN** the releases page opens in the browser, and no wait is set

#### Scenario: Page can't be opened
- **WHEN** the user presses "Get the new version" and the page can't be opened
- **THEN** the window stays open

#### Scenario: Not now
- **WHEN** the user chooses "Not now" or closes the window, and either install starts within 7 days
- **THEN** neither the window nor the offer appears

#### Scenario: After the update
- **WHEN** the all-users install has been updated to the per-user version or a newer one, and Navpaky starts with no wait set, no Welcome window due or open, and the other conditions for the offer met
- **THEN** the removal offer appears instead of the window
