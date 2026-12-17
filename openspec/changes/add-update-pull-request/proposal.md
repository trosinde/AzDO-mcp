# Proposal

## Why

The description of a pull request can only be written once, by `create_pull_request`. Commit messages cannot be
changed after the push, but the pull request title and description can. The AI marking must stay correct when the
text changes or commits were added.

## What changes

- New tool `update_pull_request` (group "Write pull requests", default "Ask"): `id`, optional `title`, optional
  `description` (replaces the old text). Without `description` the text is kept.
- On every call the AI marking is read again from the pull request's current commits: the code (change
  `compact-ai-marking`) is written to the first line and the label `AI-Generated` / `AI-Assisted` is set if missing; a
  label of the other level is removed.
- A description over 3994 characters is an error before anything is read or changed; nothing is shortened.
- Tool modes are stored by tool name, so the new tool is part of the configuration export and import without further
  change.

## Impact

- `PullRequestWriteTools.cs`, `ChangeSummary.cs`; tests; manual chapters 6 and 7; tool count 33.
- Depends on `compact-ai-marking` (same pull request).
