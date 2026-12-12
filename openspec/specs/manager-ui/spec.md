# manager-ui Specification

## Purpose
Defines the main window of the AzDO MCP Manager: navigation, the five pages and the shared status colours, following docs/ui-proposal.

## Requirements

### Requirement: Window and navigation
The main window SHALL show the title "AzDO MCP Manager", a left navigation with "Overview", "Connections & PATs", "MCP-Clients", "Tools & permissions", "Log", and in the navigation footer "User installation · no admin" and "v<Version> · Updates: <Status>".

#### Scenario: Navigate
- **WHEN** the user clicks "Log"
- **THEN** the Log page is shown and its navigation entry is marked as current

### Requirement: Status colours
Status SHALL use three colours consistently on every page and in the tray: green (#107C10 / pill #DFF6DD) for OK, yellow (#E3B100 / pill #FFF4CE) for warnings such as "in N days" or "Renew PAT", red (#C42B1C / pill #FDE7E9) for "expired", 401, 403. Colour SHALL never be the only carrier: each pill also has a text.

#### Scenario: Expired PAT everywhere red
- **WHEN** connection OPS has an expired PAT
- **THEN** its pill is red with text "expired" on Overview, in the connection list and its tray dot is red

### Requirement: Right value colours
Rights SHALL be shown green for "yes", red for "no" and neutral grey (#4D4D4D / pill #F0F0F0) for "n/a" and "?"; yellow SHALL NOT be used for a single right value. "n/a" and "?" SHALL have a tooltip ("not testable without a real write", "not checked yet – Rescan").

#### Scenario: Untestable value grey
- **WHEN** Code Write is "n/a"
- **THEN** the cell shows a grey pill "n/a" with the tooltip "not testable without a real write"

### Requirement: Overview page
The page SHALL show the server status pill ("MCP server running" or "MCP server paused"), the buttons "Restart", "Stop" and "+ Connection", four figures (Connections with project count and expiry hint, Tool calls today with writes, Errors (24 h), Open approvals with link), the project table, footnotes ¹ ² as in the UI proposal, and the client list with "active"/"not set up".

#### Scenario: Figures from log
- **WHEN** 12 calls were logged today, 3 of them writing
- **THEN** "Tool calls today" shows 12 and "3 of them writing"

#### Scenario: Migration banner
- **WHEN** a v1 config with plain-text PATs is detected
- **THEN** a red banner "N PATs found in plain text" with "Later" and "Import" is shown; "Import" runs the v1 import grouped per collection

### Requirement: Overview project table
The table "Connection / project" SHALL show PAT expiry and status per connection and, per project below it, the effective read and write values for Work Items, Code, Pipelines, Test and Iterations, and a status text.

#### Scenario: Full-access PAT
- **WHEN** a project can write work items and the PAT has full access
- **THEN** Code, Pipelines, Test and Iterations show read "yes" and Write "n/a", and no cell is yellow

### Requirement: Project status text
The project status SHALL be "writes directly", "writes with approval", "read only · <reason>" (reason: "PAT", "project permission", "write switch off" or "write tools blocked"), "no access" or "no longer visible". When writing is possible but Work Items Write is "n/a" or "?", it SHALL add "· write permission not checked". A tooltip SHALL show how it was derived (PAT, project permission, write switch, mode).

#### Scenario: Project rows
- **WHEN** OPS's Work Items Write is "no" because the user may not edit work items there
- **THEN** its row shows a red Work Items Write cell and "read only · project permission"

#### Scenario: Write switch is the reason
- **WHEN** SHOP's Work Items Write is "yes" and its write switch is off
- **THEN** its status is "read only · write switch off"

### Requirement: Connections & PATs page
The page SHALL show the hint "One connection = one collection with one PAT. You set up its projects with “Discover projects”.", the connection list with projects indented below each connection, and "+ New connection" (starts the setup wizard).

#### Scenario: Projects below their connection
- **WHEN** connection tfs has the projects SHOP and OPS
- **THEN** the list shows tfs with SHOP and OPS indented below it

#### Scenario: New connection
- **WHEN** the user clicks "+ New connection"
- **THEN** the setup wizard opens at the step "Connection"

### Requirement: Connection editor
For the selected connection the page SHALL show server type, "Connection name", Collection URL, PAT field with "Replace" and "Create PAT ↗", "PAT valid until", "Reminder", the box "Projects: N set up" with the last discovery date and "Rescan" and one editable "Short name" per project, "Default project", and the buttons "Remove", "Discard", "Save".

#### Scenario: PAT hidden after save
- **WHEN** a saved connection is opened
- **THEN** the PAT field shows only dots and cannot reveal the value

#### Scenario: PAT erstellen
- **WHEN** the user clicks "Create PAT ↗"
- **THEN** the browser opens the token page of the entered server (`<collection>/_usersSettings/tokens`)

#### Scenario: Unsaved changes
- **WHEN** the user navigates away with unsaved edits
- **THEN** the app asks whether to save or discard

### Requirement: Short name editing
A changed short name SHALL be checked at once against the rules and other projects, and saving a rename SHALL first warn "Prompts with the old short name no longer work afterwards."

#### Scenario: Rename short name
- **WHEN** the user changes OPS to `INF`, clicks "Save" and confirms the warning
- **THEN** the project is saved as `INF`, its permission settings stay attached, and running servers list `INF`

#### Scenario: Legacy alias hint
- **WHEN** a project's stored short name `Demo_Project_One` breaks the rules
- **THEN** the field shows the hint "does not follow the short name rules – suggestion: DPO"

### Requirement: Connection test panel
The panel "Connection test" SHALL show "Test connection", the test results, "PAT scope (applies to all projects)" as a grid with the columns "Read" and "Write" per area, the footnote "Write is checked for work items only (probe without creating anything); for code, pipelines, test and iterations this is not possible without a real write (n/a)." and "Discover projects".

#### Scenario: Discover projects
- **WHEN** the user clicks "Discover projects" for a saved connection
- **THEN** the setup wizard opens at the step "Projects"

#### Scenario: Scope grid
- **WHEN** the test ran with a full-access PAT
- **THEN** the grid shows Work Items "yes"/"yes" and Code, Pipelines, Test, Iterations "yes"/"n/a"

### Requirement: Tools & permissions page
The page SHALL show the subtitle "Levels: group → tool → connection → project. The deepest level that is set applies; the write switch and the effective permission always limit.", an expandable tree with the columns Level, Mode¹, Effective permission², Note; a three-way switch Allowed/Ask/Blocked per row, shown faded when inherited; per project the Write switch; hints "as group" / "as tool" / "as connection" / "Override"; and the footnotes ¹ ² ³ as in the UI proposal.

#### Scenario: Toggle connection chip
- **WHEN** the user sets "Blocked" on the row of connection OPS under "Write work items" and saves
- **THEN** the write tools are blocked for every project of OPS and the row shows "Override"

#### Scenario: Set a project exception
- **WHEN** the user sets "Allowed" for `update_work_item` on project MUSTERLAB and saves
- **THEN** the row shows "Override" and calls in MUSTERLAB no longer ask

#### Scenario: Inherited mode faded
- **WHEN** project SHOP has no own mode for `update_work_item`
- **THEN** its switch shows the inherited mode faded and the hint "as connection"

#### Scenario: Footnote text
- **WHEN** the page is shown
- **THEN** footnote ¹ reads "Allowed = the AI runs it right away · Ask = approval window with Allow/Deny, denied after 2 min without an answer · Blocked = the tool is not offered. Faded mode = inherited from the level above."

### Requirement: Effective right on project rows
On project rows of "Tools & permissions", "Effective permission" SHALL show the value the group needs (read of its area for read groups, Write of its area for write groups: Work Items for "Write work items", Code for "Write pull requests") and, when it is "no", the reason in the hint. The project rows of every write group SHALL show the project's write switch.

#### Scenario: Effective right of a write group
- **WHEN** OPS's Work Items Write is "no" because of the PAT
- **THEN** OPS's row under "Write work items" shows a red "no" and the hint "PAT without write permission"

#### Scenario: Write switch under Write pull requests
- **WHEN** the page shows the project rows of "Write pull requests"
- **THEN** each row shows the project's write switch, and turning it off also blocks the tools of "Write work items" for that project

### Requirement: Log page
The page SHALL list audit records newest first with Zeit, Client, Tool, Verb., Dauer, Result, filters "All connections" and "All results", "Export", and a "Approval required" panel for the selected pending request with remaining time, change summary, "Allow" and "Deny".

#### Scenario: Live update
- **WHEN** a new call is logged while the page is open
- **THEN** it appears at the top within 2 seconds

### Requirement: MCP-Clients page
The page SHALL show "Connect MCP clients", the note that each client starts `azdo-mcp.exe --stdio` itself and PATs stay in the user profile, the program path with the note that it stays the same after updates and "Copy path", and one card per tool: Claude, GitHub Copilot, OpenCode.

#### Scenario: Path shown
- **WHEN** the app runs from the installed location
- **THEN** the path `%LOCALAPPDATA%\AzdoMcp\current\azdo-mcp.exe` is shown with a copy button

#### Scenario: Copy prompt
- **WHEN** the user clicks "Copy prompt" on the OpenCode side while the prompt is folded
- **THEN** the full OpenCode setup prompt is on the clipboard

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

### Requirement: CLI and Desktop toggle
Each tool card SHALL have a toggle between its command-line and desktop side ("Claude Code | Claude Desktop", "Copilot CLI | VS Code", "OpenCode | OpenCode Desktop") with a status dot on each side. It SHALL start on the command-line side and show one side at a time.

#### Scenario: Toggle side
- **WHEN** the user clicks "Claude Desktop" on the Claude card
- **THEN** the card shows the Claude Desktop side with its status, entry and prompt

### Requirement: Content of a side
A side SHALL show its name, "CLI" or "Desktop", the status "set up"/"not set up"/"check", the location, the entry, the actions, the section "Setup prompt" with its target, "Show prompt"/"Hide prompt" and "Copy prompt", and the test question. The prompt text SHALL be folded by default.

#### Scenario: Unfold prompt
- **WHEN** the user clicks "Show prompt"
- **THEN** the prompt text is shown and the button reads "Hide prompt"
