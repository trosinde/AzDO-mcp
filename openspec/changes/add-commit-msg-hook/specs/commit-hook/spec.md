## ADDED Requirements

### Requirement: Commit message check
The `commit-msg` hook SHALL reject a commit whose message has no `AI-Usage` trailer with the value `none`, `assisted` or `generated`, and one with `assisted` or `generated` that lacks `AI-Tool` or `AI-Model`. It SHALL NOT check merge commits and `fixup!`, `squash!` or `amend!` commits. Both variants (shell and PowerShell) SHALL check the same rules.

#### Scenario: Missing marking
- **WHEN** a commit message has no `AI-Usage` trailer
- **THEN** the commit is rejected with a hint showing the trailers to add

#### Scenario: Complete marking
- **WHEN** a commit message ends with `AI-Usage: generated`, `AI-Tool` and `AI-Model`
- **THEN** the commit is accepted

### Requirement: One-command installation
`Install-CommitHook.ps1` and `install-commit-hook.sh` SHALL install the hook into one repository, into every repository below a folder, or for every future clone via a Git template folder in the user profile. They SHALL NOT replace a different existing hook without force and SHALL skip repositories with a shared hooks folder.

#### Scenario: Folder scan
- **WHEN** the installer runs with a folder that contains two repositories, one with a different `commit-msg` hook
- **THEN** the hook is installed in the other repository, the first is reported as skipped and its hook stays

#### Scenario: New clones
- **WHEN** the installer runs for new clones and the user then runs `git init`
- **THEN** the new repository has the hook

### Requirement: Release asset
Every release SHALL contain `AzdoMcp-<version>-commit-hooks.zip` with the hooks, both installers and a README. With a signing certificate the PowerShell scripts in it SHALL be signed.

#### Scenario: Release
- **WHEN** a release is built
- **THEN** the release contains the commit hooks ZIP and the release workflow fails without it
