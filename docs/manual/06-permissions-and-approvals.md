# Permissions and approvals

What the assistant may do in a project depends on four things. The strictest restriction always applies:

| Level | Where it is set | Effect |
|---|---|---|
| **Effective permission** | in Azure DevOps (PAT scope and your project permissions), determined by discovery | A “no” blocks the tools concerned. Never more than your effective permission. |
| **Visibility** | determined by “Rescan” | A project the PAT no longer sees returns “no access” for every tool. |
| **Write switch** | per project, under “Tools & permissions” or in the setup wizard | Off = all write tools blocked for this project |
| **Mode** | under “Tools & permissions” | “Allowed”, “Ask” or “Blocked” per group, tool, connection and project |

A mode can only restrict the effective permission, never extend it. If a tool is set to “Allowed” but the project has no access to the area, the call is denied anyway.

## Read and write

The Manager shows permissions per area with the values **read** and **write** (meaning of “yes”, “no”, “n/a”, “?” in [Connections and projects](04-connections-and-projects.md)). Which value counts for a tool group:

- Read groups need read of their area. If it is “no”, the group is blocked in the project.
- “Write work items” needs write in the area Work Items, “Write pull requests” write in the area Code, “Write wiki” write in the area Wiki. If it is “no”, the tools of the group are blocked in the project, even with the write switch on.
- “n/a” and “?” do not block. With “n/a”, Azure DevOps decides on the call itself.

The assistant can only write work items (create, change, comments, links and attachments), open pull requests and edit pages of the project wiki. All other groups only read. The write switch of a project applies to all three write groups.

## The three modes

