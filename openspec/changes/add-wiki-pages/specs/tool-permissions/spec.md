## ADDED Requirements

### Requirement: Wiki groups
Without a saved mode the group "Read wiki" SHALL be "Allowed" and "Write wiki" "Ask". Both SHALL need the area "Wiki";
the project write switch SHALL apply to "Write wiki".

#### Scenario: Deleting blocked
- **WHEN** "Write wiki" is "Ask" and `delete_wiki_page` is "Blocked"
- **THEN** `update_wiki_page` asks and `delete_wiki_page` is rejected

#### Scenario: Write switch off
- **WHEN** the write switch of SHOP is off
- **THEN** all tools of "Write wiki" are rejected for SHOP
