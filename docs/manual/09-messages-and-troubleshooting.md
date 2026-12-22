# Messages and troubleshooting

Messages come from two sources:

- **AzDO MCP Manager:** windows with an “OK” button, texts on the pages, notifications at the tray icon.
- **MCP server `azdo-mcp.exe`:** error texts the AI assistant gets as the result of a tool call. The assistant usually passes them on word for word or in its own words. The same cases appear with a short text in the column “Result” of the page “Log” ([Log and data](08-log-and-data.md)).

In the examples, values such as short names, connection names, IDs or counts are replaced by sample values (`SHOP`, `OPS`, `MUSTERLAB`, connection `azdo-example`). A “…” at the end stands for the text that Azure DevOps or Windows adds.

General steps for problems:

1. Open “Connections & PATs”, select the connection, “Test connection”.
2. Open the page “Log” and read the result of the call concerned.
3. After changes to connections or permissions, a running server reloads them by itself. If in doubt, choose “Restart” in the “Overview”.

![Tray menu of AzDO MCP Manager and an approval window](images/tray.png)

## Connection and PAT

### Result of “Test connection”

The connection test checks reachability, sign-in, projects and PAT expiry and shows one line per item.

| Line | Cause | Action |
|---|---|---|
| “Server unreachable” | Collection URL wrong, server down, no network or VPN, proxy blocks. | Open the URL in the browser. It must have the form `https://azdo.example.local/DefaultCollection` (for Azure DevOps Services `https://dev.azure.com/<organization>`). Check the VPN. |
| “Server responds with an error” | The server is reachable but returns an HTTP error (e.g. wrong collection name, maintenance). | Check the collection URL; the details are in the line. |
| “Sign-in failed” – “PAT expired or invalid” | PAT expired, revoked, copied wrongly or created for another organization. | Create a new PAT in Azure DevOps (“Create PAT ↗”) and enter it under “Connections & PATs”. |
| “Projects not readable” | The PAT lacks a scope to read projects. | Create the PAT again with the scopes from [Requirements](02-requirements.md). |
| “No project is visible with this PAT” | Your account is not a member of any project of this collection, or the PAT is limited to another organization. | Have the project membership checked in Azure DevOps. |
| “PAT has expired” | Expiry date passed. | Enter a new PAT. |
| “PAT expires in 5 days” | Expiry date within the reminder lead time. | Create and enter a new PAT in time. |

### Reminder “Renew PAT”

> “PAT for azdo-example expires in 5 days” · “PAT for azdo-example expires today” · “PAT for azdo-example has expired”

**Cause:** notification at the tray icon, at most once per day and connection, as soon as the reminder lead time of the connection is reached (adjustable: “3 days before” to “30 days before”).

**Action:** click the notification, create a new PAT and enter it under “Connections & PATs”. The new PAT applies immediately to all projects of the connection.

### PAT not readable

> “PAT not readable – please replace it”

From the server or the command `discover`: “PAT for azdo-example not readable – please replace it”.

**Cause:** the encrypted PAT file cannot be decrypted with Windows DPAPI, e.g. after IT reset the Windows password, after the profile was moved to another computer, or because the file is damaged.

**Action:** enter the PAT again under “Connections & PATs” and save. The project settings are kept.

### 401 – PAT expired or invalid

> “401 PAT expired or invalid.”

In the log: “401 PAT expired”.

**Cause:** Azure DevOps rejects the PAT (expired, revoked or wrong).

**Action:** enter a new PAT. The overview then shows the connection as valid again.

### 403 – scope missing

> “403 scope missing: …” or “403 scope missing – Code: no access in SHOP”

In the log: “403 scope missing”.

**Cause:** the PAT lacks the scope for this area, or your account has no matching permission in the project. The server reports the second form before asking Azure DevOps, because the checked permission for the area is “no”.

**Action:** create the PAT again with the missing scope (see [Requirements](02-requirements.md)) and enter it, then “Rescan”. If the project permission is missing, ask the project administration in Azure DevOps.

### Server unreachable or timeout

> “Server unreachable: …”

> “Timeout after 120 s – server does not respond.”

In the log: “unreachable”.

**Cause:** network, VPN or proxy; server overloaded or in maintenance. With a timeout, the server did not answer within the waiting time, for example for a very large query.

**Action:** test the connection, check the VPN. For large queries, ask the assistant to narrow the period or the amount.

### Not available on this server

> “Not available on this server.” or “Not available on this server (API version too new).”

**Cause:** the function does not exist on your version of Azure DevOps Server (e.g. older servers without release definitions or with an older REST API).

