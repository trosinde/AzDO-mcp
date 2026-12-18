# Development

## Requirements

| Tool | Version / note |
|---|---|
| Windows | x64. The WPF app, the setup, the signing and the screenshots can only be built and checked on Windows. |
| .NET SDK | as in [`global.json`](../global.json) (10.0.403 or a newer feature band; needed for `AzdoMcp.slnx`). `Build-Release.ps1` also finds a per-user SDK in `%LOCALAPPDATA%\Microsoft\dotnet`. |
| PowerShell | 7 (`pwsh`) for the scripts in `build/` |
| Velopack CLI `vpk` | as a local tool from [`dotnet-tools.json`](../dotnet-tools.json): `dotnet tool restore` |
| Microsoft Edge | only for the manual as PDF (headless); without Edge use `Build-Manual.ps1 -SkipPdf` |
| Node.js | 22, only for `openspec validate` |
| Git | – |

For test runs of the server, set `AZDOMCP_DATA` to a temporary folder so the real profile in
`%LOCALAPPDATA%\AzdoMcpData\` stays untouched.

## Build and test

```powershell
dotnet restore AzdoMcp.slnx
dotnet build AzdoMcp.slnx -c Release
dotnet test --solution AzdoMcp.slnx -c Release
openspec validate --all --strict
```

The tests (xUnit v3) run through Microsoft.Testing.Platform (`global.json`), with fakes for HTTP and DPAPI; they
need neither an Azure DevOps nor admin rights. `dotnet run --project tests/AzdoMcp.Tests` still works and runs the
same tests. `Directory.Build.props` turns on the .NET analyzers (`latest-recommended`) and the code style rules of
`.editorconfig`; every finding breaks the build. Rules are suppressed only in `.editorconfig`, with a reason.
`EnableWindowsTargeting` is set, so the whole solution also builds on Linux or WSL with a Linux SDK; do not mix
the Windows and the Linux SDK in the same clone (they overwrite each other's `obj/`).

Coverage like CI (line coverage of `AzdoMcp.Core`, gate in `build/coverage-gate.ps1`):

```powershell
dotnet test --solution AzdoMcp.slnx -c Release --coverage --coverage-output-format cobertura --results-directory TestResults
pwsh ./build/coverage-gate.ps1 -Results TestResults
python3 build/check-licenses.py AzdoMcp.slnx   # no GPL/AGPL dependency
```

## Build the manual

The user manual is Markdown in [`docs/manual/`](manual/) (`index.md` and chapters `NN-*.md`).
`build/Build-Manual.ps1` turns it into an HTML file with `build/ManualBuilder` and into a PDF with Edge:

```powershell
pwsh ./build/Build-Manual.ps1 -SkipPdf      # HTML only, also on Linux
pwsh ./build/Build-Manual.ps1               # HTML and PDF (Windows with Edge)
```

| Parameter | Default | Meaning |
|---|---|---|
| `-Version` | `<Version>` from `Directory.Build.props` | version on the title page |
| `-OutputDir` | `artifacts/manual` | output folder |
| `-Name` | `AzdoMcp-Manual` | file name of `.html` and `.pdf` |
| `-EdgePath` | searched | path to `msedge.exe` |
| `-SkipPdf` | – | build HTML only |
| `-Configuration` | `Release` | build configuration of the ManualBuilder |

A test (`ManualCompletenessTests` in `tests/AzdoMcp.Tests`) checks that the manual describes every tool, every
tool group, the modes, the footer texts and the command line.

## Screenshots

The pictures of the manual (`docs/manual/images/`) and of the README (`docs/assets/`) are screenshots of the real
Manager. `tools/Screenshots` (not in `AzdoMcp.slnx`, not shipped) starts the WPF views on a temporary profile with
placeholder data, an in-memory Azure DevOps (`tests/AzdoMcp.Tests/FakeAzdo.cs`) and two simulated MCP servers on a
private named pipe, one of them waiting for an approval. It renders each page at twice the size to PNG.

```powershell
dotnet run -c Release --project tools/Screenshots -- .
```

The argument is the repository root. The workflow “Screenshots” runs the same on a Windows runner for every pull
request that changes the Manager and uploads the pictures as artifact `screenshots`; commit them from there when the
UI changed. Details and the list of pictures: [`docs/manual/images/README.md`](manual/images/README.md).

## Build a release

```powershell
./build/Build-Release.ps1 -Version 2.5.0-rc.2                                              # unsigned
./build/Build-Release.ps1 -Version 2.5.0 -CertificateThumbprint <thumbprint>               # with an installed certificate
./build/Build-Release.ps1 -Version 2.5.0 -PfxPath <path.pfx> -PfxPassword (Read-Host -AsSecureString)
```

| Parameter | Default | Meaning |
|---|---|---|
| `-Version` | required | `x.y.z` or `x.y.z-suffix` |
| `-PfxPath` | – | certificate as PFX; imported into `Cert:\CurrentUser\My` for the build and removed afterwards |
| `-PfxPassword` | – | password of the PFX as `SecureString` (never in plain text on the command line) |
| `-CertificateThumbprint` | – | certificate that is already installed; excludes `-PfxPath` |
| `-TimestampUrl` | `http://timestamp.digicert.com` | timestamp server for the signature |
| `-OutputDir` | `artifacts/release` | output folder |
| `-SkipTests` | – | skip the tests (local only) |

