## MODIFIED Requirements

### Requirement: Pull request list
`get_pull_requests` SHALL accept status, repository, target branch, author, reviewer and a period (`from`, `to`; close date for completed and abandoned, creation date otherwise; PRs created over 180 days before `from` are not considered), default `top` 100, at most 1000. Each entry SHALL contain ID, repository, title, author, status, draft, source and target branch, created, closed, merge status, labels, `aiMarking`, `cycleTimeHours` and `webUrl`.

#### Scenario: Completed in a period
- **WHEN** `get_pull_requests` is called with `status=completed`, `from=2026-01-01`, `to=2026-03-31`
- **THEN** exactly the pull requests closed in that period are returned, across all result pages

#### Scenario: AI marking in the list
- **WHEN** a pull request description starts with `§1201`
- **THEN** its entry has `aiMarking` with level "AI-Generated", generated 1, assisted 2, none 0, withoutMarking 1 and source "code"

### Requirement: Pull request analysis
`analyze_pull_requests` SHALL take the filters of `get_pull_requests`, `exclude` (title pattern, authors), `groupBy` (none, author, reviewer, repository, targetBranch, month, week, threadStatus, file, aiLevel) and `metrics`, and return one row per group plus a total row. People SHALL be grouped by login.

#### Scenario: Developer ranking
- **WHEN** `analyze_pull_requests` runs with `groupBy=author` and `metrics=count,cycleTime,commentsPerPr`
- **THEN** each author has one row with PR count, average, median and p90 cycle time in hours and comments per PR

#### Scenario: Test PRs excluded
- **WHEN** `exclude.titlePattern` is `^\[TEST\]`
- **THEN** pull requests whose title starts with "[TEST]" are not counted and the result reports how many were excluded

#### Scenario: By AI marking
- **WHEN** `analyze_pull_requests` runs with `groupBy=aiLevel`
- **THEN** there is one row each for "AI-Generated", "AI-Assisted", "none" and "no AI marking" that occur

### Requirement: AI marking level
`create_pull_request` SHALL evaluate the trailers `AI-Usage`, `AI-Tool` and `AI-Model` in the last paragraph of each commit message of the pull request. The level SHALL be "AI-Generated" if one commit has `AI-Usage: generated`, otherwise "AI-Assisted" if one commit has `AI-Usage: assisted`, otherwise none. Commits without a valid `AI-Usage` value SHALL be counted as "without AI marking" and SHALL NOT block the call. The server SHALL NOT change any commit.

#### Scenario: One generated commit
- **WHEN** the pull request has two commits with `AI-Usage: assisted` and one with `AI-Usage: generated`
- **THEN** the label is `AI-Generated` and the description starts with `§1200`

### Requirement: AI marking on the pull request
The server SHALL set the pull request label `AI-Generated` or `AI-Assisted` for these levels and no label otherwise, and SHALL put the code `§` plus the counts of generated, assisted, none and unmarked commits (one base-36 digit each, `z` for 35 or more) on the first line of the description, replacing an earlier code or AI marking block. A description that does not fit into 4000 characters together with the code SHALL be rejected with an error before anything is created; the server SHALL NOT shorten it.

#### Scenario: Models listed
- **WHEN** the commits name `AI-Model: claude-sonnet-4-5` and `AI-Model: gpt-5`
- **THEN** the result lists the models "claude-sonnet-4-5" and "gpt-5"; the description holds only the code

#### Scenario: Only none
- **WHEN** every one of two commits has `AI-Usage: none`
- **THEN** no label is set and the description starts with `§0020`

#### Scenario: Commit without marking
- **WHEN** one of three commits has no `AI-Usage` trailer and two have `assisted`
- **THEN** the pull request is created, the description starts with `§0201` and the result names the unmarked commit

#### Scenario: Description too long
- **WHEN** the description has 3995 characters
- **THEN** the tool returns an error naming the limit of 3994 and nothing is created

#### Scenario: Truncated commit message
- **WHEN** the commit list returns a commit with `commentTruncated`
- **THEN** the server reads the full message of that commit before evaluating its trailers

#### Scenario: Label not supported
- **WHEN** setting the label fails
- **THEN** the pull request stays created and the result notes that the label could not be set