**Action:** none; the tool is not available on this server. If needed, ask IT about an update of Azure DevOps Server.

### Other answers from Azure DevOps

| Message | Cause | Action |
|---|---|---|
| “404 Not found: …” | The object (work item, repository, query, test run) does not exist or is invisible to your account. | Check the ID or name. |
| “400 Bad request: …” | Azure DevOps rejects the request, e.g. invalid WIQL, unknown state or a required field is missing. | Read the text after the colon; the assistant usually fixes the request itself. |
| “Server response is not JSON.” | A proxy or a sign-in page between you and Azure DevOps returns HTML instead of the expected answer. | Check collection URL and proxy; ask IT. |

### Input when creating a connection

| Message | Cause and action |
|---|---|
| “Collection URL must start with https://.” | Unencrypted addresses are not allowed. Enter the URL with `https://`. |
| “Personal access token missing.” | The field “Personal access token” is empty. Paste the PAT. |
| “Connection name missing.” | The field “Connection name” is empty. Enter a name. |
| “The name “azdo-example” is already in use.” | There is already a connection with this name. Choose another name. |
| “The name may contain only letters, digits, “-”, “_” and “.” (max. 40 characters).” | Invalid characters in the name. Change the name. |
| “Reminder must be between 0 and 365 days.” | Invalid reminder lead time. Choose a value from the list. |

## Projects and short names

### No project configured

> “No project configured – in AzDO MCP Manager, add a connection under “Connections & PATs” and discover projects.”

**Cause:** the server runs, but no project is configured in the data folder. This is also the case when Manager and server use different data folders (`AZDOMCP_DATA`, see [Log and data](08-log-and-data.md)).

**Action:** run “+ New connection” or “Discover projects” in the Manager ([Connections and projects](04-connections-and-projects.md)).

### No default project

> “No default project set. Give “project”: SHOP, OPS.”

**Cause:** the question names no project, and no project is marked as “Default project”.

**Action:** name the project in the question (“… in SHOP”) or mark a project as “Default project” under “Connections & PATs”.

### Unknown short name

> “Unknown short name “SHP”. Configured: SHOP, OPS, MUSTERLAB.”

**Cause:** the assistant used a short name that does not exist – often after a rename, when the client still knows the old tool list.

**Action:** use the right short name. After a rename, restart the client or start a new conversation.

### Work item belongs to another project

> “Work item 5000 does not belong to SHOP – it is in OPS”

**Cause:** work item IDs are unique across the whole collection. A tool may only read or change work items of the given project. The request is denied before any approval (result “denied”). If the work item is in a project that is not configured, the addition “– it is in …” is missing.

**Action:** ask the question with the right project (“… in OPS”). If the project is not configured, set it up first with “Discover projects”.

### Project no longer visible

> “no access – SHOP is no longer visible in Azure DevOps”

**Cause:** “Rescan” no longer found the project with the current PAT: PAT or project permissions changed, or the project was deleted. The Manager shows “PAT or project permissions changed, or project deleted. Tools return “no access” there until you remove it.” The settings are kept.

**Action:** have the permissions in Azure DevOps checked and run “Rescan” again, or remove the project under “Rescan”.

### Short name invalid or taken

| Message | Cause and action |
|---|---|
| “Short name: 2–10 characters, letters, digits and -, starts with a letter” | The short name does not follow the rules. Adjust it. |
| ““PR” is reserved” | `PR`, `BUG`, `ID`, `TEST`, `TASK` and `ALL` are blocked because they would be ambiguous in prompts. Choose another short name. |
| “Short name “SHOP” is already in use” | Short names are unique across all connections. Choose another short name. |
| “Prompts with the old short name no longer work afterwards.” | Question before renaming. Confirm if intended. |

### Notes during discovery

> “Security API not available – project permissions determined by a read test (write: n/a).”

**Cause:** older servers do not offer the interface for permissions. Discovery then checks read by a read access; write stays “n/a” and does not block.

**Action:** none. Azure DevOps decides itself when writing.

> “No new projects selected – only the permissions of the existing projects are updated.”

**Cause:** no new project is checked in the wizard “Discover projects”. **Action:** check the projects you want or apply as is.

## Approvals and permissions

### Denied by the user

> “Denied by the user.”

**Cause:** you chose “Deny” in the approval window. **Action:** none. If the tool should run without asking, set it to “Allowed” under “Tools & permissions” ([Permissions and approvals](06-permissions-and-approvals.md)).

### No answer

> “No answer – denied (after 2 min).”

