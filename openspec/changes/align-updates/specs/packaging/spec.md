## MODIFIED Requirements

### Requirement: Updates
The installed Manager SHALL check for updates at start, every six hours while it runs and on request, show the status
in the footer ("Updates: up to date", "Update available", "Updates: not configured"), and apply an update only after
the user confirms. Without `update.json` the source SHALL be the GitHub releases of `trosinde/AzDO-mcp`;
`"source": ""` SHALL turn updates off. A prerelease installation (version with `-`) SHALL also consider prereleases; a
regular installation SHALL NOT. Running server instances SHALL be asked to exit gracefully before the swap, and the
Manager SHALL restart in the tray.

#### Scenario: Update available
- **WHEN** a newer release is found
- **THEN** the footer shows "Update available" and clicking it offers "Update now"

#### Scenario: No setup needed
- **WHEN** the Manager was installed with the setup and no `update.json` exists
- **THEN** it checks the GitHub releases of `trosinde/AzDO-mcp`

#### Scenario: Release while the Manager runs
- **WHEN** the Manager has been running for a day and a newer release appears
- **THEN** within six hours the footer shows "Update available", and nothing is installed until the user confirms

#### Scenario: Release candidate follows release candidates
- **WHEN** 2.1.0-rc.1 is installed and 2.1.0-rc.2 is released
- **THEN** 2.1.0-rc.2 is offered; with 2.0.0 installed it is not
