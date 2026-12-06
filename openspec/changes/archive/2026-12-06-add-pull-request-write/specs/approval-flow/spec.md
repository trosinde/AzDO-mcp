## ADDED Requirements

### Requirement: Pull request approval
For `create_pull_request` in mode "Ask", the approval request SHALL have the title "<client> wants to create a pull request in <short name>" and a summary with repository, source and target branch, title, draft flag, linked work items and the AI marking of the commits found before creation (level, commit counts, models). The title and description of the pull request SHALL appear only in the approval window, never in the audit log.

#### Scenario: Approval shows the marking
- **WHEN** Claude Code calls `create_pull_request` in SHOP for `feature/retry` → `main` whose commits are one `generated` and one `assisted`
- **THEN** the approval window shows "Claude Code wants to create a pull request in SHOP" and a summary containing "feature/retry → main" and "AI-Generated (2 commits: generated 1, assisted 1)"

#### Scenario: Denied
- **WHEN** the user clicks "Deny"
- **THEN** no pull request is created and no label or description is written