**Cause:** the approval window was not answered for 2 minutes. **Action:** let the assistant repeat the action and choose “Allow” in time. The page “Log” also shows open approvals.

### Manager not running

> “AzDO MCP Manager not running – approval not possible. Start the Manager or set the tool to “Allowed” under “Tools & permissions”.”

In the log: “denied – Manager not running”.

**Cause:** the tool is set to “Ask”, but the Manager is not running, so nobody can give the approval. If the Manager exits while an approval is open, it is denied as well.

**Action:** start AzDO MCP Manager (Start menu) and turn on “Start with Windows”.

### Server paused

> “Paused by the user – resume in AzDO MCP Manager.”

**Cause:** the MCP server was stopped in the Manager (“Stop: every tool call is denied until “Resume””). The overview shows “MCP server paused”, the log shows “blocked”.

**Action:** choose “Resume” in the Manager.

### Blocked for a project

| Message | Cause | Action |
|---|---|---|
| “Blocked for SHOP (write switch off).” | Write tool, but the write switch of the project is off. | Turn on the “Write switch” of the project under “Tools & permissions” if the assistant should write. |
| “Blocked for SHOP (read only).” | Write tool, but the effective permission “Work Items write” is “no” (PAT without write permission or no project permission to edit). | Create a PAT with “Work Items (Read & write)” or request the project permission, then “Rescan”. |
| “Blocked for SHOP.” | The tool or the group is set to “Blocked” for this project. | Change the mode under “Tools & permissions”. |
| “Blocked for azdo-example.” | The tool or the group is set to “Blocked” for the whole connection. | Change the mode under “Tools & permissions”. |

If a tool is blocked in single projects, its description for the assistant also says “Not available for: SHOP.” If it is blocked everywhere, the server does not offer it at all.

### Permissions not readable

> “Permissions not readable – open AzDO MCP Manager. …” or in the Manager “permissions.json is invalid: …”

**Cause:** `permissions.json` in the data folder is damaged, usually after editing it by hand. The server then blocks as a precaution.

**Action:** open the Manager, check “Tools & permissions” and save. If that does not help: rename `permissions.json`; the defaults then apply again.

### Saving failed

> “Saving failed” (window title) with a reason

**Cause:** the file in the data folder is locked or not writable (e.g. virus scanner, full disk). **Action:** wait a moment and save again.

## MCP clients

### Added

> “Added to” with the path of the file, “Backup: …” and “Restart the client so it loads the server.”

**Cause:** the entry was saved; a backup of the file was made first (ending `.azdo-mcp-backup-<date>`). **Action:** quit and restart the client, then ask the test question: “Which Azure DevOps projects do you know?”

### Not added

> “Not added” (window title) with “The file was not changed.” and one of these reasons:

| Reason | Meaning |
|---|---|
| “The file contains no JSON object.” | The configuration file of the client is empty or not valid JSON. |
| “Unexpected end of file.” | The file ends in the middle of the JSON. |
| ““:” expected.” | The colon after a name is missing. |
| “Bracket not closed.” | A `{` or `[` is not closed. |
| “Quoted name expected.” | A name is not in quotes. |
| “String not closed.” | A quote is missing. |

**Cause:** the configuration file of the client is faulty; the side shows “File faulty”. The Manager deliberately does not change a faulty file.

**Action:** fix the file in an editor, or use “Copy prompt” and let the assistant do the setup ([MCP clients](05-mcp-clients.md)). Without a reason text (only a Windows message): the file is read-only or open in the client – quit the client and try again.

### OpenCode: entry on both levels

> ““azure-devops” is under “mcp” and under “mcp” → “servers” – keep one”

**Cause:** `opencode.json` has the entry `azure-devops` twice: directly under `mcp` (OpenCode 1.x) and under `mcp` → `servers` (OpenCode 2.x). The OpenCode side shows “check”.

**Action:** keep the level of your OpenCode version (`opencode --version`) and delete the other entry, or “Copy prompt” and paste it into OpenCode.

### Copilot CLI not found

> “Copilot CLI (“copilot”) not found on PATH – copy the command or write the file.”

**Cause:** the command `copilot` is not on the search path (`PATH`).

**Action:** “Write to config” writes the entry without the CLI; or “Copy command” and run it in a terminal where `copilot` works.

### Claude Code not found

> “Claude Code CLI (“claude”) not found. Copy the command and run it in a terminal.”

or

> “claude could not be started.”

**Cause:** the command `claude` is not on the search path (`PATH`) or could not be started.

**Action:** “Copy command” and run the command in a terminal where `claude` works.

## Updates

