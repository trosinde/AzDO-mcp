# Tasks

- [x] 1.1 Area "Wiki", groups, discovery (read test only). Verify: `DiscoveryTests.Wiki_is_read_per_project_and_never_written`, `WikiToolTests.Groups_follow_mode_write_switch_and_right`
- [x] 1.2 `If-Match`, ETag and "Conflict" in `AzdoClient` (D2). Verify: `WikiToolTests.Replaces_the_page_with_the_version_as_if_match`, `Change_at_the_last_moment_is_not_overwritten`
- [x] 1.3 Read tools. Verify: `WikiToolTests.Reads_a_page_with_its_version`, `A_part_of_a_page_has_no_version`
- [x] 1.4 Create, update, move, delete (D1, D3 to D5). Verify: `WikiToolTests`
- [x] 1.5 Export and import of the modes. Verify: `ConfigTransferTests.Wiki_modes_are_exported_and_imported`
- [x] 1.6 Manual, README, tool count 41. Verify: `ManualCompletenessTests`, `ToolTests`
- [x] 1.7 `openspec validate --all --strict`, CI green, pull request #20
- [ ] 1.8 Screenshots of the Manager with the new groups and the area Wiki
- [ ] 1.9 Owner, real server, on a test page: create, read, change with edits, replace, delete
- [ ] 1.10 Owner: read, change in the browser, then replace with the assistant – must be refused
- [ ] 1.11 Owner: delete a page with a subpage – refused first, then with `includeSubpages`
- [ ] 1.12 Owner: rename and move a page with a subpage and an incoming link – subpage moves too, link is reported
- [ ] 1.13 Owner: titles with umlaut, blank and hyphen; change the position with `newOrder`
