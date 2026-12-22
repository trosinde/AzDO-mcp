## ADDED Requirements

### Requirement: Wiki approval
A wiki write in mode "Ask" SHALL be checked before the user is asked. The question SHALL name the page and project and
summarise the change: lines added and removed, old and new path with subpages and links, or the subpages to be deleted.
Page contents SHALL never appear in the audit log.

#### Scenario: Refused without a question
- **WHEN** `create_wiki_page` names an existing page
- **THEN** the tool returns the error and no approval is requested

#### Scenario: Subpage added during the approval
- **WHEN** a subpage is added to `/A` while the user approves deleting `/A` with its subpages
- **THEN** nothing is deleted and the tool names the new subpage
