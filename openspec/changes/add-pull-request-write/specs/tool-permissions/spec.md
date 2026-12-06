## MODIFIED Requirements

### Requirement: Safe defaults
Without a saved configuration, all read groups (Read work items, Git, Pipelines, Test, Planning) SHALL be "Allowed" and all write groups (Write work items, Write pull requests) "Ask". New projects SHALL start with the write switch off. The System group (list_projects, ping) SHALL always be "Allowed" and SHALL NOT be configurable.

#### Scenario: Fresh install
- **WHEN** no permission file exists
- **THEN** `create_work_item` and `create_pull_request` require approval and `get_work_item` does not

#### Scenario: New project cannot write
- **WHEN** a project was just set up with defaults
- **THEN** write tools for it are blocked until its write switch is turned on

#### Scenario: Existing configuration gains Pipelines
- **WHEN** a saved permission file has no entry for the Pipelines group
- **THEN** the Pipelines group is "Allowed"

#### Scenario: Existing configuration gains Write pull requests
- **WHEN** a saved permission file has no entry for the group "Write pull requests"
- **THEN** `create_pull_request` requires approval

### Requirement: Per-connection exceptions
A project with its write switch off SHALL treat all write tools as "Blocked". A tool group whose area has the effective read value "no" in a project SHALL be "Blocked" there; write tools SHALL be "Blocked" when the effective Write value of their group's area is "no" (Work Items for "Write work items", Code for "Write pull requests"). The values "n/a" and "?" SHALL NOT restrict. A project marked not visible SHALL reject every call with "no access".

#### Scenario: Write access off
- **WHEN** project OPS has its write switch off and `update_work_item` is called with `project="OPS"`
- **THEN** the call is rejected with "Blocked for OPS" and nothing is sent to Azure DevOps

#### Scenario: Missing scope
- **WHEN** SHOP's effective Test read is "no"
- **THEN** `get_test_runs` with `project="SHOP"` is rejected with "403 scope missing" without calling Azure DevOps

#### Scenario: Read-only project
- **WHEN** OPS's Work Items Write is "no" and its write switch is on
- **THEN** the tools of "Write work items" stay blocked for OPS

#### Scenario: Untestable write does not block
- **WHEN** MUSTERLAB's Work Items Write is "n/a" (Security API unavailable) and its write switch is on
- **THEN** write tools follow their mode for MUSTERLAB and Azure DevOps decides on the request

#### Scenario: Code write no
- **WHEN** SHOP's effective Code write is "no" and its write switch is on
- **THEN** `create_pull_request` is blocked for SHOP while `update_work_item` follows its mode
