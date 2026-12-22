<div align="center">

<!-- App icon to follow: as soon as there is an icon, it goes here (<img src="..." width="96" alt="">). -->

# AzDO MCP Manager

**Azure DevOps for your AI assistant – you decide what it may do.**

<img src="docs/assets/hero.png" width="860" alt="Overview of AzDO MCP Manager: MCP server running, connections tfs and services with the projects SHOP, OPS, MUSTERLAB and WEB, permissions per area, clients Claude Code and OpenCode active">

</div>

You no longer want to click work items, pull requests, pipelines and test results together but simply ask – in
Claude Code, Claude Desktop, GitHub Copilot (CLI or VS Code) or OpenCode. AzDO MCP Manager connects your AI assistant to
Azure DevOps Server (on-prem) and Azure DevOps Services. Your personal access token (PAT) stays encrypted on your
computer, and you decide what the assistant may read, change or only do after your approval. For Windows, without
admin rights.

> **Status: prerelease.** The newest version is under
> [Releases](https://github.com/trosinde/AzDO-mcp/releases/latest) – with setup, portable version and the
> manual as PDF.

## Why AzDO MCP Manager

### Connected in a minute

You enter the collection URL and PAT, the wizard finds all projects your PAT can see and shows per area what you may
read and write there. For each project you choose a short name such as “SHOP” that you use to address it in a prompt
later.

<img src="docs/assets/feature-discovery.png" width="720" alt="Project discovery: list of the projects found with the effective permission per area and the choice of which projects to set up">

### You decide what the AI may do

Write is off per project at first. Every tool group and every tool is set to “Allowed”, “Ask” or “Blocked”; with
“Ask”, an approval window appears with “Allow” and “Deny”.

<img src="docs/assets/feature-permissions.png" width="720" alt="Page Tools & permissions with the modes Allowed, Ask and Blocked per group, tool, connection and project; at the bottom right an approval window: Claude Code wants to change a work item in SHOP">

### One click for your assistant

The page “MCP clients” adds the server to Claude Code, Claude Desktop, GitHub Copilot CLI, VS Code or OpenCode
(1.x and 2.x, also in WSL) with one click – without editing JSON by hand. Alternatively you copy a ready prompt, and the assistant sets up the server itself.

<img src="docs/assets/feature-clients.png" width="720" alt="Page MCP clients with one card each for Claude, GitHub Copilot and OpenCode, a toggle between command-line and desktop variant and their setup status">

### Ask instead of clicking

The assistant analyses pull requests, reviews, branches, builds and test results for you and follows links from the
story to the test. Every call is in the log – metadata only, never field contents or your PAT.

<img src="docs/assets/feature-log.png" width="720" alt="Log with tool calls of Claude Code and OpenCode in the projects SHOP and OPS and an open approval on the right">

## Before and after

**Before:** open branches in Azure DevOps, sort by date, look for open pull requests for each branch and type up a
list.

**After:** one question to the assistant:

```text
Which branches in SHOP have had no commit and no pull request for 30 days?
```

## Get started

1. **Download and install** – download `AzdoMcp-win-Setup.exe` from the
   [newest release](https://github.com/trosinde/AzDO-mcp/releases/latest) and start it with a double-click. No admin
   prompt appears; the Manager then starts in the notification area of the taskbar.
2. **Add a connection** – under “Connections & PATs”, choose “+ New connection”, enter the collection URL (e.g.
   `https://azdo.example.local/DefaultCollection`) and your PAT, and set up the projects found.
3. **Connect your assistant** – on the page “MCP clients”, add the server to your assistant with one click and
   restart it.
4. **Test** – ask your assistant: “Which Azure DevOps projects do you know?”

It also works without installing: extract `AzdoMcp-<version>-portable.zip` into a folder of its own and start
`AzdoMcp.Manager.exe` (without automatic updates).

Windows shows “Windows protected your PC”, or a company policy blocks the program? The chapter
[Installation](docs/manual/03-installation.md) of the manual describes what to do.

## Learn more

- **Manual** – as PDF `AzdoMcp-Manual-<version>.pdf` in the
  [newest release](https://github.com/trosinde/AzDO-mcp/releases/latest) and in the program folder;
  source in [docs/manual](docs/manual/index.md)
- **Tools** – all tools per group with example questions: [manual, chapter Tools](docs/manual/07-tools.md)
- **Commit hook** – checks the AI marking of every commit, separate download `AzdoMcp-<version>-commit-hooks.zip`:
  [Mark commits](docs/manual/07-tools.md#mark-commits)
- **Security and data** – [Permissions and approvals](docs/manual/06-permissions-and-approvals.md) ·
  [Log and data](docs/manual/08-log-and-data.md)
- **All documents** – [docs/README.md](docs/README.md)
- **Development** – build, tests and release: [docs/development.md](docs/development.md)

## Roadmap

Done:

- **MCP server** – server for Azure DevOps Server and Services, PATs encrypted (DPAPI), log
- **Tool permissions** – “Allowed”, “Ask”, “Blocked” per group, tool, connection and project, with approval window
- **Tray manager** – manage connections, PATs, permissions, approvals and clients without JSON
- **Windows packages** – per-user setup without admin rights and portable ZIP
- **Project discovery** – one connection per collection, projects and effective permissions discovered automatically
- **Short names** – address projects in a prompt with short names such as “SHOP”
- **Setup prompts** – a ready prompt per client with which the assistant sets up the server itself
- **Permission display** – read and write per area with yes, no, n/a and ?
- **Code and test analysis** – pull requests, branches, pipelines, test results, links and metrics
- **Release and manual** – signed releases with checksums, manual as PDF, this README
- **English** – user interface, server messages, manual and screenshots in English
- **Pull requests with AI marking** – open pull requests and mark them from the AI trailers of their commits
- **Wiki pages** – read, create, change, move and delete pages of the project wiki; checked and read back on every write
- **Security scanning** – CodeQL, dependency scan and SBOM in every release
- **Unified client page** – one card per tool (Claude, GitHub Copilot, OpenCode), GitHub Copilot CLI, OpenCode 1.x/2.x and WSL

Every change is first described in [`openspec/changes/`](openspec/changes) and then implemented – see
[Development](docs/development.md#way-of-working-spec-driven-with-openspec).

## Project

Privacy: everything stays on your computer – PAT encrypted, no telemetry, the Manager only talks to your Azure DevOps
(and to your update source, if configured).
· [Contributing](CONTRIBUTING.md) · [Report a vulnerability](SECURITY.md) · License: [MIT](LICENSE)