| Message | Cause | Action |
|---|---|---|
| “Update available” (window title) with “Install version 2.6.0?” | You clicked “Update available” in the footer. | “Yes” installs; running MCP servers are stopped, the Manager restarts. |
| “Update failed” with “2 MCP servers are still running – please close the clients and try again.” | Servers could not be stopped before the files were replaced. | Close all MCP clients and click “Update available” again. |
| “Update failed” with another reason, footer “Updates: error” | Update source unreachable or download aborted. | Check the source in `update.json` and the network ([Update and uninstall](10-update-and-uninstall.md)). |

## Server and configuration

### Configuration invalid

> “Configuration invalid – open AzDO MCP Manager. connections.json is invalid: …”

Also: “connections.json is empty.”; in the Manager the window “Configuration”.

**Cause:** `connections.json` in the data folder is damaged or empty, usually after editing it by hand or an aborted copy.

**Action:** restore the file from a backup (e.g. `connections.v2.bak.json` after a migration, see [Update and uninstall](10-update-and-uninstall.md)). Otherwise rename `connections.json` and create the connections again; the PAT files in `secrets\` cannot be used without a matching `connections.json`.

### Messages of the server on stderr

`azdo-mcp.exe` writes these texts to the error output. Clients show them in their MCP log (e.g. Claude Code with `claude mcp list` or in its log, VS Code in the output window “MCP”).

| Message | Cause and action |
|---|---|
| “Note: no project configured – open AzDO MCP Manager.” | No project configured yet. Add a connection in the Manager. |
| “Warning: …” | Data folder or configuration not readable at start. The error is reported again on the first tool call. See “Configuration invalid”. |
| “Storing PATs needs Windows (DPAPI).” | The server is not running on Windows (e.g. in WSL or a container). Use the Windows version `azdo-mcp.exe` on Windows. Exit code 3. |
| “Log not writable: …” | The folder `logs\` is locked or full. The call itself still runs. Check free space and permissions in the data folder. |
| “AzDO MCP Manager asked the server to exit (update or exit command).” | Normal during an update or after `azdo-mcp.exe exit`. The client starts the server again on the next call. |
| Usage text “MCP server for Azure DevOps” with “Usage:  azdo-mcp.exe --stdio” | `azdo-mcp.exe` was started without `--stdio`, e.g. with a double-click. The server is not meant to be started directly; the MCP client starts it. Exit code 2. |

### Errors in parameters

These messages go to the assistant, which usually fixes the request itself. The log shows “invalid parameters”.

| Message | Meaning |
|---|---|
| “Parameter “id” is missing.” | A required parameter is missing. |
| “Unknown value “author2” for groupBy. Allowed: …” | The value is not in the list of allowed values ([Tools](07-tools.md)). |
| ““refPattern” is not a valid regular expression.” | The search pattern is faulty. |
| ““refPattern” is too long (at most 200 characters).” | The search pattern is too long. |
| “Nothing to change: give “fields”, “title”, “state” or “assignedTo”.” | `update_work_item` was called without a change. |
| “Invalid field name “System Title”.” | Field reference name with invalid characters. |
| “File not found: …” | `add_work_item_attachment`: the path does not exist. |
| ““contentBase64” is not valid Base64.” | File content encoded wrongly. |
| “Pull request 812 does not exist in SHOP.” | The pull request belongs to another project or does not exist. |
| “The filter “tags” needs Pipelines read – not allowed in this project.” | `tags` for test runs needs the permission “Pipelines read”. |
| “Project … has no project wiki. …” | The wiki tools only work with the project wiki, not with code wikis. Create it in Azure DevOps under Overview > Wiki. |
| “Page “…” was changed in the meantime – nothing changed. …” | Somebody edited the page after the assistant read it. Let the assistant read it again. |
| “Page “…” has 3 subpages that would be deleted too: …” | Confirm explicitly that the subpages should be deleted as well. |
| “Outcome unclear – read the page before you try again. …” | The connection broke while writing. Check the page in the wiki first. |
| “Unknown tool “…”.” | The client has an outdated tool list. Restart the client. |

The server rejects attachments over 60 MB and states the file size; 60 MB is the limit of Azure DevOps.

### Notes in results

Some results contain a note instead of an error, e.g. “More than 1000 test runs – only the newest 1000 evaluated.” or “20 more work items left out (limit 50). Narrow the query or raise top.” The result is then incomplete; the assistant can narrow the query.

### Internal errors

> “Internal error (…): …” or in the Manager “Unexpected error”

**Cause:** an unforeseen error. **Action:** repeat the action; if it happens again, pass the message, the time and the log entry to support (do not send a PAT).
