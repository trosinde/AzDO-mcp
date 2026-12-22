# Proposal

## Why

The assistant cannot read or edit wiki pages. Documentation in the project wiki has to be copied by hand. Writing must
be reliable: no overwritten changes of colleagues, no unnoticed loss of subpages, no success message without a check.

## What changes

- Group "Read wiki" (default "Allowed"): `get_wiki_pages`, `get_wiki_page`.
- Group "Write wiki" (default "Ask"): `create_wiki_page`, `update_wiki_page`, `move_wiki_page`, `delete_wiki_page`.
- New area "Wiki" with its own PAT scope (read test; write "n/a").
- Only the project wiki. Code wikis are edited through Git.
- Not included: attachments, creating or deleting a wiki, full-text search.

## Impact

- New `WikiTools.cs`, `WikiClient.cs`; `AzdoClient` (If-Match, ETag, error kind "Conflict"), `ToolGroup`, `Connection`,
  `ProjectDiscovery`, `ChangeSummary`, `discover` output; group lists and rights grid of the Manager; manual, README;
  tool count 41.
- Existing connections show "?" for Wiki until the next rescan; "?" does not restrict. The PAT needs the Wiki scope.
- Modes are stored by group and tool name, so they are part of the configuration export and import.
