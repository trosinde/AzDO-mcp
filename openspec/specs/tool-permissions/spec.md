# tool-permissions Specification

## Purpose
Lets the user control which Azure DevOps tools an AI client may run, and whether it must ask first, per tool group, tool and connection.

## Requirements

### Requirement: Permission modes
Modes "Allowed", "Ask" and "Blocked" SHALL be settable on four levels: Group, Tool, Connection and Project; on the Connection and Project levels per group or per tool. The deepest level that has a mode SHALL apply, in this order (deepest first): project+tool, project+group, connection+tool, connection+group, tool, group, default.

#### Scenario: Tool inherits group mode
- **WHEN** group "Git" is "Allowed" and `get_commits` has no own mode
- **THEN** `get_commits` runs without approval

#### Scenario: Tool overrides group
- **WHEN** group "Write work items" is "Ask" and `add_work_item_comment` is "Allowed"
- **THEN** adding a comment runs without approval while `update_work_item` still asks

#### Scenario: Project overrides tool
- **WHEN** `update_work_item` is "Ask" and project MUSTERLAB sets "Allowed" for it
- **THEN** `update_work_item` in MUSTERLAB runs without approval and still asks in SHOP

### Requirement: Safe defaults
Without a saved configuration, all read groups (Read work items, Git, Test, Planning) SHALL be "Allowed" and all write tools "Ask". New projects SHALL start with the write switch off. The System group (list_projects, ping) SHALL always be "Allowed" and SHALL NOT be configurable.

#### Scenario: Fresh install
- **WHEN** no permission file exists
- **THEN** `create_work_item` requires approval and `get_work_item` does not

#### Scenario: New project cannot write
- **WHEN** a project was just set up with defaults
- **THEN** write tools for it are blocked until its write switch is turned on

### Requirement: Per-connection exceptions
A project with its write switch off SHALL treat all write tools as "Blocked". A tool group whose area has the effective read value "no" in a project SHALL be "Blocked" there; write tools SHALL be "Blocked" when the effective Work Items Write value is "no". The values "n/a" and "?" SHALL NOT restrict. A project marked not visible SHALL reject every call with "no access".

#### Scenario: Write access off
- **WHEN** project OPS has its write switch off and `update_work_item` is called with `project="OPS"`
- **THEN** the call is rejected with "Blocked for OPS" and nothing is sent to Azure DevOps

#### Scenario: Missing scope
- **WHEN** SHOP's effective Test read is "no"
- **THEN** `get_test_runs` with `project="SHOP"` is rejected with "403 scope missing" without calling Azure DevOps

#### Scenario: Read-only project
- **WHEN** OPS's Work Items Write is "no" and its write switch is on
- **THEN** write tools stay blocked for OPS

#### Scenario: Untestable write does not block
- **WHEN** MUSTERLAB's Work Items Write is "n/a" (Security API unavailable) and its write switch is on
- **THEN** write tools follow their mode for MUSTERLAB and Azure DevOps decides on the request

### Requirement: Effective mode order
The effective mode for a call SHALL be the most restrictive of: the mode from the hierarchy, the project write switch, the effective right and visibility. Order of restrictiveness: Blocked > Ask > Allowed. A mode can restrict the effective right, never extend it.

#### Scenario: Most restrictive wins
- **WHEN** a tool is "Allowed" but the project has no access for its area
- **THEN** the call is rejected

### Requirement: Filtered tool listing
`tools/list` SHALL omit tools that are "Blocked" for every configured project. A tool blocked only for some projects SHALL be listed, and its description SHALL name the projects where it is unavailable.

#### Scenario: Group blocked globally
- **WHEN** group "Test" is "Blocked"
- **THEN** `get_test_runs` and `get_test_results` are absent from `tools/list`

#### Scenario: Listing updates
- **WHEN** the user blocks a group while a client is connected
- **THEN** the server sends `notifications/tools/list_changed`

### Requirement: Blocked call handling
A call to a tool that is "Blocked" for the selected project SHALL be rejected with a tool error and logged with result "blocked".

#### Scenario: Call to unlisted tool
- **WHEN** a client calls a globally blocked tool by name
- **THEN** the result is an error "Tool blocked" and an audit record is written
