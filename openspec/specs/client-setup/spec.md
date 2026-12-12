# client-setup Specification

## Purpose
Lets the user register azdo-mcp.exe in supported MCP clients with one click, without putting any PAT into a client configuration.

## Requirements

### Requirement: Supported clients
The Manager SHALL support three tools, each with a command-line and a desktop variant: Claude (Claude Code, Claude Desktop), GitHub Copilot (Copilot CLI, VS Code) and OpenCode (OpenCode, OpenCode Desktop). For Claude Code, Claude Desktop, Copilot CLI, VS Code and OpenCode it SHALL detect whether an `azure-devops` entry pointing to `azdo-mcp` exists and show "set up" or "not set up".

#### Scenario: Detect existing entry
- **WHEN** `claude_desktop_config.json` contains a server entry pointing to `azdo-mcp.exe`
- **THEN** Claude Desktop shows "set up"

#### Scenario: Copilot CLI detected
- **WHEN** `%USERPROFILE%\.copilot\mcp-config.json` contains `mcpServers` → `azure-devops` pointing to `azdo-mcp.exe`
- **THEN** Copilot CLI shows "set up"

### Requirement: Server entry content
Every written entry SHALL use the server name `azure-devops`, the command `%LOCALAPPDATA%\AzdoMcp\current\azdo-mcp.exe` (expanded) and the argument `--stdio`, and SHALL contain no PAT, URL or environment secret.

#### Scenario: No secrets in client config
- **WHEN** an entry is written for any client
- **THEN** the client file contains no PAT and no collection URL

### Requirement: Claude Code
For Claude Code the Manager SHALL offer "Copy command" (`claude mcp add --scope user azure-devops -- "<exe>" --stdio`) and "Run", which runs the command if the `claude` CLI is found.

#### Scenario: CLI missing
- **WHEN** "Run" is clicked and `claude` is not on PATH
- **THEN** the Manager says the CLI was not found and the command stays copyable

### Requirement: File-based clients
For Claude Desktop (`%APPDATA%\Claude\claude_desktop_config.json`), Copilot CLI (`%USERPROFILE%\.copilot\mcp-config.json`), OpenCode (`%USERPROFILE%\.config\opencode\opencode.jsonc` or `opencode.json`) and VS Code (user `%APPDATA%\Code\User\mcp.json` or workspace `.vscode\mcp.json`) the Manager SHALL add or update only its own entry and keep all other content.

#### Scenario: Keep other servers
- **WHEN** the Claude Desktop config already lists other MCP servers
- **THEN** after writing they are unchanged and `azure-devops` is added

#### Scenario: JSONC comments kept
- **WHEN** `opencode.jsonc` contains comments
- **THEN** the comments are still present after writing

### Requirement: Backup before writing
Before changing a client file the Manager SHALL save a copy next to it named `<file>.azdo-mcp-backup-<yyyyMMddHHmmss>`.

#### Scenario: Backup created
- **WHEN** an entry is written to an existing file
- **THEN** a backup with the original content exists

#### Scenario: Invalid client file
- **WHEN** the client file is not valid JSON
- **THEN** the Manager does not write and reports the parse error

### Requirement: Setup prompt per client
For Claude Code, Claude Desktop, Copilot CLI, VS Code and OpenCode (Windows and WSL) the Manager SHALL provide a setup prompt in English that a user can paste into an AI assistant. It SHALL name the server name `azure-devops`, the program path, the client's config location and the exact entry, and SHALL tell the assistant to back up the file first, keep all other content and write valid JSON.

#### Scenario: Claude Code prompt
- **WHEN** the Claude Code prompt is shown
- **THEN** it asks to run `claude mcp add --scope user azure-devops -- "<exe>" --stdio` and to check the result with `claude mcp list`

#### Scenario: Copilot CLI prompt
- **WHEN** the Copilot CLI prompt is shown
- **THEN** it asks to run `copilot mcp add azure-devops -- "<exe>" --stdio`, to replace an existing entry in `~/.copilot/mcp-config.json` and to check the result with `copilot mcp list`

#### Scenario: OpenCode prompt fixes a wrapper
- **WHEN** the OpenCode prompt is shown
- **THEN** it no longer asks to move entries out of a `servers` key under `mcp`, because that key is the format of OpenCode 2.x

