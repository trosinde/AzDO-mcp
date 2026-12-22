# Reference

## Command line azdo-mcp.exe

Path (installed version): `%LOCALAPPDATA%\AzdoMcp\current\azdo-mcp.exe`. For the portable version, the file is in the extracted folder.

```text
azdo-mcp.exe --stdio
azdo-mcp.exe discover <connection> [--apply]
azdo-mcp.exe config export [<file>]
azdo-mcp.exe config import <file>
azdo-mcp.exe exit [--force]
azdo-mcp.exe --version
```

General:

- All commands run without admin rights and only for the signed-in Windows user, because they read that user's encrypted PATs.
- The program writes messages and help to the error output (stderr). With `--stdio`, the standard output belongs to the MCP protocol.
- Without a command or with an unknown command, the program shows a short help (“MCP server for Azure DevOps”, “Usage:  azdo-mcp.exe --stdio”) and exits with exit code 2.

Exit codes:

| Code | Meaning |
|---|---|
| 0 | Success (with `--stdio`: server exited normally) |
| 1 | `discover`: connection unknown, configuration invalid, PAT not readable or Azure DevOps unreachable; `config`: file not readable, not a configuration file or short name already in use |
| 2 | Called without `--stdio` and without a known command |
| 3 | Not started on Windows: “Storing PATs needs Windows (DPAPI).” |
| 4 | `exit`: server instances did not exit within 5 seconds |
| 5 | `exit`: the Manager did not respond or did not end within 10 seconds |

### `--stdio`

Starts the MCP server. The Manager enters this call into the clients on the page “MCP clients”; the client starts the server itself and talks to it over standard input and output. You do not start it by hand.

At start, the server creates the data folder, deletes log files older than 30 days and connects to the Manager (for approvals). If the Manager is not running, the server works anyway; tools with the mode “Ask” are then denied. Several servers at the same time (one server per client) are normal.

Example Claude Code (the page “MCP clients” does this with one click):

```text
claude mcp add --scope user azure-devops -- "%LOCALAPPDATA%\AzdoMcp\current\azdo-mcp.exe" --stdio
```

In the command the page copies, the path is written out instead of `%LOCALAPPDATA%`.

### `discover`

Discovers the projects of a connection without a user interface – the counterpart of “Discover projects” and “Rescan” in the Manager, e.g. for IT scripts. The connection must already exist in the Manager (collection URL and PAT).

```text
azdo-mcp.exe discover <connection>
azdo-mcp.exe discover <connection> --apply
```

| Part | Meaning |
|---|---|
| `<connection>` | Name of the connection as shown under “Connections & PATs”, e.g. `azdo-example` |
| without `--apply` | Shows projects and permissions. **Changes nothing.** |
| `--apply` | Takes over new projects with the default (read allowed, write ask, write switch off), updates the checked permissions of existing projects and marks projects that are no longer visible. Existing settings (short names, write switch, modes) stay unchanged; nothing is deleted. |

Discovery sends only read requests to Azure DevOps and a check with `validateOnly`, which creates no work item. The PAT never appears in the output.

Sample output:

```text
Connection azdo-example · azdo.example.local · signed in as Max Muster
PAT scope (read/write): Work Items yes/yes · Code yes/n/a · Pipelines yes/n/a · Test yes/n/a · Iterations yes/n/a · Wiki yes/n/a

Permissions per area as read/write: yes, no, n/a = not testable, ? = not checked yet.
Project                          Work items    Code          Pipelines     Test          Iterations    Wiki          Status
SHOP                             yes/yes       yes/n/a       yes/n/a       yes/n/a       yes/n/a       yes/n/a       configured · writes with approval
OPS                              yes/no        yes/n/a       yes/n/a       yes/n/a       yes/n/a       yes/n/a       configured · read only · no project permission to edit
Musterlab                        yes/yes       yes/n/a       yes/n/a       yes/n/a       yes/n/a       yes/n/a       new

1 new, 0 changed, 0 no longer visible. Nothing changed – apply with --apply.
```

With `--apply` the output ends with a line such as: “Applied: 1 new projects (read allowed, write ask, write switch off), permissions of 2 projects updated, 0 marked as no longer visible.” New projects get a suggested short name that you can change in the Manager.

Messages:

| Message (stderr) | Cause |
|---|---|
| “Usage: azdo-mcp discover <connection> [--apply]” | The name of the connection is missing. |
| “Unknown connection “xyz”.” followed by “Connections: …” or “No connection configured.” | Name misspelled or connection not created. |
| “PAT for azdo-example not readable – please replace it” | Enter the PAT again in the Manager ([Messages and troubleshooting](09-messages-and-troubleshooting.md)). |
| Errors from Azure DevOps, e.g. “401 PAT expired or invalid.” | See [Messages and troubleshooting](09-messages-and-troubleshooting.md). |

Running servers notice the `connections.json` changed with `--apply` by themselves and send the client the new tool list. If in doubt, choose “Restart” in the “Overview”.

### `config`

Exports and imports the configuration without PATs – the counterpart of “Export…” and “Import…” on the page “Overview”. Rules and file format: [Log and data](08-log-and-data.md).

```text
azdo-mcp.exe config export
azdo-mcp.exe config export azdo-mcp-config.json
azdo-mcp.exe config import azdo-mcp-config.json
```

| Part | Meaning |
|---|---|
| `export` without a file | Writes the file to the standard output. |
| `export <file>` | Writes the file. |
| `import <file>` | Imports **at once, without asking**, and then lists what it changed and what it ignored. Only what the file contains is overwritten; nothing is deleted. If a short name is already in use, nothing is imported (exit code 1). |

