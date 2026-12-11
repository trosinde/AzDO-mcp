---
description: Apply and audit the GitHub repository setup of trosinde/AzDO-mcp (ruleset, settings, signing certificate) – owner only, needs gh with admin rights
---

Bring trosinde/AzDO-mcp to the repository state of the capability `repository-setup` (OpenSpec change
`align-with-mcp-family`) and commit the public signing certificate. This needs admin rights on the repository through
the owner's own `gh` login, so it runs only in a local Claude Code session of the owner, never in a cloud session.
The settings and the signing secrets already exist, so the expected result is "no change" and "reused".

Work step by step and stop at the first failure; report what failed and the exact output.

1. **Preconditions** – check, do not install anything without asking:
   - `pwsh --version` is 7 or later.
   - `gh auth status` shows the account `trosinde`, and
     `gh api repos/trosinde/AzDO-mcp --jq .permissions.admin` prints `true`.
   - The working tree is clean (`git status --porcelain` is empty) and `build/Setup-Repository.ps1` exists.
2. **Public certificate first** (only if `build/signing/AzdoMcp.cer` is missing): the signing secrets exist, so the
   script cannot derive the public part and would stop with "Signing secrets exist but build/signing/AzdoMcp.cer is
   missing". Extract it from the signed release instead – never pass `-RenewCertificate` for this:
   - Download `AzdoMcp-2.6.0-portable.zip` of release v2.6.0 (`gh release download v2.6.0 -p '*-portable.zip'`)
     and unpack it to a temporary folder.
   - `pwsh -c "$s = Get-AuthenticodeSignature <folder>/AzdoMcp.Manager.exe; $s.Status; New-Item -ItemType Directory -Force build/signing | Out-Null; Export-Certificate -Cert $s.SignerCertificate -FilePath build/signing/AzdoMcp.cer -Type CERT"`
     (Windows; the status must be `Valid` or `UnknownError` for a self-signed root, the subject `CN=AzDO MCP Manager`
     or the subject the owner expects).
3. **Dry run**: `pwsh ./build/Setup-Repository.ps1 -WhatIf`. Show the owner the list of changes it would make and ask
   for a go before continuing.
4. **Apply**: `pwsh ./build/Setup-Repository.ps1`. It is idempotent. It sets the repository settings, security
   features, Actions settings and the ruleset "main protection", reuses the certificate (prints
   `Signing certificate: reused <thumbprint>`) and ends with an audit. Never print, log or commit a PFX or its
   password. Exit code 0 = everything matches; 1 = deviations (they are listed with `DIFF`): report them and stop.
5. **Audit again**: `pwsh ./build/Test-RepositorySetup.ps1` must report only `OK`.
6. **Commit the public certificate** – `main` is protected, so through a pull request:
   - Read the thumbprint and expiry with
     `pwsh -c "$c = [System.Security.Cryptography.X509Certificates.X509Certificate2]::new('build/signing/AzdoMcp.cer'); '{0} {1:yyyy-MM-dd}' -f $c.Thumbprint, $c.NotAfter"`.
   - In `SECURITY.md` fill the section "Release signing" with `- SHA-1 thumbprint: <thumbprint>` and
     `- Valid until: <date>`.
   - Branch `chore/signing-certificate`, commit `build/signing/AzdoMcp.cer` and `SECURITY.md` only
     (check `git status` – no `.pfx` anywhere), push, open a pull request "Add public signing certificate" with
     `gh pr create`, wait for the checks (`gh pr checks --watch`) and tell the owner the PR is ready to merge.
7. **Report**: thumbprint, expiry, audit result, PR link. Tags are created only after the owner says so.