#### Scenario: OpenCode prompt checks the version
- **WHEN** the OpenCode prompt is shown
- **THEN** it asks to run `opencode --version` first, names the entry `"azure-devops": {"type":"local","command":["<exe>","--stdio"],"enabled":true}`, puts it directly under “mcp” for OpenCode 1.x and under “mcp” → “servers” for 2.x, and tells the assistant not to move other servers between the two levels

#### Scenario: Claude Desktop prompt for an assistant with file access
- **WHEN** the Claude Desktop prompt is shown
- **THEN** it is marked "for an assistant with file access (e.g. Claude Code)" and names `claude_desktop_config.json` with the `mcpServers` entry

### Requirement: Prompt content rules
A setup prompt SHALL contain no PAT, no collection URL and no project name, and SHALL tell the assistant not to add or change tokens or headers.

#### Scenario: No secrets in prompts
- **WHEN** connections with PATs are configured
- **THEN** none of the prompts contains a PAT, a collection URL or a project name

### Requirement: Test question
Each side with a setup prompt SHALL show a test question for after the client restart: “Which Azure DevOps projects do you know?” and, when projects are set up, “Show the open bugs in <short name>” with the default project's short name.

#### Scenario: Test question with short name
- **WHEN** SHOP is the default project
- **THEN** the test question includes “Show the open bugs in SHOP”

### Requirement: GitHub Copilot CLI
For Copilot CLI the Manager SHALL offer "Write to config", which writes `{"type":"local","command":"<exe>","args":["--stdio"],"tools":["*"]}` under `mcpServers` → `azure-devops` in `%USERPROFILE%\.copilot\mcp-config.json`, and "Copy command" (`copilot mcp add azure-devops -- "<exe>" --stdio`). When `copilot` is not on PATH the side SHALL say so; writing the file SHALL still work.

#### Scenario: Write without the CLI
- **WHEN** `copilot` is not on PATH and "Write to config" is clicked
- **THEN** the entry is written and the hint “Copilot CLI (“copilot”) not found on PATH – copy the command or write the file.” is shown

### Requirement: OpenCode configuration format
The Manager SHALL detect the OpenCode format from the existing file (2.x when `mcp` holds an object `servers`, otherwise 1.x), write the entry on that level (1.x: `mcp` → `azure-devops`, 2.x: `mcp` → `servers` → `azure-devops`), never move other servers, and show "set up · format 1.x" or "set up · format 2.x".

#### Scenario: 2.x file
- **WHEN** `opencode.json` contains `"mcp": { "servers": { "other": { … } } }` and the entry is written
- **THEN** `azure-devops` is added under `mcp` → `servers`, `other` is unchanged and the status is "set up · format 2.x"

### Requirement: OpenCode entry on both levels
When the `azure-devops` entry exists both under `mcp` and under `mcp` → `servers`, the OpenCode side SHALL show "check" (yellow) with the hint ““azure-devops” is under “mcp” and under “mcp” → “servers” – keep one”.

#### Scenario: Entry on both levels
- **WHEN** `azure-devops` is under `mcp` and under `mcp` → `servers`
- **THEN** the OpenCode side shows "check" and the hint

### Requirement: OpenCode in WSL
The OpenCode side SHALL offer a switch "Windows | WSL". For WSL it SHALL show the entry with the program path as `/mnt/<drive>/…`, the location `~/.config/opencode/opencode.json (in WSL)`, the status "copy to set up", only the action "Copy JSON", and a WSL setup prompt; the Manager SHALL NOT write into WSL.

#### Scenario: WSL path
- **WHEN** the program path is `C:\Users\max.muster\AppData\Local\AzdoMcp\current\azdo-mcp.exe` and WSL is chosen
- **THEN** the entry uses `/mnt/c/Users/max.muster/AppData/Local/AzdoMcp/current/azdo-mcp.exe`

### Requirement: OpenCode Desktop
The OpenCode Desktop side SHALL show no entry and no prompt, but the text “No config of its own: uses the configuration of the OpenCode server it connects to (Windows or WSL).” and the status of the OpenCode side.

#### Scenario: Desktop mirrors the CLI status
- **WHEN** OpenCode is set up
- **THEN** OpenCode Desktop shows "uses OpenCode config" in green
