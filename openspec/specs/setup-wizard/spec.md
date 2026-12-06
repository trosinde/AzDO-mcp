# setup-wizard Specification

## Purpose
Guides the user from collection URL and PAT to fully configured projects in one pass, one step per project, so rules can still be set per project.

## Requirements

### Requirement: Wizard steps
The Manager SHALL offer a setup wizard with the steps "Connection", "Projects", one step "Project k of n" per selected project, and "Summary". A step indicator SHALL show the current step; "Back" SHALL keep all inputs.

#### Scenario: Back keeps input
- **WHEN** the user goes from project step 2 back to step 1 and forward again
- **THEN** the values entered in both steps are unchanged

### Requirement: Step Connection
For a new connection the first step SHALL ask for server type, connection name, collection URL, PAT ("Create PAT ↗"), "PAT valid until" and "Reminder", and SHALL offer "Test connection" showing login, API version and the PAT scope per area. "Next" SHALL be possible only after a successful test. For an existing connection the wizard SHALL start at "Projects".

#### Scenario: Test required
- **WHEN** the connection test has not succeeded
- **THEN** "Next" is disabled

### Requirement: Step Projects
The step SHALL list all discovered projects with checkbox, name, the effective read and write values for Work Items, Code, Pipelines, Test and Iterations, and status ("new", "already set up"), with filters "All projects", "New only", "Already set up" and "Select all". New projects with at least one area whose read is not "no" SHALL be preselected; already configured projects SHALL be shown but not selectable.

#### Scenario: Preselection
- **WHEN** Archiv-2019 has read "no" in every area and Sandbox has Code read "yes"
- **THEN** Sandbox is preselected and Archiv-2019 is not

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

### Requirement: Project step defaults
In a project step, read groups SHALL start as Allowed, write groups as Ask and the Write switch off. Groups whose area has read "no" SHALL show "no access" and be locked to Blocked.

#### Scenario: Locked group
- **WHEN** a project's Test read is "no"
- **THEN** the Test group shows "no access" and cannot be set to Allowed

### Requirement: Write switch availability
The Write switch SHALL be disabled only when the effective Work Items Write is "no", with the reason ("PAT without write permission" or "no project permission to edit"); when it is "n/a" or "?" it SHALL be enabled with the hint "Write permission not testable – Azure DevOps decides when writing".

#### Scenario: No write right
- **WHEN** a project's Work Items Write is "no" because of the PAT
- **THEN** the Write switch is off and disabled with the hint "PAT without write permission"

#### Scenario: Write right not testable
- **WHEN** a project's Work Items Write is "n/a"
- **THEN** the Write switch can be switched on and shows "Write permission not testable – Azure DevOps decides when writing"

### Requirement: Skip remaining projects
"Rest with default" SHALL apply the defaults to all remaining project steps and go to the summary.

#### Scenario: Skip
- **WHEN** the user is at project 2 of 5 and clicks "Rest with default"
- **THEN** projects 3–5 get the defaults and the summary is shown

### Requirement: Summary and apply
The summary SHALL list every selected project with alias, effective rights, Write switch and changed modes, and "Apply (N projects)" SHALL store the connection (PAT once, encrypted), the projects and only those modes the user changed from the inherited value, in one atomic save. Running servers SHALL reload afterwards.

#### Scenario: Unchanged defaults are not frozen
- **WHEN** the user keeps all defaults for Sandbox and later changes the global mode of Git to Ask
- **THEN** Git in Sandbox asks too

#### Scenario: PAT stored once
- **WHEN** three projects of one collection are applied
- **THEN** exactly one encrypted PAT file exists for that connection

### Requirement: Rescan view
"Rescan" SHALL show the rescan diff in groups "Newly visible" (checkbox = set up, with read/write per area), "No longer visible" (kept, with "Remove …"), "Permissions changed (old → new)" listing each changed value as "<Area> <Read|Write>: old → new", and "Unchanged", and "Apply changes" SHALL run the project steps for the checked new projects before applying.

#### Scenario: New project in rescan
- **WHEN** MUSTERLAB-Docs is checked under "Newly visible" and the user clicks "Apply changes"
- **THEN** the project step for MUSTERLAB-Docs is shown before anything is saved

#### Scenario: Changed value shown per column
- **WHEN** OPS's Work Items Write changed from "yes" to "no"
- **THEN** "Permissions changed" lists OPS with "Work Items write: yes → no"

#### Scenario: Remove only on request
- **WHEN** the user clicks "Remove …" for QA-Automation and confirms
- **THEN** only QA-Automation and its project settings are removed
