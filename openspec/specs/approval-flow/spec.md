# approval-flow Specification

## Purpose
Defines how a tool call in mode "Ask" is shown to the user and approved or denied, and how server instances and the Manager talk to each other.

## Requirements

### Requirement: Local user-only channel
Server instances and the Manager SHALL communicate over a Named Pipe whose name contains the current user's SID and whose ACL allows only the current user. No network port SHALL be opened.

#### Scenario: Other user cannot connect
- **WHEN** a process of another Windows user tries to open the pipe
- **THEN** access is denied

### Requirement: Approval request
For a call in mode "Ask" the server SHALL send the Manager a request with client name, tool, connection, work item ID (if any) and a short German change summary (for example "Status Active → Resolved, Priority 2 → 1"), and SHALL wait for the answer before calling Azure DevOps.

#### Scenario: Approved
- **WHEN** the user clicks "Allow"
- **THEN** the call is executed and logged as OK (or its error)

#### Scenario: Denied
- **WHEN** the user clicks "Deny"
- **THEN** the tool returns an error "Denied by the user" and the record result is "denied"

#### Scenario: Pending shown in log
- **WHEN** a request waits for an answer
- **THEN** the protocol shows the call with result "waiting for approval"

### Requirement: Approval timeout
A request without an answer SHALL be denied after 2 minutes.

#### Scenario: No answer
- **WHEN** 2 minutes pass without a decision
- **THEN** the call is denied with "No answer – denied" and the pending notification is withdrawn

### Requirement: Manager not running
If the Manager cannot be reached, calls in mode "Ask" SHALL be denied immediately with a message telling the user to start the AzDO MCP Manager. Calls in mode "Allowed" SHALL work without the Manager.

#### Scenario: Manager closed
- **WHEN** the Manager is not running and `update_work_item` (Ask) is called
- **THEN** the call is denied with "AzDO MCP Manager not running – approval not possible"

### Requirement: Instance registration
Each server instance SHALL register with the Manager (client name, process ID, start time, last call) when the Manager is reachable and re-register when the Manager starts later.

#### Scenario: Manager started after client
- **WHEN** the Manager starts while two server instances run
- **THEN** within 10 seconds the Manager shows both instances as active clients

### Requirement: Pause and reload
The Manager SHALL be able to pause all server instances ("Stop") – every tool call is then rejected with "Paused by the user" – resume them, and make them reload configuration ("Restart").

#### Scenario: Paused
- **WHEN** the user clicks "Stop" and a client calls `get_work_item`
- **THEN** the call is rejected with "Paused by the user" until the user resumes

### Requirement: Pull request approval
For `create_pull_request` in mode "Ask", the approval request SHALL have the title "<client> wants to create a pull request in <short name>" and a summary with repository, source and target branch, title, draft flag, linked work items and the AI marking of the commits found before creation (level, commit counts, models). The title and description of the pull request SHALL appear only in the approval window, never in the audit log.

#### Scenario: Approval shows the marking
- **WHEN** Claude Code calls `create_pull_request` in SHOP for `feature/retry` → `main` whose commits are one `generated` and one `assisted`
- **THEN** the approval window shows "Claude Code wants to create a pull request in SHOP" and a summary containing "feature/retry → main" and "AI-Generated (2 commits: generated 1, assisted 1)"

#### Scenario: Denied
- **WHEN** the user clicks "Deny"
- **THEN** no pull request is created and no label or description is written
