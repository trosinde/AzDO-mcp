# Connections and projects

A **connection** is one collection with exactly one PAT, e.g. `https://azdo.example.local/DefaultCollection`. The configured **projects** belong to it, e.g. `SHOP`, `OPS` and `MUSTERLAB`. One PAT applies to all projects of a collection; the Manager stores it once per connection, encrypted.

Only configured projects are reachable for the assistant. Projects that your PAT can see but that you have not configured are unknown to the server.

You set up connections and projects in the setup wizard. In one pass it leads from the collection URL and the PAT to fully configured projects, going through each selected project one by one.

## Permissions: read and write per area

In many places the Manager shows permissions per area (Work Items, Code, Pipelines, Test, Iterations, Wiki) with two values, **read** and **write**. Each value is one of four:

| Value | Color | Meaning | Effect |
|---|---|---|---|
| “yes” | green | checked, allowed | – |
| “no” | red | checked, denied | blocks the tools of this area or the write tools |
| “n/a” | grey | not testable without a real write | does not block; Azure DevOps decides on the call |
| “?” | grey | not checked yet | does not block; check it with “Rescan” |

Three kinds of permissions appear:

- **PAT scope**: the areas granted when the PAT was created; applies to the whole collection. Determined by the connection test.
- **Project permission**: your own permissions in the single project in Azure DevOps, e.g. whether you may edit work items there. Determined by project discovery.
- **Effective permission**: the most the MCP server may do in a project, combined from PAT scope and project permission. If one of the two is “no”, the result is “no”; otherwise “?” before “n/a” before “yes”.

Only a checked “no” restricts. The settings under “Tools & permissions” can restrict the effective permission further, never extend it (see [Permissions and approvals](06-permissions-and-approvals.md)).

> **Note:** Project discovery writes nothing to Azure DevOps. The only request that does not just read is a check with `validateOnly`, which finds out whether the PAT could create work items. It creates nothing.

## Set up a new connection

Click “Connections & PATs” and there “+ New connection”, or “+ Connection” in the “Overview”. The wizard “Set up a new connection” shows the steps on the left: “Connection”, “Projects”, one step per selected project, and “Summary”. “Back” keeps all entries, “Cancel” discards them; nothing is saved before “Apply”.

### Step 1: Connection

The step looks like the page “Connections & PATs” (picture in the section “Edit a connection” below).

1. Choose the server type: “Azure DevOps Services” or “Azure DevOps Server (on-prem)”.
2. Enter the “Collection URL”, e.g. `https://azdo.example.local/DefaultCollection`. It must start with `https://`.
3. Paste the PAT into the field “Personal access token”. If you do not have one yet, “Create PAT ↗” opens the token page of your collection in the browser (which scopes: see [Requirements](02-requirements.md)).
4. Enter “PAT valid until” and choose under “Reminder” how early you want to be reminded (“3 days before”, “7 days before”, “14 days before” or “30 days before”). The reminder appears as a tray notification.
5. Click “Test connection”. The test shows:
   - “Server reachable · API …” or “Server unreachable”
   - “Signed in as …” with your name in Azure DevOps, e.g. “Signed in as Max Muster”, or “Sign-in failed”
   - a note if the PAT expires soon or no project is visible with it
   - under “PAT scope (applies to all projects)” the read and write values per area
6. Check the “Connection name”. It is suggested from the server name after the test and is only used for display in the list; the assistant addresses projects by their short names.
7. “Next”. The button is only active after a successful test.

### Step 2: Select projects

![Project discovery with all visible projects and their permissions](images/discovery.png)

The Manager reads all projects your PAT can see and checks your effective permission per project. During the query it shows “Please wait – querying Azure DevOps …”.

The list shows per project a check box, the name, the read and write values per area and the status “new” or “already set up”. With the filter you choose “All projects”, “New only” or “Already set up”; “Select all” checks all new projects.

- New projects in which at least one area is readable are preselected.
- Projects that are already set up are shown but cannot be selected. Their settings stay unchanged; only the stored permissions are updated.
- Select only the projects the assistant should work with. You can add more at any time later with “Discover projects” or “Rescan”.

“Next” leads to the first selected project. If no project is selected, the button reads “Continue to summary”.

### Step 3: Project k of n

Each selected project gets a step of its own, e.g. “Project 1 of 3 · MUSTERLAB”. The effective permission of the project is on the right. You set:

| Field | Meaning | Default |
|---|---|---|
| “Short name” | Name used to address the project in a prompt (rules below). Below it, a preview shows how to address it, e.g. “How to address it: “open bugs in SHOP””. | Suggestion from the project name |
| “Default project” | Applies when the assistant names no project. There is exactly one default project across all connections. | The first configured project |
| “Write switch” | “allow write tools for this project”. Off = the assistant cannot write anything in this project, whatever the modes are. | off |
| “Mode per tool group” | “Allowed”, “Ask” or “Blocked” for each tool group | read = Allowed · write = Ask |

If the write switch is not available, the wizard names the reason, e.g. “PAT without write permission” or “no project permission to edit”. If write cannot be checked (“n/a” or “?”), the switch can be turned on, with the note “Write permission not testable – Azure DevOps decides when writing”.

Tool groups whose area is not readable in the project (read “no”) show “no access” and stay on “Blocked”.

You make finer settings per tool later under “Tools & permissions”.

With “Rest with default”, all remaining projects take the default and the wizard jumps to the summary.

### Step 4: Summary

The summary lists every selected project with short name, effective permission, write switch and the changed modes. “Apply (N projects)” saves in one step:

- the connection with the PAT, once and encrypted,
- the projects,
- only the modes you changed from the default. Modes you did not change keep following the global settings under “Tools & permissions”.

Running servers reload the change by themselves; the AI client does not need to be restarted.