| Mode | Effect |
|---|---|
| **Allowed** | The assistant runs the tool right away, without asking. Works even if the Manager is not running. |
| **Ask** | Before every call you are asked: in the chat of the AI client if it can show such a question, otherwise in an approval window with “Allow” and “Deny” ([Give an approval](#give-an-approval)). Without an answer, the call is denied after 2 minutes. For the approval window the Manager must be running. |
| **Blocked** | The tool is not run. If it is blocked for all projects, the server does not even offer it to the assistant. If it is blocked for some projects only, its description names these projects. |

The page “Tools & permissions” sums this up: “Allowed = the AI runs it right away · Ask = question in the chat of the client if it can show one, otherwise approval window with Allow/Deny; denied after 2 min without an answer · Blocked = the tool is not offered. Faded mode = inherited from the level above.”

## Tool groups

| Group | Area | Tools (examples) | Default |
|---|---|---|---|
| **Read work items** | Work Items (read) | `get_work_item`, `execute_wiql`, `query_work_items`, `trace_links` and more, 8 tools | Allowed |
| **Write work items** | Work Items (write) | `create_work_item`, `update_work_item`, `add_work_item_comment` and more, 6 tools | Ask |
| **Git** | Code (read) | `get_repositories`, `get_pull_requests`, `analyze_pull_requests`, `find_identities` and more, 7 tools | Allowed |
| **Write pull requests** | Code (write) | `create_pull_request`, `update_pull_request`, `add_pull_request_reviewers` | Ask |
| **Read wiki** | Wiki (read) | `get_wiki_pages`, `get_wiki_page` | Allowed |
| **Write wiki** | Wiki (write) | `create_wiki_page`, `update_wiki_page`, `move_wiki_page`, `delete_wiki_page` | Ask |
| **Pipelines** | Pipelines (read) | `get_pipelines`, `get_builds`, `get_releases` | Allowed |
| **Test** | Test (read) | `get_test_plans`, `get_test_runs`, `get_test_results`, `analyze_test_results` | Allowed |
| **Planning** | Iterations (read) | `get_iterations`, `get_iteration_capacity` | Allowed |
| **System** | – | `list_projects`, `ping` | always Allowed, cannot be changed |

All tools with their parameters are in [Tools](07-tools.md). A single tool can be stricter than its group, e.g. “Write wiki” on “Ask” and `delete_wiki_page` on “Blocked”.

In addition, the write switch is off for new projects. Without further settings the assistant can therefore read everywhere but write nowhere, until you turn on the write switch for a project; after that it asks before every change.

## Tools & permissions

![Tools & permissions with groups, tools, connections and projects](images/permissions.png)

The page “Tools & permissions” shows all settings as an expandable tree: “Levels: group → tool → connection → project. The deepest level that is set applies; the write switch and the effective permission² always limit.”

| Column | Content |
|---|---|
| “Level” | Group, below it its tools, below them one row per connection and project. On connection and project level there is also a row for all tools of the group. |
| “Mode¹” | Switch “Allowed” / “Ask” / “Blocked”. A faded mode is inherited from the level above. |
| “Effective permission²” | For project rows, the value the group needs, e.g. “Work Items write”, green “yes”, red “no” or grey “n/a” or “?” |
| “Note” | Where the mode comes from: “as group”, “as tool”, “as connection”, “as project (all tools)” or “Override” for a value of its own. With “no”, the reason is shown, e.g. “PAT without write permission” or “no project permission to edit”. |

To set a mode:

1. Expand the group and choose the row: the group itself, a tool, a connection or a project.
2. Choose the mode in the switch. The row then shows “Override”.
3. “Save”. Running servers take over the change without restarting the client.

With “↺” (“Remove override (inherit again)”) you take back a value of your own; the row then inherits from the level above again. If you leave the page with unsaved changes, the Manager asks “Save changed permissions?”.

**Order:** a mode can be set on every level. The deepest level that has a mode applies:

1. Project and tool
2. Project and group
3. Connection and tool
4. Connection and group
5. Tool
6. Group
7. Default

Examples:

- “Write work items” is set to “Ask”, `add_work_item_comment` to “Allowed”: the assistant writes comments without asking, `update_work_item` keeps asking.
- `update_work_item` is set to “Ask”, in the project `MUSTERLAB` to “Allowed”: in `MUSTERLAB` the assistant changes work items without asking, in `SHOP` it asks.
- The connection row of `OPS` under “Write work items” is set to “Blocked”: the write tools are blocked for all projects of this connection.

**Write switch:** on project level there is also the “Write switch” (“Off = write tools blocked for this project”). It applies regardless of all modes. More permissions in Azure DevOps never turn it on automatically.

## Give an approval

When the assistant calls a tool with the mode “Ask”, the server waits for your decision before it sends anything to Azure DevOps. You are asked in one of two places:

| Where | When |
|---|---|
| **In the chat of the AI client** | The client can show questions from an MCP server (MCP “elicitation”, e.g. Claude Code) and “Ask in the chat of the AI client when it can” is on. |
| **In the approval window of the Manager** | In all other cases: the client cannot show such questions, the setting is off, or showing the question failed. |

The server decides per call. When a client connects, it tells the server whether it can show such questions; if it cannot, the server does not even try and uses the approval window. The Manager does not need to be running for a question in the chat.

### Question in the chat

The client shows the same title and summary as the approval window, followed by “Accept = allow once · Decline = deny.”

| Decision | Answer to the assistant | Entry in the log |
|---|---|---|
| Accept | The call is run. | “OK” or the error from Azure DevOps |
| Decline or cancel | “Denied by the user in the client.” | “denied in the client” |
| no answer within 2 minutes | “No answer – denied in the client (after 2 min).” | “denied in the client” |

The setting is the checkbox “Ask in the chat of the AI client when it can (otherwise approval window)” on the page “Tools & permissions”; it is on by default and part of the configuration export. Turn it off if every approval should go through the Manager's window, e.g. because the client could be set to answer such questions automatically.

> **Note:** A question in the chat is answered in the client. Whoever controls the client's settings (for Claude Code e.g. a hook on elicitations) can answer it without you. If that matters, turn the setting off.

### Approval window

![Tray menu and approval window “Claude Code wants to change #48211 in SHOP”](images/tray.png)

If the question is not asked in the chat, an approval window appears next to the notification area:

- Header “AzDO MCP Manager · now”
- Title saying who wants what, e.g. “Claude Code wants to change #48211 in SHOP”. When creating, it reads e.g. “… wants to create a Bug in SHOP”, for tools without a work item ID “… wants to run <tool> in SHOP”.
- Tool and summary of the change, e.g. “update_work_item: Status Active → Resolved, Priority 2 → 1”
- the remaining time, e.g. “1:45 left”
- the buttons “Allow”, “Deny” and “Details”. “Details” opens the “Log” with this request.

The window closes as soon as you have decided or the time has run out. The result:

| Decision | Answer to the assistant | Entry in the log |
|---|---|---|
| “Allow” | The call is run. | “OK” or the error from Azure DevOps |
| “Deny” | “Denied by the user” | “denied” |
| no answer within 2 minutes | “No answer – denied” | “denied” |
| Manager not running | “AzDO MCP Manager not running – approval not possible” | “denied – Manager not running” |

While an approval is open, the dot on the tray icon is yellow, and the tray menu shows “Open approvals (N)”. The “Overview” counts them under “Open approvals”.

> **Note:** The summary shows what is to be changed. Check project and work item ID before “Allow”. If in doubt, deny; the assistant then gets an error message and can ask you.

### Approvals in the log

![Log with tool calls and the panel “Approval required”](images/log.png)

Open requests also appear in the “Log” with the result “waiting for approval”. When you select such a row, the panel “Approval required” shows the remaining time, the summary under “Change” and the buttons “Allow” and “Deny”. Without an open request it reads “No open approval.” The log is described in [Log and data](08-log-and-data.md).

## Pause all servers

In the “Overview”, “Stop” pauses all running servers: every tool call is denied with “Paused by the user”, also calls with the mode “Allowed”. The tray menu does the same with “Stop all server instances” and “Resume all server instances”. While paused, the status shows “MCP server paused”, the tray menu “Server paused”, and the tray icon is grey with pause bars. “Resume” ends the pause.

“Restart” in the “Overview” makes all running servers reload connections and permissions.

## Blocked calls

When a call is blocked, the assistant gets a short message and the log shows “blocked”. Typical messages:

| Message | Cause |
|---|---|
| “Tool blocked” | The tool or its group is set to “Blocked” globally. |
| “Blocked for SHOP” | “Blocked” is set for the project or (with the name of the connection) for the connection. |
| “Blocked for SHOP (write switch off)” | The write switch of the project is off. |
| “Blocked for SHOP (read only)” | The effective permission for work items write is “no”. |
| “403 scope missing – Test: no access in SHOP” | The effective read of the area is “no”. |
| “no access – SHOP is no longer visible in Azure DevOps” | The PAT no longer sees the project. |

All other messages with cause and fix are in [Messages and troubleshooting](09-messages-and-troubleshooting.md).
