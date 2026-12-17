## ADDED Requirements

### Requirement: Pull request update
`update_pull_request` SHALL change the title and/or replace the description of an existing pull request of the
project. Without `description` it SHALL keep the existing text. It SHALL read the AI marking of the pull request's
current commits again, put the code on the first line of the description and make sure the label `AI-Generated` or
`AI-Assisted` of that level is set, removing a label of the other level. A description that does not fit into 4000
characters together with the code SHALL be rejected before anything is changed; the server SHALL NOT shorten it.

#### Scenario: New description
- **WHEN** `update_pull_request` is called for pull request 9 with a new description and its commits are one assisted and one generated
- **THEN** the description is the code `§1100`, a line break and the new text, the label `AI-Generated` is set and `AI-Assisted` removed

#### Scenario: Only the title
- **WHEN** `update_pull_request` is called with a title only
- **THEN** the title changes, the existing text stays and the code is renewed

#### Scenario: Too long
- **WHEN** the new description has 3995 characters
- **THEN** the tool returns an error and nothing is changed

#### Scenario: Other project
- **WHEN** pull request 9 belongs to another project
- **THEN** the tool returns "Pull request 9 does not exist in SHOP." and nothing is changed