Steps: restore, build, tests, publish both EXEs (self-contained win-x64) to `artifacts/pack`, add the manual PDF,
sign both EXEs if a certificate is given, portable ZIP, `vpk pack`, signature check with
`build/Test-ReleaseSignatures.ps1`, `SHA256SUMS.txt`. The script
stops with a non-zero exit code as soon as a step – including a test – fails. Without a certificate it warns
“release is NOT signed”.

Result in `artifacts/release`:

- `AzdoMcp-win-Setup.exe` – per-user setup, no admin rights
- `AzdoMcp-<version>-portable.zip` – no installation, no updates
- `AzdoMcp-<version>-full.nupkg`, `RELEASES`, `releases.win.json`, `assets.win.json` – Velopack updates
- `AzdoMcp-Manual-<version>.pdf` – user manual
- `AzdoMcp-<version>-commit-hooks.zip` – the `commit-msg` hook and its installers from `hooks/` (PowerShell scripts signed with a certificate)
- `SHA256SUMS.txt` – checksums of all other files

## Workflows

| Workflow | Trigger | Jobs and result |
|---|---|---|
| [CI](../.github/workflows/ci.yml) | push to `main`, pull request, manual | `Build and test (Windows)`: restore, build, tests, manual as HTML; artifacts `test-results-Windows` and `manual-html`. `OpenSpec validate`: `openspec validate --all --strict`. Both jobs are required checks for `main`. |
| [Release](../.github/workflows/release.yml) | tag `v*.*.*`, manual with an existing tag | check the tag, certificate from the secrets `SIGNING_PFX_BASE64` and `SIGNING_PFX_PASSWORD`, `Build-Release.ps1`, remove the certificate, GitHub release “AzDO MCP Manager v…” with the required assets. Regular releases without a certificate fail; prereleases (tag with `-`, e.g. `v2.5.0-rc.2`) may be unsigned. |
| [Signing test](../.github/workflows/signing-test.yml) | pull request that changes `build/Build-Release.ps1`, `build/Test-ReleaseSignatures.ps1`, `release.yml`, `signing-test.yml` or `dotnet-tools.json`; manual | creates a self-signed test certificate on the runner (trusted only there), builds signed with `Build-Release.ps1` and checks that a modified, an unsigned and a foreign-signed EXE each fail the signature check and name the file. Publishes nothing, needs no secret. |
| [Screenshots](../.github/workflows/screenshots.yml) | pull request that changes `src/AzdoMcp.Manager*`, `tools/Screenshots` or the workflow; manual | renders the screenshots with `tools/Screenshots` and uploads them as artifact `screenshots`. Commits nothing. |

## Project layout

```text
src/
  AzdoMcp.Core/           connections, DPAPI secrets, REST client, tools, log (net10.0)
  AzdoMcp.Server/         azdo-mcp.exe: --stdio and discover, MCP SDK (net10.0)
  AzdoMcp.Manager.Core/   view models, wizard, pipe host, client setup (net10.0, testable)
  AzdoMcp.Manager/        WPF tray app AzdoMcp.Manager.exe (net10.0-windows)
tests/
  AzdoMcp.Tests/          xUnit v3 (Microsoft.Testing.Platform), fakes for HTTP and DPAPI, completeness of the manual
build/
  Build-Release.ps1       release: build, tests, signing, packages, checksums
  Test-ReleaseSignatures.ps1  signature check of setup, full package and portable zip
  Build-Manual.ps1        manual as HTML and PDF
  ManualBuilder/          Markdown -> HTML (not in AzdoMcp.slnx, not shipped)
tools/
  Screenshots/            renders the real views to PNG for manual and README (not in AzdoMcp.slnx, not shipped)
docs/
  manual/                 user manual (Markdown), images/ with the pictures
  assets/                 pictures of the README
  ui-proposal/            original UI artboards (German, historical)
  konzept/                concepts (German, state at the time of writing)
openspec/                 requirements, decisions, tasks (spec-driven)
```

## Way of working: spec-driven with OpenSpec

Every feature starts as a requirement with scenarios, not as code.

1. Create a change in `openspec/changes/<change>/`: `proposal.md`, `design.md`, `tasks.md` and the spec deltas in
   `specs/`.
2. `openspec validate --all --strict` must pass.
3. Implement the tasks from `tasks.md` and tick them off, at least one automated test per requirement.
4. After merging, archive the change (`openspec/changes/archive/`); the specs in `openspec/specs/` then describe the
   current state.

If a rule in [`CLAUDE.md`](../CLAUDE.md) contradicts a spec: stop and ask the owner.

## Conventions

- C# latest, nullable on, warnings are errors. Package versions centrally in `Directory.Packages.props`.
- Everything in English: code, comments, commits, user interface, server messages and documentation.
- No real PATs, server URLs, names or customer data – placeholders `https://azdo.example.local/DefaultCollection`,
  “Max Muster”, projects SHOP, OPS, MUSTERLAB.

## Contributing

See [CONTRIBUTING.md](../CONTRIBUTING.md). Please report vulnerabilities only as described in
[SECURITY.md](../SECURITY.md).
