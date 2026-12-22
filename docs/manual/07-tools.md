# Tools

The MCP server `azdo-mcp.exe` offers your AI assistant 41 tools. You do not call the tools yourself: you ask a question in plain language, the assistant picks the right tool and fills in the parameters. This chapter shows what each tool can do, so you know which questions are possible and can allow, ask for or block single tools under “Tools & permissions” ([Permissions and approvals](06-permissions-and-approvals.md)).

![Page “Tools & permissions” with the tool groups](images/permissions.png)

## Basics

**Tool groups.** The tools are divided into ten groups. The groups appear under “Tools & permissions” with exactly these names. Each group belongs to an area whose effective permission (read or write) the tool needs:

| Tool group | Area | Permission | Number of tools |
|---|---|---|---|
| Read work items | Work Items | read | 8 |
| Write work items | Work Items | write | 6 |
| Git | Code | read | 7 |
| Write pull requests | Code | write | 3 |
| Read wiki | Wiki | read | 2 |
| Write wiki | Wiki | write | 4 |
| Pipelines | Pipelines | read | 3 |
| Test | Test | read | 4 |
| Planning | Iterations | read | 2 |
| System | – | – | 2 |

Only the groups “Write work items”, “Write pull requests” and “Write wiki” change anything in Azure DevOps. All other tools only read. Write tools are only available when the write switch is on for the project.

**Parameter `project`.** Almost every tool has the optional parameter `project`. It takes the **short name** of a configured project, e.g. `SHOP`, `OPS` or `MUSTERLAB` – not the full project name in Azure DevOps. If it is omitted, the default project applies. The server tells the assistant all short names when it connects; you therefore simply write “Show the open bugs in SHOP”. An unknown short name is an error; projects that are not configured are not reachable ([Connections and projects](04-connections-and-projects.md)).

**Work item IDs** are unique across the whole collection. A tool reads or changes only work items of the given project. If you ask in SHOP for a work item that is in OPS, the server refuses even before an approval is requested (message in the chapter [Messages and troubleshooting](09-messages-and-troubleshooting.md)).

**Amounts.** Lists return at most as many entries as `top` says (the default is given with the tool). If a list is cut, the result says so, and the assistant can narrow the query. Periods (`from`, `to`) are given as dates in ISO 8601 format, e.g. `2026-11-01`. Without them, builds, releases and test runs use the last 30 days.

**Missing read permissions.** If read of an area is missing in a project, tools that combine several areas (e.g. `trace_links`) leave this part out and note it in the result (“… no read access – left out”).

## Read work items

| Tool | Purpose | Main parameters |
|---|---|---|
| `get_work_item` | Reads a work item by ID, optionally only selected fields and with relations. | `id` (required), `fields` (field reference names, e.g. `System.Title`; all fields if omitted), `includeRelations`, `project` |
| `query_by_id` | Runs a query saved in Azure DevOps and returns the work items. | `queryId` (required, GUID of the query), `top`, `fields`, `project` |
| `execute_wiql` | Runs a WIQL query and returns the work items found. | `wiql` (required, e.g. `SELECT [System.Id] FROM WorkItems WHERE ...`), `top`, `fields`, `project` |
| `query_work_items` | Searches work items by simple filters, without needing WIQL. | `type` (e.g. `Bug`), `state` (e.g. `Active`), `assignedTo` (name, email or `@Me`), `areaPath`, `iterationPath` (each including sub-paths), `titleContains`, `top` (default 50), `project` |
| `get_work_items_with_relations` | Reads several work items by ID including all relations. | `ids` (required, list), `project` |
| `get_linked_work_items` | Returns the work items linked to a work item, optionally filtered by relation type. | `id` (required), `relationType` (`parent`, `child`, `related`, `predecessor`, `successor`, `duplicate`, `duplicate-of`, `tests`, `tested-by` or reference name), `project` |
| `get_work_item_revisions` | Returns the change history (revisions) of a work item. | `id` (required), `top` (default 50), `project` |
| `trace_links` | Follows links in both directions: from work items, a pull request, a commit or a test run to pull requests, commits, branches, builds, test cases, test results, bugs and, on request, to parent and child work items. Returns nodes, edges and a summary per start. | exactly one start: `workItems` (IDs) or `wiql`, `pullRequest`, `commit` (with `repository`), `testRun`; plus `include` (kinds, default: all except `children` and `parent`), `depth` (1 or 2), `refPattern` (regular expression, e.g. `REQ-\d+`), `project` |

