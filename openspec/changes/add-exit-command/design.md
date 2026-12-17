# Design

## D1 Protocol

Two new message types on the existing Manager pipe (current user only):

- `shutdown` (command → Manager): asks the Manager to shut down.
- `shutdown-result` (Manager → command): `ProcessId` = Manager process, `Stopped` = server instances that exited,
  `Remaining` = server instances still connected after the wait.

The command connects without `register`, so it never shows up as a server instance.

## D2 Manager side

`ManagerHost` handles `shutdown`: counts the registered instances, calls `RequestServersExitAsync(5 s)`, sends
`shutdown-result` and raises `ShutdownRequested`. `App` writes the audit record (client "command line", tool "exit",
result "N server instances stopped") and runs the same `ExitApp` as the tray menu: approval windows close, pending
approvals end with "Manager exited" on the server side, the tray icon is removed.

## D3 Command

`ExitCommand` in `AzdoMcp.Core.Ipc` so both executables share it and it is testable on Linux:

1. Connect (2 s). No pipe → "AzDO MCP is not running." exit code 0.
2. Send `shutdown`, wait for `shutdown-result` (10 s in total for steps 2–3).
3. Wait until the Manager process has exited (pipe end of stream plus process wait).

| Case | Output (stdout) | Exit code |
|---|---|---|
| Stopped | `AzDO MCP stopped (N server instances).` | 0 |
| Not running | `AzDO MCP is not running.` | 0 |
| Server instances still running after 5 s | `N server instances did not exit.` (Manager exits anyway) | 4 |
| Manager did not answer or did not exit within 10 s | `AzDO MCP Manager did not respond.` | 5 |

Codes 1–3 are already taken by `azdo-mcp.exe` (`discover`, usage, not Windows), so the new ones start at 4.

With `--force`, cases 4 and 5 kill the remaining processes (D4) and print `Ended N processes.`; exit code 0 when
none remains, otherwise the original code.

## D4 Process kill (only with --force)

Candidates: processes named `AzdoMcp.Manager` or `azdo-mcp` whose executable lies in the same folder as the
calling executable, owned by the current session, excluding the calling process. Processes of other users cannot
be opened without admin rights and are skipped.

## D5 Console output of the Manager

`AzdoMcp.Manager.exe` is a GUI program. With `--exit` it attaches to the parent console
(`AttachConsole(ATTACH_PARENT_PROCESS)`) for its output and exits before WPF starts. PowerShell and cmd do not wait
for GUI programs, so the manual recommends `azdo-mcp.exe exit` for scripts that check the exit code.
