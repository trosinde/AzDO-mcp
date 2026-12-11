## ADDED Requirements

### Requirement: User interface language
All texts the Manager shows (window titles, navigation, labels, buttons, hints, footnotes, dialogs, tray menu,
notifications) and all texts the MCP server returns to the AI client (tool descriptions, errors, notes, server
instructions) SHALL be English, using the terms short name, write switch, Allowed / Ask / Blocked, read / write,
yes / no, approval, Discover projects and Rescan. The Manager SHALL use the culture `en-US` and show dates as
`yyyy-MM-dd`.

#### Scenario: Navigation in English
- **WHEN** the main window opens
- **THEN** the navigation shows "Overview", "Connections & PATs", "MCP clients", "Tools & permissions" and "Log"

#### Scenario: Server error in English
- **WHEN** a tool is called with a short name that is not configured
- **THEN** the tool result reads "Unknown short name “X”. Configured: …"

#### Scenario: Screenshots show the real UI
- **WHEN** the manual and README pictures are rendered with `tools/Screenshots`
- **THEN** every picture is a rendering of the real WPF view with placeholder data only
