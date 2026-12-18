# Overview

## Purpose

AzDO MCP Manager connects AI assistants such as Claude Code, Claude Desktop, GitHub Copilot (CLI or VS Code) or OpenCode to Azure DevOps. The assistant can then query work items, pull requests, branches, builds, releases, test results and iterations and, if you allow it, create and change work items. Instead of clicking through Azure DevOps, you ask a question:

> Show the open bugs in SHOP · show me work item 4711 from SHOP

The following applies:

- **You decide what the AI may do.** For every tool group, tool, connection and project you set whether the assistant runs a tool right away (“Allowed”), needs your approval first (“Ask”) or does not see it at all (“Blocked”). Write is off for new projects until you enable it deliberately.
- **Never more than your permissions.** In a project, the assistant may do at most what your personal access token (PAT) and your project permissions in Azure DevOps allow. The settings in the Manager can only restrict this further.
- **Your PAT stays with you.** The PAT is encrypted with Windows DPAPI and can only be read by your Windows user. It is not in any AI client configuration, in any log or in any tool result.
- **No admin rights.** Installation and operation run without admin rights and without a UAC prompt, only in the profile of the signed-in user.
- **Everything stays local.** The programs only talk to your Azure DevOps. Server and Manager communicate over a local channel that only your Windows user can open; no network port is opened.

Azure DevOps Services (cloud) and Azure DevOps Server (on-prem) are supported, see [Requirements](02-requirements.md).

What AzDO MCP Manager does not do:

- It runs no Git operations (no clone, no commit, no push) and does not change pipelines, tests or iterations. It only writes work items, comments, links and attachments of work items.
- It does not judge content. Analyses, for example of review durations, return numbers; judging comments is up to the AI assistant.
- It runs on Windows only.

## How it works

```text
 AI assistant                azdo-mcp.exe                     Azure DevOps
 (Claude Code, ...)  stdio   (MCP server)          HTTPS + PAT   (Services or
      |  -------------------->  checks short name, ------------->   Server on-prem)
      |  <--------------------  permission, mode  <-------------
                                     |
                                     | local channel (this Windows user only)
                                     v
                            AzdoMcp.Manager.exe (tray)
                            connections, permissions, approvals, log
```

1. The AI client starts `azdo-mcp.exe --stdio` itself as soon as it needs tools. The “MCP clients” page of the Manager adds the entry for this (see [MCP clients](05-mcp-clients.md)).
2. When it connects, the server tells the assistant all configured projects with their short names, for example `SHOP`, and the default project. When you name a short name in a prompt, the assistant knows which Azure DevOps project is meant.
3. When the assistant calls a tool, the server checks whether the project is configured, whether your effective permission is enough, whether the write switch of the project is on and which mode applies (see [Permissions and approvals](06-permissions-and-approvals.md)).
4. With “Ask”, the server asks you: in the chat of the AI client if it can show such a question, otherwise through the Manager, which shows an approval window next to the clock with “Allow” and “Deny”. Without an answer, the call is denied after 2 minutes.
5. Only then does the server send the request with the PAT of the connection to Azure DevOps and return the result to the assistant.
6. Every call is in the log, with metadata only (time, client, tool, connection, duration, result), without field values or comment texts.

## Components

| Component | File | Task |
|---|---|---|
| MCP server | `azdo-mcp.exe` | Started by the AI client (`azdo-mcp.exe --stdio`), provides the Azure DevOps tools. Each client starts its own instance. There is also the command `azdo-mcp.exe discover` for project discovery without a user interface (see [Reference](11-reference.md)). |
| Manager | `AzdoMcp.Manager.exe` | Tray app “AzDO MCP Manager”: connections and PATs, projects, tools and permissions, approvals, MCP clients, log. Starts with the Windows sign-in and runs in the notification area of the taskbar. |
| Manual | `AzdoMcp-Manual.pdf` | This manual. It is in the program folder, in the portable ZIP and attached to every release as `AzdoMcp-Manual-<version>.pdf`. |
| User data | `%LOCALAPPDATA%\AzdoMcpData\` | Connections, encrypted PATs, permissions and log. Separate from the program folder; kept on updates and uninstall (see [Log and data](08-log-and-data.md)). |

Both programs bring their own .NET runtime. After installation they are in `%LOCALAPPDATA%\AzdoMcp\current\`; this path stays the same after updates.

The Manager does not need to run for the assistant to use tools with the mode “Allowed”. For approvals (“Ask”) it must run.

## The main window

![Overview page of AzDO MCP Manager with server status, figures, connections with projects and clients](images/overview.png)

Open the main window “AzDO MCP Manager” with a double-click on the icon in the notification area or with “Open manager” in the tray menu. The pages are on the left:

| Page | Content |
|---|---|
| “Overview” | Status of the server (“MCP server running” or “MCP server paused”) with “Export…” and “Import…” for the configuration, “Restart” and “Stop”, the figures “Connections”, “Tool calls today”, “Errors (24 h)” and “Open approvals”, the table “Connection / project” with permissions and status per project, and the list of clients |
| “Connections & PATs” | Add and edit connections, replace the PAT, discover projects, short names and default project (see [Connections and projects](04-connections-and-projects.md)) |
| “MCP clients” | Add the server to the AI clients (see [MCP clients](05-mcp-clients.md)) |
| “Tools & permissions” | Mode per group, tool, connection and project, write switch (see [Permissions and approvals](06-permissions-and-approvals.md)) |
| “Log” | All tool calls, open approvals, export (see [Log and data](08-log-and-data.md)) |

At the bottom left, the footer shows the installation type (“User installation · no admin” or “Portable · no admin”) and the version with the update status (see [Update and uninstall](10-update-and-uninstall.md)).

When you close the window, the Manager keeps running in the notification area. It only exits with “Exit” in the tray menu or with the command `azdo-mcp.exe exit` ([Reference](11-reference.md)).

## Terms

| Term | Meaning |
|---|---|
| **MCP** | Model Context Protocol: the standard through which AI clients use local programs as tools |
| **MCP client** | The AI assistant that starts the server and calls its tools, e.g. Claude Code |
| **Tool** | A function of the server, e.g. `get_work_item` or `update_work_item`. All tools are listed in [Tools](07-tools.md). |
| **Tool group** | The tools of one area, e.g. “Read work items” or “Git”. Modes can be set per group. |
| **Connection** | One collection with exactly one PAT, e.g. `https://azdo.example.local/DefaultCollection`. The configured projects belong to it. |
| **Project** | An Azure DevOps project that is configured in a connection. Only configured projects are reachable for the assistant. |
| **Short name** | Short label of a project such as `SHOP`, used to address it in a prompt |
| **Default project** | The project that applies when the assistant names no project |
| **PAT** | Personal access token: the access key you create in Azure DevOps |
| **PAT scope** | The areas granted when the PAT was created; applies to the whole collection |
| **Effective permission** | The most the server may do in a project: PAT scope combined with your project permissions in Azure DevOps, read and write per area |
| **Write switch** | Switch per project. Off = all write tools blocked for this project. |
| **Mode** | “Allowed”, “Ask” or “Blocked” |
| **Approval** | Your consent to a single tool call with the mode “Ask” |
