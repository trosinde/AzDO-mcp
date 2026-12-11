## Context

Reference for every file: trosinde/outlook-mcp and trosinde/intranet_scrapper-mcp (state 2026-12-11). Both are
identical in frame; Intranet MCP is the newest. The GitHub settings of AzDO-mcp already match the desired state
(ruleset "main protection", squash only, secret scanning with push protection, Dependabot security updates).

## Decisions

### A1 Copy, then adapt names
Copy `global.json`, `.editorconfig`, `.gitattributes`, `build/check-licenses.py`, `build/coverage-gate.ps1`,
`build/RepositoryState.ps1`, `build/Setup-Repository.ps1`, `build/Test-RepositorySetup.ps1` and
`.claude/commands/setup-repository.md` from Intranet MCP and replace product names. No new logic.

### A2 Analyzer findings in their own commit
Turning on `latest-recommended` and code style enforcement will raise findings in existing code. They are fixed in
one separate commit without behaviour changes, so the review stays readable. If a rule needs a suppression, it
goes into `.editorconfig` with a reason.

### A3 Coverage gate at 80 %, measured first
The current Core coverage is measured before the gate is switched on. If it is below 80 %, the task stops and asks
the owner: add tests or start lower and raise it later.

### A4 Keep the certificate
The existing certificate keeps signing. Its public part comes from the Authenticode signature of
`AzdoMcp.Manager.exe` in the v2.6.0 portable zip, so no secret is touched and `Setup-Repository.ps1` reports
"reused".

### A5 Repository setup runs locally
Applying and auditing needs the owner's `gh` with admin rights (like `harden-repository` in Intranet MCP).
Because the settings already match, the first run is expected to change nothing.

## Risks / Trade-offs

- Analyzer findings may be many → separate commit, suppressions only with reason.
- `.slnx` needs SDK ≥ 9.0.200 everywhere → SDK 10.0.403 pinned in `global.json`.