`refPattern` also connects objects whose title, commit message, branch or test name contains the same match – useful when requirement numbers are only in the text.

## Write work items

These tools change data in Azure DevOps. They are only available when the write switch of the project is on and the effective permission “Work Items write” is not “no”. The default for new projects is “Ask”: before every change the approval window appears ([Permissions and approvals](06-permissions-and-approvals.md)).

| Tool | Purpose | Main parameters |
|---|---|---|
| `create_work_item` | Creates a work item (Bug, Task, User Story, Feature, Epic or any other type of the project). | `type` and `title` (required), `description` (HTML allowed), `assignedTo`, `areaPath`, `iterationPath`, `tags` (separated by `;`), `parentId`, `fields` (more fields as `{ "reference name": value }`), `project` |
| `update_work_item` | Changes fields of a work item, e.g. state, assignee or priority. | `id` (required), `title`, `state`, `assignedTo`, `fields` (e.g. `{ "System.State": "Resolved" }`), `project` |
| `add_work_item_comment` | Adds a comment to a work item. | `id` and `text` (required, HTML or Markdown), `project` |
| `update_work_item_comment` | Changes an existing comment of a work item. | `id`, `commentId` and `text` (required), `project` |
| `add_work_item_relation` | Links two work items (`parent`, `child`, `related`, `predecessor`, `successor`, `duplicate`, …). | `id`, `targetId` and `relationType` (required), `comment`, `project` |
| `add_work_item_attachment` | Attaches a file to a work item, at most 60 MB. | `id` (required), `filePath` (local path) or `contentBase64` with `fileName`, `comment`, `project` |

For `update_work_item`, the server reads the current values before the approval and shows “old → new” in the approval window, e.g. “Status Active → Resolved”.

## Git

The Git tools read repositories, commits, branches and pull requests as data for analysis. They run no Git operations (no clone, no merge, no push).

