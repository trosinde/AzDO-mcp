# Tasks

## 1. Code

- [x] 1.1 `AiMarking.Code/Description/CheckLength/Strip/Read`, `ReadMarking` (D1–D3). Verify: `AiMarkingTests` in `PullRequestWriteTests.cs`
- [x] 1.2 `create_pull_request`: length check first, code instead of block. Verify: `PullRequestWriteTests`
- [x] 1.3 `aiMarking` in `get_pull_requests` / `get_pull_request`, `groupBy=aiLevel`. Verify: `GitAnalysisToolTests.Ai_marking_is_read_from_the_list_and_grouped`

## 2. Docs

- [x] 2.1 Manual chapter 7. Verify: `ManualCompletenessTests`
- [x] 2.2 `openspec validate --all --strict`, CI green, pull request #16
- [ ] 2.3 Owner: create a pull request on the real Azure DevOps Server, check the code in the description and `aiMarking` in `get_pull_requests`
