# Tasks

## 1. Write groups

- [ ] 1.1 Add `ToolGroup.PullRequestsWrite` ("Write pull requests", area Code) and `ToolGroup.IsWrite()`; key default mode, write switch and the effective write check on write groups. Verify: `PullRequestWriteTests.Write_group_defaults_to_ask`, `PullRequestWriteTests.Write_switch_blocks_pull_requests`, `PullRequestWriteTests.Code_write_no_blocks`
- [ ] 1.2 Manager: write switch, effective right and labels for every write group on "Tools & permissions"; the group in the setup wizard. Verify: `ManagerTests` stay green, `PullRequestWriteTests.Permissions_page_shows_write_switch_for_pull_requests`

## 2. Tool

- [ ] 2.1 `AiMarking`: trailer parser and aggregation (D3, D4). Verify: `AiMarkingTests`
- [ ] 2.2 `create_pull_request`: default target branch, missing source branch, existing active pull request, draft, work items, commit preview, exact commits after creation, label, description block. Verify: `PullRequestWriteTests`
- [ ] 2.3 Approval title and summary. Verify: `PullRequestWriteTests.Approval_shows_ai_marking`

## 3. Docs

- [ ] 3.1 Manual chapters "Tools" and "Permissions and approvals", README tool count, `CLAUDE.md`. Verify: `ManualCompletenessTests`
- [ ] 3.2 `openspec validate --all --strict`
- [ ] 3.3 Try against a real Azure DevOps Server: preview equals the pull request's commits, label set (owner)
