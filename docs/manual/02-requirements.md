# Requirements

## Windows

| Item | Requirement |
|---|---|
| Operating system | Windows 10 or Windows 11, 64-bit (x64) |
| .NET | Not needed. Both programs bring their own runtime. |
| Rights | A normal user account is enough. Installation and operation need no admin rights and cause no UAC prompt. |
| Location | In the profile of the signed-in user: program in `%LOCALAPPDATA%\AzdoMcp\`, data in `%LOCALAPPDATA%\AzdoMcpData\`. The portable version runs from any folder you can write to. |
| Company policies | If AppLocker or WDAC block programs in `%LOCALAPPDATA%`, you need an exception from IT or the portable version (see [Installation](03-installation.md)). |
| Network | HTTPS access to your collection. For approvals the Manager opens no network port; server and Manager communicate locally. |

Every Windows user has their own connections and PATs. A PAT stored under one user cannot be decrypted under another user.

## Azure DevOps

| Item | Requirement |
|---|---|
| Edition | Azure DevOps Services (cloud) or Azure DevOps Server (on-prem) |
| On-prem version | The server uses REST API version 6.0. Azure DevOps Server therefore needs version 2020 or later. |
| Address | The collection URL, e.g. `https://azdo.example.local/DefaultCollection`. For Azure DevOps Services it is the address of your organization. The address must start with `https://`. |
| Access | A personal access token (PAT) of your own account, e.g. of “Max Muster”. One PAT applies to all projects of a collection. |
| Project permissions | The server can never do more in a project than you can. If you lack the permission to edit work items in Azure DevOps, the assistant cannot write there either. |

## Create a PAT and scopes per area

You create a PAT in Azure DevOps in the user settings under “Personal access tokens”. The button “Create PAT ↗” in the Manager opens this page for the entered collection directly in the browser.

When creating it, choose “Custom defined” and only the scopes you need. AzDO MCP Manager distinguishes six areas:

| Area in the Manager | Scope in the PAT | Tool groups | Required? |
|---|---|---|---|
| Work Items | Work Items: Read, for writing Read & write | “Read work items”, “Write work items” | Recommended. Read & write only if the assistant should create or change work items. |
| Code | Code: Read, for pull requests Read & write | “Git”, “Write pull requests” | Recommended. Read & write only if the assistant should open pull requests. |
| Pipelines | Build: Read, for releases also Release: Read | “Pipelines” | Only for builds and releases |
| Test | Test Management: Read | “Test” | Recommended |
| Iterations | Work Items: Read | “Planning” | Covered by the Work Items scope |
| Wiki | Wiki: Read, for writing Read & write | “Read wiki”, “Write wiki” | Only for the project wiki. Read & write only if the assistant should create, change, move or delete pages. |

The setup wizard recommends: “Work Items (Read & write), Code (Read), Test Management (Read)”.

A missing scope is not an error: the connection test shows the area with “no”, and the tools of this area are blocked for all projects of the connection. You can replace the PAT later (see [Connections and projects](04-connections-and-projects.md)).

Notes on the PAT:

- Note the expiry date. The Manager reminds you before it expires (“PAT valid until”, “Reminder”).
- The Manager stores the PAT encrypted (Windows DPAPI, your Windows user only). After saving, it can no longer be shown, only replaced.
- Never enter the PAT into an AI client, a prompt or a client configuration. This is not needed; the server reads it from the encrypted store itself.

> **Note:** The Manager checks write for work items only, with a probe that creates nothing. Whether you could write in code, pipelines, test, iterations and wiki cannot be checked without a real write; the Manager shows “n/a” there. This restricts nothing: Azure DevOps decides when the assistant opens a pull request or writes a wiki page.

## Supported MCP clients

| Client | Setup in the Manager | Configuration |
|---|---|---|
| Claude Code | Copy the command or run it directly | via the command `claude mcp add` (user scope) |
| Claude Desktop | Entry with one click | `%APPDATA%\Claude\claude_desktop_config.json` |
| GitHub Copilot CLI | Entry with one click or copy the command | `%USERPROFILE%\.copilot\mcp-config.json` or the command `copilot mcp add` |
| OpenCode 1.x and 2.x | Entry with one click; in WSL copy the entry or the prompt | `%USERPROFILE%\.config\opencode\opencode.jsonc` (or `opencode.json` if only that file exists); in WSL `~/.config/opencode/opencode.json` |
| OpenCode Desktop | no configuration of its own | uses the configuration of the OpenCode server it connects to |
| VS Code / GitHub Copilot | Entry with one click, for the user or a workspace | `%APPDATA%\Code\User\mcp.json` or `.vscode\mcp.json` in the workspace |

The client must be installed. For Claude Code, the command `claude` must be on the search path so that “Run” works; otherwise copy the command. For VS Code, use GitHub Copilot in agent mode. Details in [MCP clients](05-mcp-clients.md).

Other MCP clients that start local servers over stdio usually work too. Enter the command `%LOCALAPPDATA%\AzdoMcp\current\azdo-mcp.exe` with the argument `--stdio` there by hand.
