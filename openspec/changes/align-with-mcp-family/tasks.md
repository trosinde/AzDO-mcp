## 0. Before starting

- [ ] 0.1 Owner: finish `add-release-and-manual` (last check: regular tag without signing secret fails), then archive it
- [x] 0.2 Archive `switch-to-english` (all tasks done)

## 1. Build frame (branch `chore/align-with-mcp-family`)

- [x] 1.1 `global.json`: SDK 10.0.403, `rollForward: latestFeature`, test runner Microsoft.Testing.Platform
- [x] 1.2 `AzdoMcp.sln` → `AzdoMcp.slnx` (`dotnet sln migrate`), update every reference (CI, release, docs, CLAUDE.md)
- [x] 1.3 `Directory.Build.props` with the family settings (design A1), `.editorconfig`, `.gitattributes`
- [x] 1.4 Fix analyzer findings in a separate commit without behaviour changes (design A2)

## 2. CI

- [x] 2.1 Tests through `dotnet test --solution AzdoMcp.slnx` with coverage and trx; keep failed-test annotations
- [x] 2.2 Measure Core coverage; ≥ 80 % → gate on; below → ask the owner (design A3) – measured 86.1 % (4015 of 4661 lines), gate on at 80 %
- [x] 2.3 Job `Core tests (Linux) and licences` with `build/check-licenses.py`
- [x] 2.4 `Build-Release.ps1` and `signing-test.yml` on `.slnx` and `dotnet test`; signing test green

## 3. Repository setup as code

- [x] 3.1 Copy `RepositoryState.ps1`, `Setup-Repository.ps1`, `Test-RepositorySetup.ps1`, `/setup-repository` and adapt names
- [ ] 3.2 Extract `build/signing/AzdoMcp.cer` from the signed `AzdoMcp.Manager.exe` of v2.6.0, thumbprint and expiry into `SECURITY.md`
- [ ] 3.3 Owner, local Claude Code with `gh`: `Setup-Repository.ps1 -WhatIf` (expected: no change), then `Test-RepositorySetup.ps1` all OK

## 4. Close

- [ ] 4.1 `openspec validate --all --strict`, CI green, pull request, owner review
- [ ] 4.2 After merge: `openspec archive align-with-mcp-family`
