# Proposal

## Why

The page "Connect MCP clients" covers Claude Code, Claude Desktop, OpenCode and VS Code, but not GitHub Copilot CLI,
and it treats tools and their command-line and desktop variants as four unrelated cards of equal size. The page is long
and the setup prompts take most of it.

The OpenCode check is wrong for current OpenCode: since 2.x, OpenCode keeps servers under `mcp` → `servers`. The
Manager flags that block as invalid and its prompt tells the assistant to dissolve it, which breaks a working 2.x
configuration.

All MCP servers of the family (AzDO, SonarQube, Dependency-Track, Polarion, Intranet, Outlook) shall get the same client
page. AzDO MCP goes first and is the template.

## What changes

- **Three tool cards** – Claude, GitHub Copilot, OpenCode – each with a toggle between its command-line and desktop
  variant: "Claude Code | Claude Desktop", "Copilot CLI | VS Code", "OpenCode | OpenCode Desktop". The card shows one
  side at a time; each side of the toggle carries a status dot.
- **GitHub Copilot CLI** (new): entry in `%USERPROFILE%\.copilot\mcp-config.json` under `mcpServers`, command
  `copilot mcp add azure-devops -- "<exe>" --stdio`, detection, setup prompt.
- **OpenCode 1.x and 2.x**: the Manager writes into the level the existing file uses (`mcp` or `mcp` → `servers`) and
  shows the detected format; the prompt asks the assistant to check `opencode --version` first. The wrapper warning is
  removed; "check" now means the entry exists on both levels.
- **OpenCode in WSL**: the OpenCode side has a switch "Windows | WSL"; for WSL it shows the entry with the `/mnt/c/…`
  path and a prompt for `~/.config/opencode/opencode.json`. The Manager does not write into WSL.
- **OpenCode Desktop**: no configuration of its own; the side explains that it uses the configuration of the OpenCode
  server it connects to.
- **Setup prompt folded**: "Show prompt" / "Hide prompt" unfolds the text; "Copy prompt" works while folded.

## Capabilities

### Modified Capabilities
- `client-setup`: supported clients, Copilot CLI, OpenCode format and WSL, prompt texts; the wrapper check is removed.
- `manager-ui`: layout of the page "Connect MCP clients".

## Impact

- `AzdoMcp.Manager.Core`: `ClientSetup.cs`, `ClientsViewModel.cs`, Overview client row (one more client).
- `AzdoMcp.Manager`: `Views/ClientsView.xaml`.
- Tests, manual chapter 05, screenshots.
- No new packages, no change to the server or the tools.

## Out of scope

- Removing entries from client files ("Remove").
- Running `copilot mcp add` from the Manager ("Run" for Copilot CLI): the command is copied or the file is written
  directly.
- Writing into the WSL file system.
