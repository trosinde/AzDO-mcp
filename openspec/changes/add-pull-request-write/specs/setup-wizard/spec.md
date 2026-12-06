## MODIFIED Requirements

### Requirement: Step per project
Each project step SHALL show the effective rights and let the user set the "Short name" (prefilled with the suggestion, rules shown below the field, preview "How to address it: “open bugs in <short name>”"), "Default project", "Write switch" and a mode per tool group (Read work items, Write work items, Git, Write pull requests, Pipelines, Test, Planning).

#### Scenario: Alias clash
- **WHEN** the short name "SHOP" is already used by another project
- **THEN** "Next" is blocked with "Short name “SHOP” is already in use"

#### Scenario: Suggestion and preview
- **WHEN** the project step for "Demo Project One" opens
- **THEN** the field holds `DPO` and the preview reads "How to address it: “open bugs in DPO”"

#### Scenario: Invalid short name blocks
- **WHEN** the user enters `Demo Project`
- **THEN** "Next" is blocked and the rule text is shown in red
