# Tasks

## 1. Client setup

- [ ] 1.1 `ClientKind.CopilotCli`: config path, entry, command, write, detect, CLI lookup, prompt (D2). Verify: `ClientSetupFamilyTests.Copilot_cli_*`
- [ ] 1.2 OpenCode format 1.x/2.x: detect, write into the detected level, duplicate check, status detail; remove the wrapper warning (D3). Verify: `ClientSetupFamilyTests.Opencode_*`
- [ ] 1.3 OpenCode in WSL: path conversion, entry, prompt (D4). Verify: `ClientSetupFamilyTests.Wsl_*`
- [ ] 1.4 New prompt texts and targets (D6). Verify: `ClientPromptTests`

## 2. Page

- [ ] 2.1 `ToolCard` with CLI/Desktop toggle, `ClientsViewModel.Tools`, OpenCode Desktop side, folded prompt (D1, D5). Verify: `ClientSetupFamilyTests.Page_*`, `ManagerTests.Clients_page_copy_command_and_status`
- [ ] 2.2 `ClientsView.xaml` after the design canvas. Verify: CI build (Windows), screenshot `clients.png` from `tools/Screenshots`
- [ ] 2.3 Overview lists GitHub Copilot CLI. Verify: `ManagerTests` stay green

## 3. Docs

- [ ] 3.1 Manual chapter 05-mcp-clients. Verify: `ManualCompletenessTests`
- [ ] 3.2 `openspec validate --all --strict`
- [ ] 3.3 Re-render `clients.png` with `tools/Screenshots` (owner, Windows)
- [ ] 3.4 Try Copilot CLI and OpenCode 2.x on a real machine (owner)
