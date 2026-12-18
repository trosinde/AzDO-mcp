# Proposal

## Why

The AI marking of a pull request comes from the trailers `AI-Usage`, `AI-Tool` and `AI-Model` in its commits. Without
a check people forget them, and the pull request then counts commits "without AI marking". The `commit-msg` hook
from the concept "KI-Kennzeichnung im Commit" existed only as text in the concept; it was never shipped.

## What changes

- `hooks/` in this repository: the hook (`linux/commit-msg`, tested; `windows/commit-msg` + `commit-msg.ps1`, same
  rules in PowerShell), the installers `Install-CommitHook.ps1` and `install-commit-hook.sh`, and a README.
- Installation in one command: the current or a given repository, every repository below a folder (`-Scan`), or every
  future clone via a Git template folder in the user profile (`-NewClones`). A different existing hook is never
  replaced without `-Force` (old one kept as `.bak`); shared hooks folders are skipped.
- Every release ships `AzdoMcp-<version>-commit-hooks.zip`: scripts only, usable without AzDO MCP (also by
  suppliers); with a certificate the PowerShell scripts are signed.
- Manual: section "Mark commits" in chapter Tools, hook lines in the unattended setup.

## Impact

- New `hooks/`, `build/Build-Release.ps1` (zip step), `.github/workflows/release.yml` (mandatory asset),
  tests running the real scripts with Git (Linux: shell; Windows: PowerShell installer, both variants).
- No change to the server or the Manager; no new packages.
