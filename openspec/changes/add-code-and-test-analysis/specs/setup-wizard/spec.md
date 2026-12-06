## MODIFIED Requirements

### Requirement: Step Projects
The step SHALL list all discovered projects with checkbox, name, the effective read and write values for Work Items, Code, Pipelines, Test and Iterations, and status ("new", "already set up"), with filters "All projects", "New only", "Already set up" and "Select all". New projects with at least one area whose read is not "no" SHALL be preselected; already configured projects SHALL be shown but not selectable.

#### Scenario: Preselection
- **WHEN** Archiv-2019 has read "no" in every area and Sandbox has Code read "yes"
- **THEN** Sandbox is preselected and Archiv-2019 is not

### Requirement: Step per project
Each project step SHALL show the effective rights and let the user set the "Short name" (prefilled with the suggestion, rules shown below the field, preview "How to address it: “open bugs in <short name>”"), "Default project", "Write switch" and a mode per tool group (Read work items, Write work items, Git, Pipelines, Test, Planning).

#### Scenario: Alias clash
- **WHEN** the short name "SHOP" is already used by another project
- **THEN** "Next" is blocked with "Short name “SHOP” is already in use"

#### Scenario: Suggestion and preview
- **WHEN** the project step for "Demo Project One" opens
- **THEN** the field holds `DPO` and the preview reads "How to address it: “open bugs in DPO”"

#### Scenario: Invalid short name blocks
- **WHEN** the user enters `Demo Project`
- **THEN** "Next" is blocked and the rule text is shown in red