Running servers notice the change by themselves.

### `exit`

Stops AzDO MCP completely – e.g. for scripts, before a manual update or to clean up: the Manager asks every running server instance to exit, removes its tray icon and exits. The command waits until the Manager has ended and opens no window.

```text
azdo-mcp.exe exit
azdo-mcp.exe exit --force
```

| Output | Exit code |
|---|---|
| “AzDO MCP stopped (2 server instances).” | 0 |
| “AzDO MCP is not running.” – nothing to do | 0 |
| “1 server instances did not exit.” – the Manager exits anyway | 4 |
| “AzDO MCP Manager did not respond.” | 5 |

With `--force`, in the cases with exit code 4 and 5 the remaining processes `AzdoMcp.Manager.exe` and `azdo-mcp.exe` from the same program folder are ended (“Ended N processes.”); the exit code is then 0 if none is left. Without `--force`, nothing is ended by force.

Pending approvals are denied with “Manager exited”. The clients start the server again on their next call; without the Manager, tools with the mode “Ask” are denied until you start the Manager again. “Start with Windows” stays as it is. In the “Log” the exit appears with the client “command line” and the tool “exit”.

Example PowerShell:

```text
& "$env:LOCALAPPDATA\AzdoMcp\current\azdo-mcp.exe" exit
$LASTEXITCODE
```

### `--version`

Prints name and version of the server (`azdo-mcp <version>`), exit code 0.

## Command line AzdoMcp.Manager.exe

| Call | Effect |
|---|---|
| `AzdoMcp.Manager.exe` | Starts the Manager and opens the window. If it is already running, a second start only brings the window to the front. |
| `AzdoMcp.Manager.exe --minimized` | Starts the Manager as a tray icon only. This is how “Start with Windows” and the restart after an update start it. |
| `AzdoMcp.Manager.exe --exit [--force]` | Same as `azdo-mcp.exe exit`: stops the running Manager and all server instances, opens no window. The Manager is a Windows program, so PowerShell and cmd do not wait for it; for scripts that check the exit code use `azdo-mcp.exe exit`. |

## Paths

| Path | Content |
|---|---|
| `%LOCALAPPDATA%\AzdoMcp\` | Program folder of the installed version; deleted on uninstall |
| `%LOCALAPPDATA%\AzdoMcp\current\azdo-mcp.exe` | MCP server; the path stays the same on updates |
| `%LOCALAPPDATA%\AzdoMcp\current\AzdoMcp.Manager.exe` | AzDO MCP Manager |
| `%LOCALAPPDATA%\AzdoMcpData\` | User data; kept on update and uninstall |
| `%LOCALAPPDATA%\AzdoMcpData\logs\` | Log, one file per day; page “Log” in the Manager |
| `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, value `AzdoMcpManager` | “Start with Windows” (only when on) |
| Start menu “AzDO MCP Manager” | Shortcut of the installed version |

## Files in the data folder

| File | Content | Change by hand? |
|---|---|---|
| `connections.json` | Connections and projects, no PATs | No, use the Manager |
| `permissions.json` | Modes under “Tools & permissions” | No, use the Manager |
| `secrets\<id>.bin` | PAT per connection, DPAPI-encrypted | No |
| `logs\audit-YYYYMMDD.jsonl` | Log (metadata only), 30 days | No |
| `reminders.json` | Last display of the PAT reminder per connection | No |
| `update.json` | Update source (`source`, optional `checkOnStart`) | Yes, see [Update and uninstall](10-update-and-uninstall.md) |
| `connections.v1.bak.json`, `connections.v2.bak.json` | Backups from a migration | Only to go back to an older version |

Details: [Log and data](08-log-and-data.md).

## Configuration files of the MCP clients

The Manager adds the server under the name `azure-devops` and first makes a backup `<file>.azdo-mcp-backup-<YYYYMMDDhhmmss>`.

| Client | File | Section |
|---|---|---|
| Claude Code | `%USERPROFILE%\.claude.json` (entry via `claude mcp add --scope user`) | `mcpServers` |
| Claude Desktop | `%APPDATA%\Claude\claude_desktop_config.json` | `mcpServers` |
| OpenCode | `%USERPROFILE%\.config\opencode\opencode.json` or `opencode.jsonc` | `mcp` |
| VS Code / GitHub Copilot | `%APPDATA%\Code\User\mcp.json`, for a workspace `.vscode\mcp.json` | `servers` |

No entry contains a PAT or a server URL – only the path to `azdo-mcp.exe` and `--stdio`.

## Environment variables

| Variable | Effect |
|---|---|
| `AZDOMCP_DATA` | Another data folder instead of `%LOCALAPPDATA%\AzdoMcpData\`, e.g. for tests or demos. Manager and server must see the same value. Do not set it for normal operation. |

## Tool groups and modes

| Tool group | Area |
|---|---|
| Read work items | Work Items, read |
| Write work items | Work Items, write |
| Git | Code, read |
| Write pull requests | Code, write |
| Read wiki | Wiki, read |
| Write wiki | Wiki, write |
| Pipelines | Pipelines, read |
| Test | Test, read |
| Planning | Iterations, read |
| System | – |

Modes per group, tool, connection and project: “Allowed” (the AI runs it right away), “Ask” (question in the chat of the client if it can, otherwise approval window; denied after 2 min without an answer), “Blocked” (the tool is not offered). The single tools are in the chapter [Tools](07-tools.md), the rules in the chapter [Permissions and approvals](06-permissions-and-approvals.md).
