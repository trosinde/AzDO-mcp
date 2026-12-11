## Why

AzDO MCP was the template for the other MCP servers, but the family has moved on: Outlook MCP and Intranet MCP use a
newer SDK, the `.slnx` solution format, Microsoft.Testing.Platform, stricter analyzers, a Linux job with a licence
check, a coverage gate and scripts that set and audit the GitHub repository state. AzDO MCP has none of these. Its
repository is hardened by hand and releases are signed, but the state is neither reproducible nor auditable and the
public part of the signing certificate is not in the repository.

## What Changes

- Build frame: SDK 10.0.403 with Microsoft.Testing.Platform, `AzdoMcp.sln` → `AzdoMcp.slnx`, `Directory.Build.props`
  with the family's analyzer and build settings, `.editorconfig`, `.gitattributes`; fix the analyzer findings.
- CI: new job `Core tests (Linux) and licences` (`build/check-licenses.py`), coverage gate Core ≥ 80 %
  (`build/coverage-gate.ps1`), tests through `dotnet test`; existing check names stay.
- Repository setup as code: `build/RepositoryState.ps1`, `build/Setup-Repository.ps1`, `build/Test-RepositorySetup.ps1`
  and the command `/setup-repository`, values as today on GitHub.
- Signing: extract the public certificate from the signed v2.6.0 release into `build/signing/AzdoMcp.cer` and its
  thumbprint into `SECURITY.md`; secrets and certificate stay.
- Close the two open changes first: `add-release-and-manual` (one owner check open) and `switch-to-english`
  (all tasks done, not archived).

## Capabilities

### New Capabilities
- `repository-setup`: desired GitHub repository state, applied and audited by script.

### Modified Capabilities
- `packaging`: build frame, CI checks, coverage gate, unchanged process model.

## Impact

- Build and CI files, `Directory.*.props`, solution file, test invocation; code only where analyzers require it.
- No behaviour change for users; no new runtime package.

## Out of scope

- Process model: AzDO MCP keeps one server process per client (decision 0009 in Intranet MCP); no stdio bridge.
- New tools or UI changes.
- A new signing certificate.
