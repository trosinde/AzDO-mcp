# Proposal

## Why

The AI marking block at the end of the pull request description costs 150–250 of the 4000 characters, and a long
description is silently shortened with "…". Analyses of pull request lists cannot read the marking. Labels are not a
reliable source in lists: the list API documents them but does not reliably return them.

## What changes

- The block is replaced by a five-character code on the first line of the description: `§` plus the number of
  commits with `generated`, `assisted`, `none` and without marking, one base-36 digit each (`z` = 35 or more).
  The character `§` is version 1 of the encoding; a later version would use another marker, so old codes stay readable.
  The encoding is fixed for all projects (configurable codes would make older pull requests unreadable).
- A description longer than 3994 characters is an error before anything is created; nothing is shortened.
- `get_pull_requests` and `get_pull_request` return `aiMarking` per pull request (level, counts, source), read from the
  code, from the block of earlier versions, or only from the label. `analyze_pull_requests` gets `groupBy=aiLevel`.
- Labels `AI-Generated` / `AI-Assisted` stay as they are.

## Impact

- `AiMarking.cs`, `PullRequestWriteTools.cs`, `GitTools.cs`, `AnalysisTools.cs`; tests; manual chapter 7; spec `azdo-tools`.
