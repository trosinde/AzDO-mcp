# Proposal

## Why

The tray menu is the only way to exit AzDO MCP. Scripts, IT tooling and manual updates need a command that shuts
down the Manager (tray icon) and all running server instances without clicking.

## What changes

- New command `AzdoMcp.Manager.exe --exit` and the same as `azdo-mcp.exe exit` (console program, so the exit code
  works in PowerShell and cmd without `Start-Process -Wait`). Both accept `--force`.
- A running Manager is asked over its pipe to shut down: it asks every server instance to exit (as before an update,
  at most 5 s), writes an audit record, removes the tray icon and exits. The command waits until the Manager process
  is gone (at most 10 s) and never opens a window or a tray icon itself.
- If no Manager runs, the command does nothing and reports success.
- `--force`: if the Manager does not respond or server instances do not exit, the remaining `AzdoMcp.Manager.exe` and
  `azdo-mcp.exe` processes of the current user from the same program folder are killed. Without `--force` nothing
  is ever killed.
- The tray menu "Exit" is unchanged: it exits only the Manager.

## Impact

- `src/AzdoMcp.Core/Ipc` (new message types, `ExitCommand`), `src/AzdoMcp.Manager.Core/Ipc/ManagerHost.cs`,
  `src/AzdoMcp.Manager/Program.cs` and `App.xaml.cs`, `src/AzdoMcp.Server/Program.cs`.
- Spec `tray` (new requirement), manual chapter 11 "Reference".
- No new packages, no admin rights, the pipe stays restricted to the current user.
