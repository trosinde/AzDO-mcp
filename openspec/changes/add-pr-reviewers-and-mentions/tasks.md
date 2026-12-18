# Tasks

- [x] 1.1 Identity lookup and mentions (D1, D3). Verify: `PullRequestWriteTests.Mentions_*`, `Unknown_mention_creates_nothing`
- [x] 1.2 `add_pull_request_reviewers` (D2). Verify: `PullRequestWriteTests.Reviewers_*`, `Ambiguous_or_unknown_reviewer_adds_nobody`
- [x] 1.3 Approval texts, tool count 34, manual chapters 6 and 7. Verify: `ToolTests`, `ManualCompletenessTests`, CI build
- [x] 1.4 `openspec validate --all --strict`, CI green, pull request #18
- [ ] 1.5 Owner (GitHub Copilot, real server): add a reviewer by mail and by name; create or update a pull request with `@{Name}` and check the notification
