# MCP clients

For your AI assistant to use the Azure DevOps tools, it must know the server. The page “MCP clients” in the Manager adds it with one click or provides a prompt with which the assistant sets itself up.

![Connect MCP clients with one card per client](images/clients.png)

The entry is the same for all clients:

| Item | Value |
|---|---|
| Server name | `azure-devops` |
| Program | `%LOCALAPPDATA%\AzdoMcp\current\azdo-mcp.exe` (written out in the entry). For the portable version, the path in the extracted folder. |
| Argument | `--stdio` |

The entry contains no PAT, no collection URL and no project names. PATs stay encrypted in your user profile, never in a client configuration. At the bottom of the page, “Program” shows the path to the server with “Copy path” and the note “The path stays the same after updates. Adding the server makes a backup of the client configuration.”

## Status per client

Each card shows its status at the top right:

| Status | Meaning |
|---|---|
| “set up” | The client has an entry for `azdo-mcp.exe` |
| “not set up” | No entry yet |
| “check” (yellow) | OpenCode only: the file contains a block `servers` under `mcp` that OpenCode does not read, even if an entry `azure-devops` exists. The card shows ““servers” under “mcp” is not a valid entry – use the prompt or fix the file”. |
| “File faulty” (red) | The configuration file of the client is not valid JSON. The Manager then writes nothing into it. |

The “Overview” shows the same clients at the bottom with “active”, “set up” or “not set up” and the link “Connect”.

## One-click setup

| Client | Button | What happens |
|---|---|---|
| Claude Code | “Copy command” | Copies the command `claude mcp add --scope user azure-devops -- "<path>\azdo-mcp.exe" --stdio` to the clipboard. Run it in a terminal. |
| Claude Code | “Run” | Runs the same command directly if the Claude Code CLI is found. Otherwise it shows “Claude Code CLI (“claude”) not found. Copy the command and run it in a terminal.” |
| Claude Desktop | “Add to claude_desktop_config.json” | Adds the server under `mcpServers` in `%APPDATA%\Claude\claude_desktop_config.json` |
| OpenCode | “Add to opencode.jsonc” (or `opencode.json`) | Adds the server under `mcp` in `%USERPROFILE%\.config\opencode\opencode.jsonc`; comments in the file are kept |
| VS Code / GitHub Copilot | “User mcp.json” | Adds the server under `servers` in `%APPDATA%\Code\User\mcp.json`, so it applies to all workspaces |
| VS Code / GitHub Copilot | “Workspace .vscode/mcp.json …” | Asks for a workspace folder and adds the server to its `.vscode\mcp.json` |

When writing to a file:

- The Manager only changes its own entry `azure-devops`. Other servers and settings stay unchanged.
- It first makes a backup next to the file: `<file>.azdo-mcp-backup-<YYYYMMDDhhmmss>`.
- It then reports “Added” with the path of the file and of the backup. If it cannot write, it reports “Not added” and “The file was not changed.” with the reason.

Then restart the client so it loads the server.

## Setup prompt

Each card has the section “Setup prompt” with a ready text. Instead of the one-click entry, copy it with “Copy prompt” and paste it into the assistant; the assistant then sets up the server itself. This helps if you want to follow the entry, if a file was edited by hand, or if an invalid `servers` block must be fixed for OpenCode.

| Client | Where to paste | What the prompt asks for |
|---|---|---|
| Claude Code | “Paste into Claude Code” | Run the command `claude mcp add …`, remove an existing entry first, check the result with `claude mcp list` |
| Claude Desktop | “for an assistant with file access (e.g. Claude Code)” | Edit `claude_desktop_config.json`, add or replace the entry under `mcpServers`, then restart Claude Desktop |
| OpenCode | “Paste into OpenCode” | Add or replace the entry directly under `mcp`, move entries from an intermediate key `servers` up one level, then restart OpenCode |
| VS Code / GitHub Copilot | “Paste into GitHub Copilot agent mode” | Add or replace the entry under `servers` in the user file `mcp.json`, then open “MCP: List Servers” in VS Code and start `azure-devops` |

All prompts ask the assistant to back up the file first, change nothing else (no tokens, headers or other servers either) and write valid JSON. They contain no PAT, no collection URL and no project name, so you can pass them on safely.

The prompt for Claude Desktop asks for editing a file. Paste it into an assistant with file access, e.g. Claude Code.

## Test question

After restarting the client, check the setup with the test question shown on each card:

> Which Azure DevOps projects do you know?

The assistant should name your configured projects with their short names, e.g. `SHOP`, `OPS` and `MUSTERLAB`, and the default project. If a default project is configured, the card also suggests a second question, e.g.:

> Show the open bugs in SHOP

If there is no answer or the assistant knows no projects:

- Was the client really restarted? Many clients load their servers only at start.
- Does the card show “set up”? If not, add it again.
- Are projects configured (see [Connections and projects](04-connections-and-projects.md))? Without projects, the server tells the assistant that no project is configured yet.
- Does the call appear in the “Log”? More causes are in [Messages and troubleshooting](09-messages-and-troubleshooting.md).

## Several clients at once

Each client starts its own instance of `azdo-mcp.exe`. All instances use the same connections and permissions. The Manager shows active clients in the “Overview” and in the tray menu (“Server running · N clients active”).

If you change connections, short names or permissions in the Manager, running servers reload them by themselves; restarting the client is not needed. “Restart” in the “Overview” or “Restart servers” in the tray menu makes all running servers reload connections and permissions immediately.
