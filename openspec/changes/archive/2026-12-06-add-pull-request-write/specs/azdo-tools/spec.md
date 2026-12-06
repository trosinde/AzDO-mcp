## MODIFIED Requirements

### Requirement: Tool set and groups
The server SHALL provide 32 tools, each in exactly one of eight groups (Read work items, Write work items, Git, Write pull requests, Pipelines, Test, Planning, System), and SHALL mark every tool of the write groups "Write work items" and "Write pull requests" as writing.

#### Scenario: Group membership is fixed
- **WHEN** the tool catalogue is queried
- **THEN** the groups contain exactly: Read work items = get_work_item, query_by_id, execute_wiql, query_work_items, get_work_items_with_relations, get_linked_work_items, get_work_item_revisions, trace_links; Write work items = create_work_item, update_work_item, add_work_item_comment, update_work_item_comment, add_work_item_relation, add_work_item_attachment; Git = get_repositories, get_commits, get_branches, get_pull_requests, get_pull_request, analyze_pull_requests; Write pull requests = create_pull_request; Pipelines = get_pipelines, get_builds, get_releases; Test = get_test_plans, get_test_runs, get_test_results, analyze_test_results; Planning = get_iterations, get_iteration_capacity; System = list_projects, ping

#### Scenario: Write tools are marked
- **WHEN** the tool catalogue is queried
- **THEN** exactly the tools of "Write work items" and `create_pull_request` are marked as writing

## ADDED Requirements

### Requirement: Pull request creation
`create_pull_request` SHALL create a pull request from a source branch into a target branch of a repository with a title, an optional description, an optional draft flag and optional linked work items. Without a target branch it SHALL use the repository's default branch. It SHALL return the pull request ID, its web URL and the AI marking. It SHALL NOT push, merge, complete, vote or add reviewers.

#### Scenario: Create into the default branch
- **WHEN** `create_pull_request` is called with repository `web`, source branch `feature/retry` and a title, and `web` has the default branch `main`
- **THEN** a pull request `feature/retry` → `main` is created and its ID and URL are returned

#### Scenario: Draft with work items
- **WHEN** `create_pull_request` is called with `draft=true` and `workItemIds=[4711]`
- **THEN** the pull request is created as draft and linked to work item 4711

#### Scenario: Source branch missing
- **WHEN** the source branch does not exist in the repository
- **THEN** the tool returns the error "Branch “feature/retry” not found in web – push it first." and nothing is created

#### Scenario: Active pull request exists
- **WHEN** an active pull request from `feature/retry` into `main` exists
- **THEN** the tool returns that pull request with `existing: true` and creates nothing

### Requirement: AI marking level
`create_pull_request` SHALL evaluate the trailers `AI-Usage`, `AI-Tool` and `AI-Model` in the last paragraph of each commit message of the pull request. The level SHALL be "AI-Generated" if one commit has `AI-Usage: generated`, otherwise "AI-Assisted" if one commit has `AI-Usage: assisted`, otherwise none. Commits without a valid `AI-Usage` value SHALL be counted as "without AI marking" and SHALL NOT block the call. The server SHALL NOT change any commit.

#### Scenario: One generated commit
- **WHEN** the pull request has two commits with `AI-Usage: assisted` and one with `AI-Usage: generated`
- **THEN** the label is `AI-Generated` and the block reads "Commits: 3 (generated 1, assisted 2)"

### Requirement: AI marking on the pull request
The server SHALL set the pull request label `AI-Generated` or `AI-Assisted` for these levels and no label otherwise, and SHALL append a block "AI marking" with level, commit counts per value, tools and models to the description, keeping the whole description within 4000 characters.

#### Scenario: Models listed
- **WHEN** the commits name `AI-Model: claude-sonnet-4-5` and `AI-Model: gpt-5`
- **THEN** the block lists "Models: claude-sonnet-4-5, gpt-5"

#### Scenario: Only none
- **WHEN** every commit has `AI-Usage: none`
- **THEN** no label is set and the block reads "Level: none"

#### Scenario: Commit without marking
- **WHEN** one of three commits has no `AI-Usage` trailer
- **THEN** the pull request is created, the block reads "1 commit without AI marking" and the result names it

#### Scenario: Truncated commit message
- **WHEN** the commit list returns a commit with `commentTruncated`
- **THEN** the server reads the full message of that commit before evaluating its trailers

#### Scenario: Label not supported
- **WHEN** setting the label fails
- **THEN** the pull request stays created and the result notes that the label could not be set
