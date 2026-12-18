# Design

## D1 Identity lookup

`GET {base}/_apis/identities?searchFilter=General&filterValue=<account>&queryMembership=None`. Only active, non-group
identities count. Only an exact match of the account name (case-insensitive, with or without `DOMAIN\`) counts,
because display names and mail addresses can belong to several people (a normal and an admin account share a
display name). Otherwise error with up to five similar accounts ("Name (account)"). On Azure DevOps Services the
account name is the mail address. Base: the collection URL on Server; `vssps.dev.azure.com/{org}` or
`{org}.vssps.visualstudio.com` on Services.

## D2 Reviewers

`PUT …/pullRequests/{id}/reviewers/{identityId}` with `{ id, isRequired }`. Reviewers already present keep their vote
(Azure DevOps updates only `isRequired`). At most 20 names per call.

## D3 Mentions

Pattern: `@{…}` (up to 100 characters), not preceded by a word character, `.` or `@`.
Code spans and fenced blocks are skipped. Each distinct account is resolved once; the text gets `@<id>`.
Expansion runs before anything is created or changed, so an unknown name or a too long result changes nothing.

## D4 Open

Not verified against a real Azure DevOps Server yet: identities API version 6.0 on the collection and the reviewer
PUT. First owner test.
