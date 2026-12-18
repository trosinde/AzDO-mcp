## ADDED Requirements

### Requirement: Pull request reviewers
`add_pull_request_reviewers` SHALL add the given people (full name or mail address) as reviewers of a pull request of
the project, as required reviewers with `required=true`. It SHALL resolve all names first and SHALL add nobody if one
name matches no active person or several people; the error SHALL list the candidates.

#### Scenario: Two reviewers
- **WHEN** `add_pull_request_reviewers` is called with "max.muster@example.com" and "Erika" and `required=true`
- **THEN** both are added as required reviewers

#### Scenario: Ambiguous name
- **WHEN** one of the names matches two people
- **THEN** the tool returns an error naming both and no reviewer is added

### Requirement: Mentions in pull request descriptions
`create_pull_request` and `update_pull_request` SHALL turn `@{Full Name}`, `@{mail}` and `@mail` in the description
into Azure DevOps mentions so the person is notified, outside of code, and SHALL list the mentioned people in the
result. An unknown or ambiguous person SHALL be an error before anything is created or changed.

#### Scenario: Mention by name and mail
- **WHEN** the description contains "@{Max Muster}" and "@erika.muster@example.com"
- **THEN** the stored description contains both as mentions and a plain "me@example.com" stays text

#### Scenario: Unknown person
- **WHEN** the description mentions a name that matches nobody
- **THEN** the tool returns "No person found for …" and no pull request is created
