# Log and data

## Log

Every tool call of an AI assistant is logged – successful, failed, denied and blocked ones. So you can see at any time what an assistant did with your access to Azure DevOps. The page “Log” in AzDO MCP Manager shows the entries.

![Page “Log” with tool calls and an open approval](images/log.png)

### Columns

| Column | Content |
|---|---|
| Time | Time of the call |
| Client | Name of the assistant, e.g. “Claude Code”, “Claude Desktop”, “OpenCode”, “VS Code / Copilot” |
| Tool | Name of the tool, e.g. `get_work_item` |
| Conn. | Short name of the project, e.g. `SHOP` (“–” for tools without a project) |
| Duration | Duration of the call |
| Result | “OK”, an error with a short text (e.g. “401 PAT expired”, “403 scope missing”), “waiting for approval”, “denied” or “blocked” |

At the top you filter by connection (“All connections”), result (“All results”, “OK”, “Error”, “waiting for approval”, “denied”, “blocked”) and text (“Tool, work item ID …”). The open approval is on the right with “Allow” and “Deny”; if there is none, it reads “No open approval.”

### Export

“Export” saves the filtered entries as a CSV file in a place of your choice (suggestion `azdo-mcp-log-<YYYYMMDD>.csv`). The file has the columns `Time;Client;Tool;Connection;Duration (s);Result`, is UTF-8 encoded and separated by semicolons. The Manager then reports e.g. “42 entries exported:” with the path.

### What is logged – and what is not

The log contains **metadata** only:

- time, client, tool, short name of the project, duration, result
- whether the call was a write and, if so, the work item ID
- an ID that connects “waiting for approval” with the later result of the same request

The log **never** contains:

- PATs or Authorization headers
- field values of work items (title, description, state values etc.)
- comment texts
- contents of attachments

Example: when the assistant calls `add_work_item_comment`, the log shows the work item ID, not the comment text. The Manager states at the bottom of the page: “PATs and Authorization headers are never logged. Retention: 30 days, local.”

### Retention

The log is stored as one file per day in `%LOCALAPPDATA%\AzdoMcpData\logs\` (`audit-YYYYMMDD.jsonl`, one line per call). Server and Manager delete files older than 30 days automatically at start. If several servers run at the same time (e.g. Claude Code and VS Code), all write to the same daily file without mixing up lines. The log never leaves the computer.

## Data folder

All user data is in the user profile under:

```text
%LOCALAPPDATA%\AzdoMcpData\
```

The folder is deliberately separate from the program folder `%LOCALAPPDATA%\AzdoMcp\`. Updates, reinstallation and uninstall leave it unchanged ([Update and uninstall](10-update-and-uninstall.md)). The portable version uses the same data folder.

| File or folder | Content |
|---|---|
| `connections.json` | Connections (name, collection URL, reminder, PAT expiry date) and projects (short name, default project, write switch, checked permissions). Contains **no** PAT. |
| `permissions.json` | Modes under “Tools & permissions” (Allowed, Ask, Blocked) per group, tool, connection and project |
| `secrets\<id>.bin` | The PAT of a connection, encrypted with Windows DPAPI; `<id>` is the internal ID of the connection from `connections.json` |
| `logs\audit-YYYYMMDD.jsonl` | Log, one file per day, 30 days |
| `reminders.json` | When the reminder “Renew PAT” was last shown |
| `update.json` | Only if created: update source ([Update and uninstall](10-update-and-uninstall.md)) |
| `connections.v1.bak.json`, `connections.v2.bak.json` | Only after a migration: backup of the old `connections.json` from version 2.0 or 2.1 |

### How the PAT is protected

- The PAT is stored only encrypted with Windows DPAPI for the signed-in Windows user (`secrets\<id>.bin`). Only this user on this computer can decrypt it; a copied file is worthless on another computer or for another user.
- The PAT is never in plain text on disk, never in `connections.json`, never in the log, never in the results the assistant gets, and never in the configuration files of the MCP clients. The clients only start `azdo-mcp.exe --stdio`; the server reads the PAT itself.
- Error texts from Azure DevOps are cleaned before they are shown: if they contain the PAT or an Authorization value, it is replaced by `***`.
- A PAT that can no longer be decrypted (e.g. after IT reset the Windows password or after the profile was copied to another computer) is shown as “PAT not readable – please replace it”. Enter it again under “Connections & PATs”.

### Old plain-text configuration

If the Manager finds a `config.json` of the predecessor version 1 with PATs in plain text, the overview shows e.g. “1 PAT found in plain text”. “Import” groups the entries per collection into connections, stores the PATs encrypted and deletes the old file.

### What is not stored

- no content from Azure DevOps (work items, code, test results) – the server queries anew on every call and passes the result only to the assistant
- no telemetry; the Manager and the server only talk to your Azure DevOps and, if configured, to the update source

### Another data folder (`AZDOMCP_DATA`)

If the environment variable `AZDOMCP_DATA` is set, Manager and server use this folder instead of `%LOCALAPPDATA%\AzdoMcpData\`. This is meant for tests and demos, so your real connections stay untouched. Do not set the variable for normal operation. Manager and server must see the same folder, otherwise the server does not find the configured projects.
