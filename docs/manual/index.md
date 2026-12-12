# AzDO MCP Manager – User Manual

**Azure DevOps for your AI assistant – you decide what it may do.**

Manual for users and for IT. It describes how to install AzDO MCP Manager, set up connections to Azure DevOps, connect your AI assistant (Claude Code, Claude Desktop, GitHub Copilot CLI, VS Code with GitHub Copilot, OpenCode) and decide which tools the assistant may run without asking, only with your approval or not at all. It also covers all tools, the log, the messages and the command line.

<!-- Title page: everything above "## Contents" becomes the title page of the PDF (build/ManualBuilder). The build script adds version and date. -->

## Contents

1. [Overview](01-overview.md) – purpose, how it works, components, terms
2. [Requirements](02-requirements.md) – Windows, Azure DevOps, PAT scopes per area, supported clients
3. [Installation](03-installation.md) – setup, silent installation, portable version, SmartScreen, AppLocker/WDAC
4. [Connections and projects](04-connections-and-projects.md) – setup wizard, discover projects, short names, rescan
5. [MCP clients](05-mcp-clients.md) – one-click setup, setup prompt, test question
6. [Permissions and approvals](06-permissions-and-approvals.md) – read and write, Allowed / Ask / Blocked, approval window
7. [Tools](07-tools.md) – all tools per group, the `project` parameter, analyses with example questions
8. [Log and data](08-log-and-data.md) – log, data folder, what is stored and what is not
9. [Messages and troubleshooting](09-messages-and-troubleshooting.md) – messages of Manager and server with cause and fix
10. [Update and uninstall](10-update-and-uninstall.md) – updates, status in the footer, migration, uninstall
11. [Reference](11-reference.md) – command line, paths, files

Pictures: the pictures show the real user interface with sample data. [images/README.md](images/README.md) lists them and how they are made.

Conventions: texts that the software shows are in “quotes” or in `code`. Values in angle brackets such as `<short name>` are to be replaced. All examples use placeholders: the collection `https://azdo.example.local/DefaultCollection`, the person “Max Muster” and the projects with the short names `SHOP`, `OPS` and `MUSTERLAB`.
