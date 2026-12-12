# Design

Design canvas: https://claude.ai/artifact/BD5muYNthi2RCYJVHckm5G ("AzDO MCP Manager – MCP clients").

## D1 Tool cards instead of client cards

`ClientsViewModel.Tools` holds three `ToolCard`s. A `ToolCard` has a `Cli` and a `Desktop` side (`ClientCard`) and
`IsDesktop`; `Active` is the shown side. `ShowCliCommand` / `ShowDesktopCommand` switch. `ClientsViewModel.Cards`
stays as the flat list of the five configurable sides (Claude Code, Claude Desktop, Copilot CLI, VS Code, OpenCode),
so detection, refresh and tests keep working per client. OpenCode Desktop is a `ClientCard` without `Kind` and without
prompt (`IsInfoOnly`); its status mirrors the OpenCode side.

## D2 Copilot CLI

Copilot CLI reads user-level servers from `~/.copilot/mcp-config.json`, key `mcpServers`, local entry
`{"type":"local","command":…,"args":[…],"tools":["*"]}` (GitHub docs "Adding MCP servers for GitHub Copilot CLI").
`ClientKind.CopilotCli`, `CopilotCliConfig`, `CopilotCliEntry()`, `WriteCopilotCli()`, `CopilotCliCommand`
(`copilot mcp add azure-devops -- "<exe>" --stdio`). The status is "set up" when the entry exists; when `copilot` is not
on PATH the side shows the hint "Copilot CLI (“copilot”) not found on PATH – copy the command or write the file." Writing
the file works without the CLI.

## D3 OpenCode format

`OpenCodeFormat` = `V1` (servers directly under `mcp`) or `V2` (under `mcp` → `servers`). Detected from the existing
file: `mcp.servers` is an object → `V2`, else `V1`; no file → `V1`. `WriteOpenCode` writes into the detected level and
never moves other servers. Detection finds the entry on either level; on both levels the status is "check" with the hint
"“azure-devops” is under “mcp” and under “mcp” → “servers” – keep one". The status text shows the format:
"set up · format 1.x" / "set up · format 2.x".

## D4 OpenCode in WSL

`OpenCodeWslExePath` turns `C:\Users\…\azdo-mcp.exe` into `/mnt/c/Users/…/azdo-mcp.exe`. The OpenCode side has
`IsWsl`; with WSL the snippet, location (`~/.config/opencode/opencode.json (in WSL)`) and prompt switch, the only action
is "Copy JSON" and the status is "copy to set up" (the Manager cannot see the WSL file).

## D5 Folded prompt

`ClientCard.IsPromptOpen`, `TogglePromptCommand`, `PromptToggleText` ("Show prompt" / "Hide prompt"). Folded by default.
`CopyPromptCommand` copies the full prompt in either state.

## D6 Texts

Prompt targets: "Paste into Claude Code", "for an assistant with file access (e.g. Claude Code)", "Paste into Copilot
CLI", "Paste into Copilot Chat in agent mode", "Paste into OpenCode". The test question stays.
