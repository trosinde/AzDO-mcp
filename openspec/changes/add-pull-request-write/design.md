# Design

## Context

The concept "KI-Kennzeichnung im Commit" (owner: CC Software) splits the work: agents write the trailers into the
commits, a local `commit-msg` hook and the build validation `ai-marking-check` check them, the MCP server marks the
pull request. The server never commits and never changes commits.

## Decisions

### D1 – A second write group instead of extending "Write work items"

Opening pull requests touches the Code area, not Work Items. A separate group "Write pull requests" lets the user
allow work item changes but still ask for pull requests (and the other way round). Write behaviour is keyed on
"is a write group" instead of on `WorkItemsWrite`:

- default mode "Ask" for every write group;
- the project write switch blocks every write group;
- a write group is blocked when the effective Write of its area is "no" (`WorkItems` for "Write work items", `Code`
  for "Write pull requests"); "n/a" and "?" do not restrict. Code write is "n/a" after discovery today, so Azure
  DevOps decides on the request.

The project status text on the overview keeps describing work item writing only.

### D2 – Commits of the pull request

Before approval the pull request does not exist yet. The server reads the commits of the source branch that are not
in the target branch with `git/repositories/{repo}/commits` (`itemVersion` = source, `compareVersion` = target). The
semantics of these two parameters are not documented; the server checks that the tip of the source branch is in the
result and otherwise repeats the query with the versions swapped. At most 100 commits are read; more are reported as
"only the newest 100 commits were checked".

After creation the server reads the exact list from `pullRequests/{id}/commits` and uses it for the label and the
description block. If it differs from the preview, the result says so.

Commit lists can truncate the message (`commentTruncated`). For those commits the server reads the single commit to
get the full message, because the trailers stand at its end.

### D3 – Parsing trailers

Trailers are the lines `Key: value` of the last paragraph of the message (after the last blank line). Keys are
compared case-insensitively, values are trimmed. Only `none`, `assisted` and `generated` are valid for `AI-Usage`
(case-sensitive, as in the hook); anything else counts as "without AI marking".

### D4 – Level and label

| Commits | Level | Label |
|---|---|---|
| at least one `generated` | AI-Generated | `AI-Generated` |
| no `generated`, at least one `assisted` | AI-Assisted | `AI-Assisted` |
| only `none` | none | no label |
| none of the commits marked | unmarked | no label |

Commits without marking never lower the level; they are counted and named. The label is set with
`pullRequests/{id}/labels` (api-version `6.0-preview.1`). If that fails (older server), the pull request stays and the
result names the missing label.

### D5 – Description block

The server appends a block after the given description:

```markdown
<!-- ai-marking -->
---
**AI marking** (set by AzDO MCP Manager)
- Level: AI-Assisted
- Commits: 3 (assisted 2, none 1)
- Tools: GitHub Copilot (agent)
- Models: claude-sonnet-4-5
```

The whole description stays within 4000 characters; a longer description given by the AI is shortened with "…"
before the block.

### D6 – Existing pull request

If an active pull request with the same source and target exists, the tool returns it with `existing: true` and
creates nothing; the label and the description are not changed.

### D7 – Approval and audit

The approval summary is built from the arguments and the commit preview (D2). Title and description appear only in
the approval window, never in the audit log. The audit record keeps the usual metadata (no pull request ID yet).

## Risks

- The commit range semantics (D2) are not documented. The tip check catches a wrong direction; the post-creation
  list from the pull request is exact. A pilot on the real server confirms the preview.
- Labels need Azure DevOps Server 2020 or newer; older servers get the pull request without label.
