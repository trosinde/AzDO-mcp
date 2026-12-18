# Proposal

## Why

Pull requests opened by the assistant have no reviewers, and names written as "@Max" in the description are plain
text – nobody is notified. Azure DevOps needs identity IDs for both.

## What changes

- New tool `add_pull_request_reviewers` (group "Write pull requests", default "Ask"): `id`, `reviewers` (full names
  or mail addresses), `required`. All names are resolved first; an unknown or ambiguous name adds nobody and lists
  the candidates.
- Mentions in the description of `create_pull_request` and `update_pull_request`: `@{Full Name}`, `@{mail}` and
  `@mail` are turned into Azure DevOps mentions (`@<id>`). Text in code is left alone; a plain address without a
  leading `@` stays text. An unknown or ambiguous person is an error and nothing is created or changed. The result
  lists who was mentioned. The length check applies to the expanded text.
- Identities are read from the identities API (collection on Server, vssps host on Services). Read only.

## Impact

- New `src/AzdoMcp.Core/Azdo/Identities.cs` (lookup, mentions), `AzdoClient.PutJsonAsync`, `PullRequestWriteTools`,
  `ChangeSummary`; tests; manual chapters 6 and 7; tool count 34.
- The tool mode is stored by tool name, so it is part of the configuration export and import without further change.
