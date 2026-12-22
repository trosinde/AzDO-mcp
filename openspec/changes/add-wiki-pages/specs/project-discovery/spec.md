## ADDED Requirements

### Requirement: Wiki area
Discovery SHALL determine read of the area "Wiki" for the PAT and per project with a read request for the list of wikis:
success is "yes", 401/403 is "no", any other failure is "n/a". Write SHALL be "n/a", or "no" for a project without read.

#### Scenario: PAT without the Wiki scope
- **WHEN** the list of wikis answers 403
- **THEN** Wiki read is "no" and the wiki tools are blocked, while the other areas are unaffected
