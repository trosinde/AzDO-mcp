# Tasks

## 1. Protocol and command

- [x] 1.1 Message types `shutdown` / `shutdown-result`, fields `Stopped` / `Remaining` (D1). Verify: `ExitCommandTests`
- [x] 1.2 `ManagerHost` handles `shutdown`, raises `ShutdownRequested` (D2). Verify: `ExitCommandTests.Stops_manager_and_server_instances`
- [x] 1.3 `ExitCommand` with outputs and exit codes (D3). Verify: `ExitCommandTests` (not running, stopped, remaining, no response)
- [x] 1.4 `--force` kills remaining processes from the program folder (D4). Verify: `ExitCommandTests.Force_kills_after_no_response` (fake killer)

## 2. Executables

- [x] 2.1 `azdo-mcp.exe exit [--force]`, usage text. Verify: CI build, `ManualCompletenessTests`
- [x] 2.2 `AzdoMcp.Manager.exe --exit [--force]`: attach console, run before WPF (D5); `App` writes audit record and exits. Verify: CI build (Windows)
- [ ] 2.3 Owner, Windows: Manager in tray with two clients, `azdo-mcp.exe exit` → tray icon gone, no `AzdoMcp*` process, output and `$LASTEXITCODE` 0; run again → "not running"

## 3. Docs

- [x] 3.1 Manual chapter 11: `exit` and `--exit`, exit codes 4 and 5. Verify: `ManualCompletenessTests`
- [x] 3.2 `openspec validate --all --strict`, CI green, pull request #14
