# Proposal

## Why

The AI assistant can analyse pull requests but cannot open one. Developers who let an agent prepare a change still
have to switch to Azure DevOps to create the pull request by hand.

The organisation also requires AI-produced code to be marked (concept "KI-Kennzeichnung im Commit"). Every commit
carries the trailers `AI-Usage`, `AI-Tool` and `AI-Model`; the pull request shows the reviewed state as the label
`AI-Assisted` or `AI-Generated`. Of that concept, this change implements the part of the MCP server: when it opens a
pull request it reads the trailers of the pull request's commits, sets the label and adds a fixed AI marking block to
the description. The approval window shows the marking before anything is created.

## What changes

- **New tool group "Write pull requests"** with one tool, `create_pull_request`. Like "Write work items" it is a write
  group: default mode "Ask", governed by the project write switch, blocked where the effective Code write value is
  "no".
- **`create_pull_request`**: repository, source branch, target branch (default: the repository's default branch),
  title, description, draft flag and linked work items. It returns the pull request ID, URL and the AI marking. If an
  active pull request for the same source and target exists, it returns that one and creates nothing. It does not
  push, merge, complete, vote or add reviewers.
- **AI marking**: the trailers of the commits are evaluated; the highest level wins (`generated` before `assisted`
  before `none`). The server sets the label `AI-Generated` or `AI-Assisted` and appends a block with level, commit
  counts, tools and models to the description. Commits without a valid `AI-Usage` trailer are counted and named as
  "without AI marking"; the server does not block them (the build validation is the binding check).
- **Approval window** for `create_pull_request`: title "<client> wants to create a pull request in <short name>", and
  a summary with repository, branches, title, draft, work items and the AI marking of the commits.
- **Generalised write groups** in the Manager: the write switch, the effective right on project rows and the wizard
  apply to every write group; "Write pull requests" needs Code write.

## Out of scope

- Merging or completing pull requests, votes, reviewers, comments and updating an existing pull request.
- Pushing branches: the client pushes with its own Git credentials before calling the tool.
- Pre-filling the squash commit message (`completionOptions.mergeCommitMessage`) and the build validation
  `ai-marking-check`, which belong to the `ai-governance` repository of the concept.
- The pull request ID in the audit record.

## Impact

- `AzdoMcp.Core`: `ToolGroup.PullRequestsWrite`, `PullRequestWriteTools`, `AiMarking`, permission evaluation for
  write groups, approval summary.
- `AzdoMcp.Manager.Core`: write group handling on "Tools & permissions" and in the setup wizard.
- Specs: `azdo-tools`, `tool-permissions`, `approval-flow`, `manager-ui`, `setup-wizard`.
- Manual chapters "Tools" and "Permissions and approvals".
- The deltas of `azdo-tools` "Tool set and groups", `tool-permissions` "Safe defaults" and `setup-wizard` "Step per
  project" build on the open change `add-code-and-test-analysis`; archive that change first.
