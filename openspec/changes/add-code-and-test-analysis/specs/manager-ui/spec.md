## MODIFIED Requirements

### Requirement: Overview project table
The table "Connection / project" SHALL show PAT expiry and status per connection and, per project below it, the effective read and write values for Work Items, Code, Pipelines, Test and Iterations, and a status text.

#### Scenario: Full-access PAT
- **WHEN** a project can write work items and the PAT has full access
- **THEN** Code, Pipelines, Test and Iterations show read "yes" and Write "n/a", and no cell is yellow

### Requirement: Connection test panel
The panel "Connection test" SHALL show "Test connection", the test results, "PAT scope (applies to all projects)" as a grid with the columns "Read" and "Write" per area, the footnote "Write is checked for work items only (probe without creating anything); for code, pipelines, test and iterations this is not possible without a real write (n/a)." and "Discover projects".

#### Scenario: Discover projects
- **WHEN** the user clicks "Discover projects" for a saved connection
- **THEN** the setup wizard opens at the step "Projects"

#### Scenario: Scope grid
- **WHEN** the test ran with a full-access PAT
- **THEN** the grid shows Work Items "yes"/"yes" and Code, Pipelines, Test, Iterations "yes"/"n/a"
