# Design

## D1 Code

`§gane` – g generated, a assisted, n none, e without marking; digits `0-9a-z`, capped at `z`. First line of the
description, followed by a line break and the user's text (no line break without text). An earlier code on the first
line or a block after `<!-- ai-marking -->` is removed before the new code is written. Level: generated > 0 →
AI-Generated, else assisted > 0 → AI-Assisted, else none > 0 → none, else no AI marking.

## D2 Length

4000 characters are the Azure DevOps limit. The code takes 5 plus 1 line break, so the user's text may have 3994.
`create_pull_request` checks this before the first request and returns an error; it never shortens.

## D3 Reading

Recognised only at the very start of the description: `^§[0-9a-z]{4}` followed by a line break or the end. Otherwise
the old block, otherwise the labels. Tools and models are not part of the code; they stay in the commit trailers.

## D4 Why not a label

The Get Pull Requests documentation lists `labels`, but the samples omit them and a Microsoft Q&A report (2024) says
they are no longer returned; the reliable source is one labels request per pull request. Too slow for lists.