| Tool | Purpose | Main parameters |
|---|---|---|
| `get_repositories` | Lists the Git repositories of the project. | `project` |
| `get_commits` | Lists commits of a repository, optionally by branch, author and period. | `repository` (required, name or ID), `branch`, `author`, `fromDate`, `toDate`, `top` (default 50), `project` |
| `get_branches` | Branches of a repository with last commit, ahead/behind the default branch and active pull request. | `repository` (required), `prefix` (e.g. `feature/`), `staleDays` (only branches without a commit for this many days), `withoutPullRequest`, `project` |
| `get_pull_requests` | Pull requests as data for analysis, on request with reviewers, comments, iterations, files and work items. | `status` (`active`, `completed`, `abandoned`, `all`), `repository`, `targetBranch`, `author`, `reviewer`, `from`/`to`, `include` (`reviewers`, `threads`, `iterations`, `files`, `workItems`), `includeSystem`, `top` (default 100, at most 1000), `project` |
| `get_pull_request` | One pull request with description, reviewers and votes, all comment threads, pushes, changed files and linked work items. | `id` (required), `includeSystem` (also system entries such as votes, pushes, policies), `project` |
| `find_identities` | Finds people by display name, mail address or part of an account and lists their account names (`DOMAIN\account`), display name, mail and whether the account is active. Use it before adding reviewers or mentions: one person can have several accounts (e.g. a separate admin account) with the same display name, so the user picks the right account from this list. | `query` (required, at least 2 characters), `includeInactive`, `project` |
| `analyze_pull_requests` | Pull request metrics, grouped (see [Analyses](07-tools.md#analyses)). | Filters as in `get_pull_requests`, plus `groupBy`, `metrics`, `exclude`, `project` |

For `get_pull_requests`, `from` and `to` refer to the close date for completed and abandoned pull requests, otherwise to the creation date.

## Write pull requests

The group needs write in the area Code (PAT scope “Code: Read & write”). Like “Write work items” it asks before every call by default and only works when the write switch is on for the project.

| Tool | Purpose | Main parameters |
|---|---|---|
| `create_pull_request` | Opens a pull request from a pushed branch and marks it with the AI marking of its commits. If an active pull request for the same branches exists, it returns that one and creates nothing. | `repository`, `sourceBranch` and `title` (required), `targetBranch` (default: the repository's default branch), `description`, `draft`, `workItemIds`, `project` |
| `add_pull_request_reviewers` | Adds reviewers to an existing pull request by account name (e.g. `muster-1` or `EXAMPLE\muster-1`), optionally as required reviewers. Display names and mail addresses are not accepted because they can belong to several people. Every account must match exactly one active person; otherwise nothing is added and similar accounts are listed. | `id` and `reviewers` (required), `required`, `project` |
| `update_pull_request` | Changes the title and/or overwrites the description of an existing pull request. Reads the AI marking of its current commits again, puts the code back on the first line and makes sure the right label is set (a label of the other level is removed). Without `description`, the existing text is kept and only the code is renewed. | `id` (required), `title`, `description`, `project` |

The tools do not push, merge or vote. Push the branch first; the assistant does this with your own Git credentials.

**AI marking.** The server reads the trailers `AI-Usage`, `AI-Tool` and `AI-Model` at the end of every commit message of the pull request ([Mark commits](#mark-commits) shows how they get there):

- One commit with `AI-Usage: generated` makes the pull request “AI-Generated”; otherwise one with `assisted` makes it “AI-Assisted”. Only `none` gives no label.
- The server sets the label `AI-Generated` or `AI-Assisted` and puts a five-character code on the first line of the description, e.g. `§1201` – see [The AI marking code](#the-ai-marking-code).
- The description may have at most 3994 characters (4000 minus the code and a line break). A longer description is an error and nothing is created or changed – the server never shortens it. This applies to `create_pull_request` and `update_pull_request`.
- Mentions: in the description of `create_pull_request` and `update_pull_request` the assistant can mention people with `@{account name}`, e.g. `@{muster-1}` or `@{EXAMPLE\muster-1}`. The server looks the person up in Azure DevOps and writes a real mention, so the person is notified; the result lists who was mentioned. An account name that matches nobody is an error and nothing is created or changed. Text in code (`` `…` `` or code blocks) is not touched, and a plain mail address like `me@example.com` or `@me@example.com` stays text. A mention takes about 39 characters of the 3994.
- Reviewers are added with `add_pull_request_reviewers`, by account name. All accounts are looked up first; if one is unknown, nobody is added. If you only know the name, `find_identities` lists the accounts to choose from.
- `get_pull_requests`, `get_pull_request` and `analyze_pull_requests` read the marking back (`aiMarking`: level, counts, `source` `code`). Pull requests of earlier versions with the block “AI marking” at the end are read too (`source` `block`); with only the label, the level is known but not the counts (`source` `label`). `analyze_pull_requests` groups by it with `groupBy=aiLevel`.
- Commits without a valid `AI-Usage` trailer are counted as “without AI marking” and named in the result. They do not stop the pull request.
- The approval window already shows the marking, e.g. “AI-Generated (2 commits: generated 1, assisted 1)”.

Example question: “Push the branch and open a pull request into main in SHOP, linked to #4711.”

### Mark commits

The marking of a pull request is only as good as the marking of its commits. Every commit message ends with a paragraph of trailers:

```text
Fix retry on timeout

AI-Usage: assisted
AI-Tool: GitHub Copilot
AI-Model: auto
```

| Trailer | Values | Required |
|---|---|---|
| `AI-Usage` | `none` (no AI), `assisted` (AI helped), `generated` (AI wrote the change) – lowercase | always |
| `AI-Tool` | the tool, e.g. `GitHub Copilot`, `Claude Code` | with `assisted` and `generated` |
| `AI-Model` | the model ID, `auto` or `unknown` | with `assisted` and `generated` |

**Commit hook.** So nobody forgets the trailers, a Git `commit-msg` hook checks every commit and rejects one without a valid marking, with a hint what to add. Merge commits and `fixup!` / `squash!` / `amend!` commits are not checked. The hook is a separate download with every release: `AzdoMcp-<version>-commit-hooks.zip`. It contains only scripts, needs neither AzDO MCP nor admin rights and also works for suppliers.

Unpack the ZIP anywhere and run one command – in PowerShell:

```powershell
.\Install-CommitHook.ps1 -NewClones          # every repository you clone from now on
.\Install-CommitHook.ps1 -Scan C:\src        # every repository you already have below C:\src
.\Install-CommitHook.ps1 C:\src\shop         # just one repository
.\Install-CommitHook.ps1 -NewClones -Scan C:\src   # both in one call, e.g. in a developer machine setup
```

On Linux, macOS or in Git Bash: `./install-commit-hook.sh --new-clones`, `--scan ~/src`, both together, or a repository path.

**In a developer machine setup** one line is enough; it needs no admin rights, asks nothing, can run again at any time (an installed hook is left as it is) and reports through its exit code:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Install-CommitHook.ps1 -NewClones -Scan "$env:USERPROFILE\source\repos"
```

Run it in the context of the developer (not as SYSTEM or another admin account): the hook goes into that user's Git configuration and repositories.

- `-NewClones` puts the hook into a Git template folder in your profile (`~/.git-templates/azdo-mcp`) and sets `init.templateDir` in your global Git configuration. If you already use another template folder, the script stops; `-Force` replaces the setting.
- An existing, different `commit-msg` hook is not replaced; `-Force` replaces it and keeps the old one as `commit-msg.bak`. Repositories with a shared hooks folder (`core.hooksPath`) are skipped.
- `-Variant PowerShell` installs the check as a PowerShell script instead of the shell script; both check the same rules. If a group policy allows only signed scripts: the scripts in the ZIP of a signed release are signed.
- If PowerShell refuses to run the installer: `powershell -ExecutionPolicy Bypass -File .\Install-CommitHook.ps1 -NewClones`.
- Exit code 0 = done, 2 = skipped (different hook or shared hooks folder), 1 = error.

> **Note:** `git commit --no-verify` skips the hook. The hook reminds people early; the binding check belongs into a build validation of the pull request on the server.

### The AI marking code

The code on the first line of the pull request description says how many commits of the pull request were made with AI. It has exactly five characters and is written by `create_pull_request`; you do not type it yourself.

```text
§1201
│││││
││││└─ commits without AI marking (no valid AI-Usage trailer)
│││└── commits with AI-Usage: none
││└─── commits with AI-Usage: assisted
│└──── commits with AI-Usage: generated
└───── marker: start of the code, version 1 of the encoding
```

`§1201` therefore means: 4 commits, 1 generated, 2 assisted, 0 marked as none, 1 without marking – the pull request is “AI-Generated”.

**Counts.** Each count is one character. 0 to 9 are written as digits, 10 to 35 as lowercase letters; `z` means 35 or more.

| Character | `0`–`9` | `a` | `b` | `c` | … | `y` | `z` |
|---|---|---|---|---|---|---|---|
| Commits | 0–9 | 10 | 11 | 12 | … | 34 | 35 or more |

Example: `§c300` = 12 generated, 3 assisted commits.

**Level.** The level is not stored separately; it follows from the counts in this order:

| Condition | Level | Label |
|---|---|---|
| generated > 0 | AI-Generated | `AI-Generated` |
| otherwise assisted > 0 | AI-Assisted | `AI-Assisted` |
| otherwise none > 0 | none | – |
| otherwise | no AI marking | – |

**More examples.**

| Code | Meaning |
|---|---|
| `§0300` | 3 commits, all assisted → AI-Assisted |
| `§0020` | 2 commits, both `AI-Usage: none` → no label |
| `§0002` | 2 commits without any marking → no label, both named in the result |
| `§1a01` | 1 generated, 10 assisted, 1 without marking → AI-Generated |

**Rules for reading.**

- The code counts only if it stands at the very start of the description, followed by a line break or the end of the text. A `§` anywhere else, e.g. “see § 12”, is ordinary text.
- Tools and models (`AI-Tool`, `AI-Model`) are not in the code; they stay in the commit messages and are named in the result of `create_pull_request`.
- `§` stands for version 1. A later version of the encoding would start with a different character, so codes of older pull requests stay readable. The meaning of `§` never changes.
- If you edit the description in Azure DevOps, leave the first line as it is. Without the code, the AzDO MCP only finds the level from the label.
- Pull requests created by earlier versions have a block “AI marking” at the end of the description instead; it is read as well.

## Read wiki

These tools and “Write wiki” work with the **project wiki** (Overview > Wiki in Azure DevOps). Code wikis, i.e. published folders of a Git repository, are not covered: edit them through Git. The PAT needs the scope “Wiki: Read”, for writing “Read & write”; after changing the PAT run “Rescan”.

| Tool | Purpose | Main parameters |
|---|---|---|
| `get_wiki_pages` | Lists the pages below a path: path, ID and whether there are subpages. | `path` (default `/`, the whole wiki), `recursive` (all levels), `project` |
| `get_wiki_page` | Reads a page with its Markdown content, link and version. Long pages come in parts of about 100,000 characters (`nextLine`). | `path` (required, as in the wiki tree, e.g. `/Guides/Setup`), `fromLine`, `maxLines`, `project` |

The version is needed to replace, move or delete a page. It is only returned with the complete content, so a page can never be overwritten with a part of itself.

## Write wiki

Like the other write groups, “Write wiki” asks before every call by default and only works when the write switch is on for the project. Each tool can be set to “Allowed”, “Ask” or “Blocked” on its own.

| Tool | Purpose | Main parameters |
|---|---|---|
| `create_wiki_page` | Creates a page. An existing page is never overwritten, and the parent page must exist. | `path` and `content` (required, Markdown), `comment`, `project` |
| `update_wiki_page` | Changes a page: single passages (`edits`) or the whole page (`content`). | `path` (required), `edits` (list of `oldText` and `newText`; each `oldText` must occur exactly once) or `content` with `version`, `comment`, `project` |
| `move_wiki_page` | Moves or renames a page with its subpages, or changes its position. Renaming is moving to a new title under the same parent. | `path` and `version` (required), `newPath` and/or `newOrder`, `comment`, `project` |
| `delete_wiki_page` | Deletes a page. Azure DevOps deletes all subpages with it; the tool refuses that and names them unless `includeSubpages` is set. | `path` and `version` (required), `includeSubpages`, `comment`, `project` |

**What makes writing safe:**

- The server checks a request before it asks you. What cannot work, e.g. an existing target or a missing parent page, is refused without a question.
- If somebody changed the page after the assistant read it, nothing is overwritten.
- After every write the server reads the page back and only then reports success. If the answer gets lost, it looks once whether the change arrived and never sends it again.
- If subpages were added while you decided, the page is neither moved nor deleted.

**Links after a move.** Links on other pages to a moved page can break. The server does not change them; `affectedLinks` in the result names the pages and links, and the assistant can correct them with `update_wiki_page`. The first 200 pages are searched; `linkCheckComplete` says whether that was all. Links in work items are not checked.

**Limits.** Path at most 235 characters, page at most 18 MB. Titles must not contain `\`, `#` or emojis and not start or end with a period.

Example question: “Rename the wiki page Setup under Guides to Installation in SHOP and correct the links.”

## Pipelines

The group needs the permission “Pipelines read” (PAT scope “Build (Read)”, for releases also “Release (Read)”).

| Tool | Purpose | Main parameters |
|---|---|---|
| `get_pipelines` | Lists build pipelines and release definitions (ID, name, kind, path). | `name` (contains), `kind` (`build` or `release`, default both), `project` |
| `get_builds` | Builds, newest first, with number, pipeline, branch, tags, status and result. | `pipelineId`, `branch`, `tags`, `result` (`succeeded`, `partiallySucceeded`, `failed`, `canceled`), `from`/`to` (default last 30 days), `top` (default 100, at most 1000), `project` |
| `get_releases` | Releases, newest first, with definition and stages (name, status). | `definitionId`, `from`/`to` (default last 30 days), `top` (default 100, at most 1000), `project` |

If the server knows no release definitions (older Azure DevOps Server without this interface), the result notes “Release definitions: not available on this server”.

## Test

| Tool | Purpose | Main parameters |
|---|---|---|
| `get_test_plans` | Lists the test plans of the project (ID, name, status, root suite). | `project` |
| `get_test_runs` | Test runs, newest first, with build (number, pipeline, branch) and release (name, stage). | `from`/`to` (default last 30 days), `planId`, `buildId`, `releaseId`, `releaseDefinitionId`, `pipelineId`, `branch`, `tags` (needs “Pipelines read”), `runName`, `state`, `top` (default 100, at most 1000), `project` |
| `get_test_results` | Test results of a run, build, release or test plan (exactly one of them), starting with the count per outcome. | `runId`, `buildId`, `releaseId` or `planId`; `from`/`to`, `outcome` (e.g. `Failed`), `latest` (`none` or `testCase+configuration`), `top` (default 500, at most 5000), `project` |
| `analyze_test_results` | Test result metrics, grouped (see [Analyses](07-tools.md#analyses)). | Selection as in `get_test_runs` plus `runId`, plus `latest`, `groupBy`, `metrics`, `project` |

With `latest=testCase+configuration`, `get_test_results` returns only the newest result per test case and configuration – that is the current state of a test plan.

## Planning

| Tool | Purpose | Main parameters |
|---|---|---|
| `get_iterations` | Lists the iterations (sprints) of a team. | `team` (default: default team of the project), `timeframe` (`current` returns only the current sprint), `project` |
| `get_iteration_capacity` | Returns the capacity of the team members in an iteration. | `iterationId` (required, GUID from `get_iterations`), `team`, `project` |

## System

| Tool | Purpose | Main parameters |
|---|---|---|
| `list_projects` | Lists the configured projects: short name, connection, server, default, write switch, effective permissions per area (read/write with yes, no, n/a or ?), status and PAT status. | none |
| `ping` | Checks whether the server of a connection is reachable and the PAT is valid. | `project` |

`list_projects` needs no connection to Azure DevOps and is a good first test question: “Which Azure DevOps projects do you know?”

## Analyses

For metrics and overviews there are two analysis tools: `analyze_pull_requests` (group “Git”) and `analyze_test_results` (group “Test”). They compute the metrics in the server instead of the assistant making hundreds of single queries. `trace_links` adds the connections between work items, code, builds and tests.

### Analyze pull requests

`analyze_pull_requests` takes the same filters as `get_pull_requests` and in addition:

| Parameter | Values |
|---|---|
| `groupBy` | `none` (default), `author`, `reviewer`, `repository`, `targetBranch`, `month`, `week`, `threadStatus`, `file`, `aiLevel` (AI marking level) |
| `metrics` | `count`, `completed`, `abandoned`, `cycleTime`, `iterations`, `files`, `comments`, `commentsPerPr`, `commentsPerFile`, `threadStatus`, `reviewersPerPr`, `firstResponse`, `approvalRate`, `rejectionRate` (default: `count`, `completed`, `abandoned`, `cycleTime`) |
| `exclude` | `{ "titlePattern": "^\\[TEST\\]", "authors": ["Build Bot"] }` – hides e.g. test PRs and bots |

People are grouped by their login, not by their display name. Comments count text comments only, no system entries.

### Analyze test results

`analyze_test_results` selects the results by `runId`, `buildId`, `releaseId`, `planId`, `releaseDefinitionId`, `pipelineId`, `branch`, `tags` and `from`/`to` (default last 30 days) and in addition takes:

| Parameter | Values |
|---|---|
| `latest` | `testCase+configuration` (default): in each group only the newest result per test case and configuration counts; `none`: all results |
| `groupBy` | `none` (default), `build`, `release`, `stage`, `run`, `outcome`, `testCase`, `computerName`, `day`, `week` |
| `metrics` | `total`, `passed`, `failed`, `notExecuted`, `passRate`, `duration`, `failingSince`, `newFailures` (default: `total`, `passed`, `failed`, `notExecuted`, `passRate`) |

`failed` counts the outcomes “Failed” and “Aborted” together.

### Example questions

Ask the questions as you would ask a colleague. The right column shows which tool the assistant typically calls.

| Question to the assistant | Typical call |
|---|---|
| “Which branches in the repository SHOP have had no commit and no pull request for 30 days?” | `get_branches` with `repository=SHOP`, `staleDays=30`, `withoutPullRequest=true` |
| “Show me all review comments on pull request 812 in SHOP.” | `get_pull_request` with `id=812`, `project=SHOP` |
| “How long do pull requests in SHOP take per developer, and how many comments do they get? Without test PRs.” | `analyze_pull_requests` with `groupBy=author`, `metrics=count,cycleTime,commentsPerPr`, `exclude={titlePattern:"^\[TEST\]"}` |
| “How fast do the reviewers in OPS respond, and how often do they approve?” | `analyze_pull_requests` with `groupBy=reviewer`, `metrics=firstResponse,approvalRate,rejectionRate` |
| “How many pull requests did Max Muster complete last quarter?” | `analyze_pull_requests` with `author=Max Muster`, `status=completed`, `from`/`to` |
| “What is the current state of test plan 120 in MUSTERLAB?” | `get_test_results` with `planId=120`, `latest=testCase+configuration` |
| “How did the test results develop per build of release definition 7 on `main`, and which failures are new?” | `analyze_test_results` with `releaseDefinitionId=7`, `branch=main`, `groupBy=build`, `metrics=total,passed,failed,passRate,newFailures` |
| “Which tests in OPS have been failing, and since when?” | `analyze_test_results` with `groupBy=testCase`, `metrics=failed,failingSince` |
| “Which builds failed in SHOP this week?” | `get_builds` with `result=failed`, `from` |
| “What is linked to story 4711 – pull requests, tests, bugs?” | `trace_links` with `workItems=[4711]`; with `refPattern=REQ-\d+` also references in the text |
| “What is still open in the current sprint of SHOP?” | `get_iterations` with `timeframe=current`, then `query_work_items` with `iterationPath` |

Judging comment content (e.g. “Which comments are about security?”) is done by the assistant itself based on the data returned. The analysis tools return people compactly as name and login, without avatar or identity URLs.
