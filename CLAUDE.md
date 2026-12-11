# AzDO MCP Manager v2

MCP server for Azure DevOps (Server on-prem and Services) in .NET 10 plus a WPF tray app
that manages connections/PATs, tool permissions and approvals. Windows only.

## Hard rules

- No admin rights, no UAC. Never write outside the user profile
  (`%LOCALAPPDATA%`, `%APPDATA%`, `%USERPROFILE%`, `HKCU`).
- User data lives in `%LOCALAPPDATA%\AzdoMcpData\` – never in the program folder
  (`%LOCALAPPDATA%\AzdoMcp\` is the installer root and is deleted on uninstall).
- PATs only DPAPI-encrypted (CurrentUser). Never in plain text on disk, in logs, in tool
  results, in client configs, in tests or in commits. Error texts go through `SecretScrubber`.
- No real PATs, server URLs, names or customer data in code, tests, docs or commits.
  Use placeholders: `https://azdo.example.local/DefaultCollection`, "Max Muster".
- No new NuGet packages in `AzdoMcp.Core`, `AzdoMcp.Server`, `AzdoMcp.Manager.Core`
  without asking the owner. Versions are pinned centrally in `Directory.Packages.props`.
- stdout of `azdo-mcp.exe` belongs to the MCP transport – diagnostics only to stderr.
- Audit log: metadata only (no field values, comment texts, attachment contents).
- Discovery never writes to Azure DevOps; the only non-read request is the `validateOnly` work item probe.
- A connection is one collection + one PAT; tools address projects by alias. Discovery and rescan never
  overwrite existing project settings.
- If a rule here conflicts with a spec under `openspec/`: stop and ask.

## Layout

| Path | What |
|---|---|
| `src/AzdoMcp.Core` | connections, DPAPI secrets, REST client, 32 tools, audit log (net10.0) |
| `src/AzdoMcp.Server` | `azdo-mcp.exe --stdio` and `discover` CLI, MCP SDK glue (net10.0) |
| `src/AzdoMcp.Manager.Core` | view models, wizard, pipe host, client setup (net10.0, testable) |
| `src/AzdoMcp.Manager` | WPF tray app, views `*View.xaml` (net10.0-windows) |
| `tests/AzdoMcp.Tests` | xUnit v3 on Microsoft.Testing.Platform, fakes for HTTP and DPAPI |
| `openspec/` | specs and changes (spec-driven); read before changing behaviour |
| `docs/ui-proposal/` | original UI artboards (German, historical; the app texts are authoritative) |
| `build/` | `Build-Release.ps1` (release), `Build-Manual.ps1` + `ManualBuilder/` (manual, not in `AzdoMcp.slnx`), `coverage-gate.ps1`, `check-licenses.py`, repository setup (`Setup-Repository.ps1`, `Test-RepositorySetup.ps1`, `RepositoryState.ps1`) |
| `docs/manual/` | user manual (English), `images/` are screenshots of the real views from `tools/Screenshots` |
| `docs/assets/` | README images |
| `docs/development.md` | developer docs: build, tests, screenshots, release, workflows |
| `tools/Screenshots` | dev-only WPF tool that renders the real views to PNG (Windows, workflow `screenshots.yml`) |

## Commands

```powershell
dotnet build AzdoMcp.slnx
dotnet test --solution AzdoMcp.slnx               # all tests (Microsoft.Testing.Platform)
openspec validate --all --strict
pwsh ./build/Build-Manual.ps1 -SkipPdf            # manual as HTML -> artifacts/manual
./build/Build-Release.ps1 -Version x.y.z          # release build -> artifacts/release (Windows)
dotnet run -c Release --project tools/Screenshots -- .   # re-render manual/README screenshots (Windows)
```

## CI and repository

- `ci.yml`: `Build and test (Windows)` (build, tests with coverage, coverage gate for `AzdoMcp.Core`,
  manual HTML), `OpenSpec validate`, `Core tests (Linux) and licences` (`build/check-licenses.py`, no GPL/AGPL).
  Keep these check names: the ruleset "main protection" requires the first two.
- `signing-test.yml`: signed build with a throwaway certificate and tamper check when release scripts change.
- Repository state as code: `build/RepositoryState.ps1`, applied by `build/Setup-Repository.ps1` and audited by
  `build/Test-RepositorySetup.ps1` (or `/setup-repository`). Owner only, local session with `gh` admin rights;
  cloud sessions cannot set rulesets or secrets.

From WSL use the Windows SDK: `/mnt/c/Users/<user>/AppData/Local/Microsoft/dotnet/dotnet.exe`.
Set `AZDOMCP_DATA` to a temp folder for manual server runs so the real profile stays untouched.

## Conventions

- C# 14, nullable on, warnings are errors; .NET analyzers `latest-recommended` and code style from `.editorconfig`
  are enforced in the build. Suppress a rule only in `.editorconfig`, with a reason.
- Everything in English: user-facing strings, server messages, docs, code and commits.
- Small thematic commits, English messages.
