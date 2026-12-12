# MCP clients

For your AI assistant to use the Azure DevOps tools, it must know the server. The page “MCP clients” in the Manager adds it with one click or provides a prompt with which the assistant sets itself up.

![Connect MCP clients with one card per tool](images/clients.png)

The entry is the same for all clients:

| Item | Value |
|---|---|
| Server name | `azure-devops` |
| Program | `%LOCALAPPDATA%\AzdoMcp\current\azdo-mcp.exe` (written out in the entry). For the portable version, the path in the extracted folder. For OpenCode in WSL, the same path as `/mnt/c/…`. |
| Argument | `--stdio` |

The entry contains no PAT, no collection URL and no project names. PATs stay encrypted in your user profile, never in a client configuration. At the top of the page, “Program” shows the path to the server with “Copy path” and the note “The path stays the same after updates. Every change makes a backup of the client file first.”

## One card per tool

The page has one card per tool. Each card has a toggle at the top right between the command-line and the desktop variant; it starts on the command-line side. A dot on each half of the toggle shows the status of that side, so you see both without switching.

| Tool | CLI | Desktop |
|---|---|---|
| Claude | Claude Code | Claude Desktop |
| GitHub Copilot | Copilot CLI | VS Code |
| OpenCode | OpenCode | OpenCode Desktop |

A side shows its name, “CLI” or “Desktop”, the status, where the entry is written, the entry itself, the buttons, the section “Setup prompt” and the test question.

## Status

| Status | Meaning |
|---|---|
| “set up” | The client has an entry for `azdo-mcp.exe`. For OpenCode with the detected format: “set up · format 1.x” or “set up · format 2.x”. |
| “not set up” | No entry yet |
| “check” (yellow) | OpenCode only: the entry `azure-devops` is under `mcp` and under `mcp` → `servers`. The side shows ““azure-devops” is under “mcp” and under “mcp” → “servers” – keep one”. |
| “File faulty” (red) | The configuration file of the client is not valid JSON. The Manager then writes nothing into it. |
| “copy to set up” | OpenCode in WSL: the Manager cannot see or write the file in WSL; copy the entry or the prompt. |
| “uses OpenCode config” | OpenCode Desktop: green when OpenCode is set up. |

If the Copilot CLI is not on the PATH, the Copilot CLI side says “Copilot CLI (“copilot”) not found on PATH – copy the command or write the file.” Writing the file still works.

The “Overview” shows the clients at the bottom with “active”, “set up” or “not set up” and the link “Connect”.

## One-click setup

| Side | Button | What happens |
|---|---|---|
| Claude Code | “Run” | Runs `claude mcp add --scope user azure-devops -- "<path>\azdo-mcp.exe" --stdio` if the Claude Code CLI is found. Otherwise it shows “Claude Code CLI (“claude”) not found. Copy the command and run it in a terminal.” |
| Claude Code | “Copy command” | Copies the same command to the clipboard. Run it in a terminal. |
| Claude Desktop | “Write to config” | Adds the server under `mcpServers` in `%APPDATA%\Claude\claude_desktop_config.json` |
| Copilot CLI | “Write to config” | Adds the server under `mcpServers` in `%USERPROFILE%\.copilot\mcp-config.json` |
| Copilot CLI | “Copy command” | Copies `copilot mcp add azure-devops -- "<path>\azdo-mcp.exe" --stdio` to the clipboard |
| VS Code | “User mcp.json” | Adds the server under `servers` in `%APPDATA%\Code\User\mcp.json`, so it applies to all workspaces |
| VS Code | “Workspace .vscode/mcp.json …” | Asks for a workspace folder and adds the server to its `.vscode\mcp.json` |
| OpenCode (Windows) | “Write to config” | Adds the server to `%USERPROFILE%\.config\opencode\opencode.jsonc` (or `opencode.json`): directly under `mcp` for OpenCode 1.x, under `mcp` → `servers` for 2.x – the Manager takes the format the file already uses; a new file gets 1.x. Comments in the file are kept. |
| OpenCode (Windows, WSL) | “Copy JSON” | Copies the entry. With “OpenCode runs in: WSL” it uses the `/mnt/c/…` path. |
| OpenCode Desktop | “Copy config path” | OpenCode Desktop has no configuration of its own: it uses the configuration of the OpenCode server it connects to (Windows or WSL). |

When writing to a file:

- The Manager only changes its own entry `azure-devops`. Other servers and settings stay unchanged and are never moved.
- It first makes a backup next to the file: `<file>.azdo-mcp-backup-<YYYYMMDDhhmmss>`.
- It then reports “Added” with the path of the file and of the backup. If it cannot write, it reports “Not added” and “The file was not changed.” with the reason.

Then restart the client so it loads the server.

## Setup prompt

Each side with an entry has the section “Setup prompt”. The text is folded; “Show prompt” unfolds it, “Hide prompt” folds it again. “Copy prompt” copies the full text in both states. Paste it into the assistant; the assistant then sets up the server itself. This helps if you want to follow the entry or if a file was edited by hand.

| Side | Where to paste | What the prompt asks for |
|---|---|---|
| Claude Code | “Paste into Claude Code” | Run the command `claude mcp add …`, remove an existing entry first, check the result with `claude mcp list` |
| Claude Desktop | “for an assistant with file access (e.g. Claude Code)” | Edit `claude_desktop_config.json`, add or replace the entry under `mcpServers`, then restart Claude Desktop |
| Copilot CLI | “Paste into Copilot CLI” | Run `copilot mcp add …`, replace an existing entry in `~/.copilot/mcp-config.json`, check the result with `copilot mcp list` |
| VS Code | “Paste into Copilot Chat in agent mode” | Add or replace the entry under `servers` in the user file `mcp.json`, then open “MCP: List Servers” in VS Code and start `azure-devops` |
| OpenCode | “Paste into OpenCode” | Run `opencode --version` first, then add or replace the entry directly under `mcp` (1.x) or under `mcp` → `servers` (2.x), move no other servers, then restart OpenCode. With WSL the prompt names `~/.config/opencode/opencode.json` and the `/mnt/c/…` path. |

All prompts ask the assistant to back up the file first, change nothing else (no tokens, headers or other servers either) and write valid JSON. They contain no PAT, no collection URL and no project name, so you can pass them on safely.

The prompt for Claude Desktop asks for editing a file. Paste it into an assistant with file access, e.g. Claude Code.

## Test question

After restarting the client, check the setup with the test question shown on each side:

> Which Azure DevOps projects do you know?

The assistant should name your configured projects with their short names, e.g. `SHOP`, `OPS` and `MUSTERLAB`, and the default project. If a default project is configured, the side also suggests a second question, e.g.:

> Show the open bugs in SHOP

If there is no answer or the assistant knows no projects:

- Was the client really restarted? Many clients load their servers only at start.
- Does the side show “set up”? If not, add it again.
- Are projects configured (see [Connections and projects](04-connections-and-projects.md))? Without projects, the server tells the assistant that no project is configured yet.
- Does the call appear in the “Log”? More causes are in [Messages and troubleshooting](09-messages-and-troubleshooting.md).

## Several clients at once

Each client starts its own instance of `azdo-mcp.exe`. All instances use the same connections and permissions. The Manager shows active clients in the “Overview” and in the tray menu (“Server running · N clients active”).

If you change connections, short names or permissions in the Manager, running servers reload them by themselves; restarting the client is not needed. “Restart” in the “Overview” or “Restart servers” in the tray menu makes all running servers reload connections and permissions immediately.
