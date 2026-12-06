## MODIFIED Requirements

### Requirement: Effective right on project rows
On project rows of "Tools & permissions", "Effective permission" SHALL show the value the group needs (read of its area for read groups, Write of its area for write groups: Work Items for "Write work items", Code for "Write pull requests") and, when it is "no", the reason in the hint. The project rows of every write group SHALL show the project's write switch.

#### Scenario: Effective right of a write group
- **WHEN** OPS's Work Items Write is "no" because of the PAT
- **THEN** OPS's row under "Write work items" shows a red "no" and the hint "PAT without write permission"

#### Scenario: Write switch under Write pull requests
- **WHEN** the page shows the project rows of "Write pull requests"
- **THEN** each row shows the project's write switch, and turning it off also blocks the tools of "Write work items" for that project
