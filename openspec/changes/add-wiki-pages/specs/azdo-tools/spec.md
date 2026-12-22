## MODIFIED Requirements

### Requirement: Tool set and groups
The server SHALL provide 41 tools, each in exactly one of ten groups (Read work items, Write work items, Git, Write pull requests, Read wiki, Write wiki, Pipelines, Test, Planning, System), and SHALL mark every tool of the write groups "Write work items", "Write pull requests" and "Write wiki" as writing.

#### Scenario: Group membership is fixed
- **WHEN** the tool catalogue is queried
- **THEN** the groups contain exactly: Read work items = get_work_item, query_by_id, execute_wiql, query_work_items, get_work_items_with_relations, get_linked_work_items, get_work_item_revisions, trace_links; Write work items = create_work_item, update_work_item, add_work_item_comment, update_work_item_comment, add_work_item_relation, add_work_item_attachment; Git = get_repositories, get_commits, get_branches, get_pull_requests, get_pull_request, analyze_pull_requests, find_identities; Write pull requests = create_pull_request, update_pull_request, add_pull_request_reviewers; Read wiki = get_wiki_pages, get_wiki_page; Write wiki = create_wiki_page, update_wiki_page, move_wiki_page, delete_wiki_page; Pipelines = get_pipelines, get_builds, get_releases; Test = get_test_plans, get_test_runs, get_test_results, analyze_test_results; Planning = get_iterations, get_iteration_capacity; System = list_projects, ping

#### Scenario: Write tools are marked
- **WHEN** the tool catalogue is queried
- **THEN** exactly the tools of "Write work items", "Write pull requests" and "Write wiki" are marked as writing

## ADDED Requirements

### Requirement: Project wiki only
The wiki tools SHALL work only with the project wiki of the selected project and SHALL never address a code wiki.

#### Scenario: Only a code wiki
- **WHEN** SHOP has a code wiki but no project wiki and `create_wiki_page` is called
- **THEN** the tool returns "Project SHOP has no project wiki. …" and nothing is written

### Requirement: Wiki page reading
`get_wiki_page` SHALL return the content and, only when the content is complete, the version of the page.

#### Scenario: Part of a page
- **WHEN** lines 2 to 3 of a page with 4 lines are read
- **THEN** the result has `complete` false, `nextLine` 4 and no version

### Requirement: Wiki page creation
`create_wiki_page` SHALL refuse an existing path and a missing parent page.

#### Scenario: Page exists
- **WHEN** `/A` exists and `create_wiki_page` is called for `/A`
- **THEN** the tool returns an error and the page is unchanged

### Requirement: Wiki page change
`update_wiki_page` SHALL either replace the whole page, which needs the current version, or apply text replacements of
which each old text occurs exactly once. It SHALL never overwrite a change made after the page was read.

#### Scenario: Changed in the meantime
- **WHEN** Max Muster changes the page after the assistant read it and the assistant replaces it
- **THEN** the tool returns "changed in the meantime" and the text of Max Muster stays

#### Scenario: Ambiguous replacement
- **WHEN** an old text occurs twice on the page
- **THEN** the tool returns an error and nothing is changed

### Requirement: Wiki page move
`move_wiki_page` SHALL move or rename a page with its subpages or change its position, refuse an existing target, a
missing parent and a target below the page itself, check that all subpages arrived, and report links between wiki pages
that no longer fit without changing them.

#### Scenario: Rename with a subpage
- **WHEN** `/A/Old` with the subpage `/A/Old/Sub` is moved to `/A/New` and `/D` links to `/A/Old`
- **THEN** `/A/New` and `/A/New/Sub` exist and `affectedLinks` names `/D`

### Requirement: Wiki page deletion
`delete_wiki_page` SHALL refuse a page with subpages and name them unless `includeSubpages` is true. It SHALL need the
current version and never delete the root.

#### Scenario: Subpages not confirmed
- **WHEN** `/A` has two subpages and `delete_wiki_page` is called without `includeSubpages`
- **THEN** the tool names both subpages and nothing is deleted

### Requirement: Wiki writes are verified
After every wiki write the server SHALL read the page and report success only when the change is there. A write whose
answer was lost SHALL NOT be sent again.

#### Scenario: Lost answer
- **WHEN** the change arrives but the answer is a gateway timeout
- **THEN** the tool reports success after reading the page and the write was sent once
