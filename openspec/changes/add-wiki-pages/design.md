# Design

## D1 One tool per action

No "create or update": creating never overwrites, and moving or deleting can be blocked on its own. Renaming is moving
under the same parent. The project wiki (`type = projectWiki`) is found by the server; there is no wiki parameter.

## D2 Versions

`get_wiki_page` returns the ETag as `version`, only with complete content. Replacing, moving and deleting need it; it is
compared right before the write and sent as `If-Match`. `edits` are applied to freshly read content and written with
that version. The documentation names `If-Match` only for editing a page; for move and delete a very short window
between comparison and write remains if the server ignores the header.

## D3 Check before asking

The approval summary runs the same checks as the tool. What cannot work is refused before the user is asked. The
subpages (and links) shown in the approval are kept with the call; subpages added until the write stop it.

## D4 Read back, never repeat

After a write the page is read once. A lost answer (timeout, connection, 5xx) leads to "arrived", "has not arrived so
far" or "outcome unclear", never to a second write.

## D5 Subpages and links

Azure DevOps deletes subpages with their parent, so `delete_wiki_page` needs `includeSubpages`. After a move all
subpages must exist below the new path. Links are searched in up to 200 pages of the wiki, reported and not changed.

## D6 Open

Not verified on a real Azure DevOps Server yet: API version 6.0, the address `pagemoves` and its fields without
`newOrder`, whether subpages and page ID survive a move, `If-Match` on move and delete, the status for an outdated
version (412 or 409). First owner test.