## Short names

Each project has a short name you use to address it in a prompt, without saying that it is about Azure DevOps:

> Show the open bugs in SHOP · show me work item 4711 from SHOP

When connecting, the server tells the assistant all short names with their project names and the default project. When you name a short name, the assistant calls the tools directly for this project without asking.

Rules:

- 2 to 10 characters from letters, digits and `-`, starting with a letter.
- Unique across all connections. Case does not matter; it is stored in capitals (`ops` becomes `OPS`).
- `PR`, `BUG`, `ID`, `TEST`, `TASK` and `ALL` are not allowed, because they mean something else in prompts.

The suggestion comes from the project name: for several words the initials (“Demo Project One” becomes `DPO`), for one word of up to 8 characters the word itself, otherwise the first five letters. If the suggestion is taken already, the Manager adds a digit (`OPS2`).

If a short name breaks the rules, the wizard blocks “Next” and shows the rule in red, e.g. “Short name: 2–10 characters, letters, digits and -, starts with a letter” or “Short name “SHOP” is already in use”.

**Changing short names:** under “Connections & PATs”, the selected connection has a field per project under “Short names”. After “Save”, the Manager warns: “Prompts with the old short name no longer work afterwards.” The settings of the project under “Tools & permissions” are kept. Running servers send the client the changed tool list with the new short name.

Projects from older versions can have a short name that does not follow the rules. It keeps working until you change it; the field then shows “does not follow the short name rules – suggestion: …”.

> **Note:** Work item IDs are unique across the whole collection. A tool reads or changes only work items of the given project. If you ask in `SHOP` for a work item that is in `OPS`, the server refuses, e.g. with “Work item 5000 does not belong to SHOP – it is in OPS”.

## Edit a connection

![Connections & PATs with the connection list, PAT, short names and connection test](images/connections.png)

The page “Connections & PATs” shows all connections on the left, with their projects indented below. For the selected connection you edit on the right:

| Field / button | Effect |
|---|---|
| Server type, “Connection name”, “Collection URL” | as during setup |
| “Personal access token” | shows dots only. The stored PAT cannot be shown. |
| “Replace” | enter a new PAT, e.g. after expiry. Then also adjust “PAT valid until” and click “Test connection”. |
| “PAT valid until”, “Reminder” | expiry date and lead time of the reminder |
| Box “Projects: N set up” | configured projects and date of the last discovery, with “Rescan” |
| “Short names” | change the short name per project |
| “Default project” | choice across all projects of all connections. “Applies when the AI names no project.” |
| “Connection test” | “Test connection” shows sign-in and PAT scope; “Discover projects” opens the wizard at the step “Projects” |
| “Save”, “Discard” | save or discard changes. If you leave the page with unsaved changes, the Manager asks. |
| “Remove” | removes the connection with all projects and the PAT, after confirmation. The project settings are lost. |

**PAT expiry:** the status of the connection is green while more time remains than the lead time, yellow with “in N days” and “renew” within the lead time, and red with “expired” after the expiry date or after a 401 answer from Azure DevOps. Once a day a reminder appears in the notification area, e.g. “PAT for <connection> expires in 4 days”. Then create a new PAT in Azure DevOps and enter it with “Replace”.

## Discover projects

With “Discover projects” in the area “Connection test” you set up more projects of an existing connection. The wizard “Discover projects · <connection>” starts directly at the step “Projects”; the flow is the same as during setup. Existing projects keep short name, default, write switch and modes; only their stored permissions are updated.

## Rescan

![Rescan projects with new, no longer visible and changed projects](images/rescan.png)

Permissions and projects change over time: you get access to a new project, a project is deleted, or your permissions change. “Rescan” (in the “Overview” per connection or in the box “Projects: N set up”) compares the current state with the last discovery. The page “Rescan projects · <connection>” shows:

| Group | Content | What happens |
|---|---|---|
| “Newly visible – check = set up” | Projects the PAT can now see in addition, with read and write per area | Checked projects go through the project steps of the wizard before saving |
| “No longer visible – stays set up, is not deleted” | Configured projects the PAT can no longer see | Stay configured; their tools return “no access”. With “Remove …” you remove a project with its settings after confirmation. |
| “Permissions changed (old → new)” | Each changed value, e.g. “Work Items Write: yes → no” | Only changes from or to “no” are reported; the Manager saves other changes silently |
| “Unchanged” | all other projects | – |

“Apply changes” saves the result. The following applies:

- Nothing is deleted automatically.
- **More permissions never enable write automatically.** If `OPS` newly gets the permission to edit work items, the write switch stays off until you turn it on deliberately.
- **Fewer permissions block immediately.** If read of Test drops to “no” in `MUSTERLAB`, the test tools are blocked there after applying.
- Short name, default, write switch and modes of existing projects never change.

Run “Rescan” after an update if projects show an area with “?”, and whenever your permissions in Azure DevOps have changed.

## Status per project in the overview

The table “Connection / project” in the “Overview” shows the PAT expiry per connection and the effective permissions and a status per project:

| Status | Meaning |
|---|---|
| “writes directly” | Write possible, write tools run without approval |
| “writes with approval” | Write possible, every change needs your approval |
| “read only · PAT” | The PAT may not write work items |
| “read only · project permission” | You may not edit work items in this project |
| “read only · write switch off” | The write switch of the project is off |
| “read only · write tools blocked” | All write tools are set to “Blocked” for this project |
| “no access” | No area of the project is readable |
| “no longer visible” | The PAT no longer sees the project (see Rescan) |

If write is possible but not checked (“n/a” or “?”), “· write permission not checked” is added. A tooltip shows how the status comes about.

Without a user interface, you discover projects with `azdo-mcp.exe discover <connection>` (see [Reference](11-reference.md)).
