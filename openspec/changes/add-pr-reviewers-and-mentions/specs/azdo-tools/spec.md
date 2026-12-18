## ADDED Requirements

### Requirement: Pull request reviewers
`add_pull_request_reviewers` SHALL add the given people (by account name) as reviewers of a pull request of
the project, as required reviewers with `required=true`. It SHALL resolve all names first and SHALL add nobody if one
account matches no active person; the error SHALL list similar accounts. Display names and mail addresses SHALL NOT be accepted.

#### Scenario: Two reviewers
- **WHEN** `add_pull_request_reviewers` is called with "muster-1" and "muster-2" and `required=true`
- **THEN** both are added as required reviewers

#### Scenario: Display name
- **WHEN** a display name such as "Max Muster" is given
- **THEN** the tool returns an error listing similar accounts and no reviewer is added

### Requirement: Mentions in pull request descriptions
`create_pull_request` and `update_pull_request` SHALL turn `@{account}` in the description
into Azure DevOps mentions so the person is notified, outside of code, and SHALL list the mentioned people in the
result. An unknown account SHALL be an error before anything is created or changed.

#### Scenario: Mention by account
- **WHEN** the description contains "@{muster-1}" and "@{EU\muster-2}"
- **THEN** the stored description contains both as mentions and a plain "me@example.com" stays text

#### Scenario: Unknown person
- **WHEN** the description mentions an account that matches nobody
- **THEN** the tool returns "No person with account name …" and no pull request is created

### Requirement: Find accounts by name
`find_identities` (group "Git", read) SHALL list the people matching a display name, mail address or part of an
account with their account name (`DOMAIN\account` when the domain is known), display name, mail and active state,
active only unless `includeInactive` is set. If several accounts share a display name, the result SHALL say that the
user must choose. An account given with a domain SHALL only match an identity of that domain.

#### Scenario: Normal and admin account
- **WHEN** `find_identities` is called with "Max Muster", who has a normal and an admin account
- **THEN** both accounts are listed and the result asks the user to choose

#### Scenario: Wrong domain
- **WHEN** `add_pull_request_reviewers` is called with an account whose domain does not match
- **THEN** the tool returns an error pointing to `find_identities` and no reviewer is added
