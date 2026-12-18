# Tasks

- [x] 1.1 Identity lookup and mentions by account name only (D1, D3). Verify: `PullRequestWriteTests.Mentions_*`, `Unknown_mention_creates_nothing`
- [x] 1.2 `add_pull_request_reviewers` by account name (D2). Verify: `PullRequestWriteTests.Reviewers_are_added_by_account_name`, `Partial_or_unknown_account_adds_nobody`
- [ ] 1.3 `find_identities`, domain check. Verify: `PullRequestWriteTests.Find_identities_lists_the_accounts_of_a_name`, `Account_with_domain_picks_the_right_one_and_never_the_admin_account`
- [ ] 1.4 Approval texts, tool count 35, manual chapters 6 and 7. Verify: `ToolTests`, `ManualCompletenessTests`, CI build
- [ ] 1.5 `openspec validate --all --strict`, CI green, pull request #18
- [ ] 1.6 Owner (GitHub Copilot, real server): `find_identities` with a name that has an admin account; add a reviewer by account; create or update a pull request with `@{DOMAIN\account}` and check the notification; a display name gives an error
