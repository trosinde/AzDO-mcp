# Installation

There are two versions. Neither needs admin rights.

| Version | File | For | Updates |
|---|---|---|---|
| **Setup** | `AzdoMcp-win-Setup.exe` | The normal case: installation for the signed-in user, Start menu, autostart | yes, if an update source is configured (see [Update and uninstall](10-update-and-uninstall.md)) |
| **Portable** | `AzdoMcp-<version>-portable.zip` | PCs on which no programs may run from `%LOCALAPPDATA%`, or for trying it out | no |

Both files and the manual as `AzdoMcp-Manual-<version>.pdf` are attached to every release. With `SHA256SUMS.txt` from the same release you check that a file is unchanged:

```powershell
Get-FileHash .\AzdoMcp-win-Setup.exe -Algorithm SHA256
```

The value shown must match the line for the file in `SHA256SUMS.txt`.

## Installing with the setup

1. Download `AzdoMcp-win-Setup.exe` and start it with a double-click. No UAC prompt appears.
2. The setup installs for the signed-in user into `%LOCALAPPDATA%\AzdoMcp\`, adds the Start menu entry “AzDO MCP Manager” and turns on “Start with Windows”.
3. The Manager then starts and opens the main window with the “Overview”. Its icon also appears in the notification area of the taskbar. On autostart after sign-in it starts in the notification area only, without a window.
4. Continue with setting up the first connection (see [Connections and projects](04-connections-and-projects.md)).

After installation the files are here:

| Path | Content |
|---|---|
| `%LOCALAPPDATA%\AzdoMcp\current\AzdoMcp.Manager.exe` | Manager |
| `%LOCALAPPDATA%\AzdoMcp\current\azdo-mcp.exe` | MCP server. This path stays the same after every update; the entries in the MCP clients never need to be changed. |
| `%LOCALAPPDATA%\AzdoMcp\current\AzdoMcp-Manual.pdf` | This manual |
| `%LOCALAPPDATA%\AzdoMcpData\` | Your connections, encrypted PATs, permissions and the log. Created on the first start and not changed by updates or uninstall. |

The autostart is in `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` and starts the Manager in the notification area at sign-in. You turn it on or off in the tray menu with “Start with Windows”.

If the Manager is started a second time, it brings the running window to the front; only one instance ever runs.

## Silent installation (IT)

For distribution by IT,

```powershell
AzdoMcp-win-Setup.exe --silent
```

installs without a window. The setup must run in the context of the user it installs for (not as SYSTEM), because it installs into that user's profile. The Manager then does not start right away but at the next sign-in through the autostart.

Each user then sets up connections and PATs themselves; a PAT always belongs to one person and cannot be distributed in advance.

## Unattended setup

Install and preconfigure AzDO MCP with a script, e.g. for a team or a new computer. Everything except the PAT can be prepared.

1. Once, on a configured computer: export the configuration – “Export…” on the page “Overview” or `azdo-mcp.exe config export team-config.json`. Remove from the file what the others should not get, e.g. connections or projects they do not need ([Log and data](08-log-and-data.md)). The file contains no PAT.
2. On each computer, in the context of the user (not as SYSTEM):

```powershell
.\AzdoMcp-win-Setup.exe --silent
$exe = "$env:LOCALAPPDATA\AzdoMcp\current\azdo-mcp.exe"
& $exe config import .\team-config.json
claude mcp add --scope user azure-devops -- "$exe" --stdio
Expand-Archive .\AzdoMcp-<version>-commit-hooks.zip "$env:TEMP\azdo-hooks" -Force
& "$env:TEMP\azdo-hooks\Install-CommitHook.ps1" -NewClones
& "$env:TEMP\azdo-hooks\Install-CommitHook.ps1" -Scan "$env:USERPROFILE\source\repos"
```

- `config import` imports at once without asking and lists what it changed. Run it again with a newer file at any time: only what the file contains is overwritten, the user's other settings stay.
- The last line registers the server in Claude Code; for other clients use the page “MCP clients” ([MCP clients](05-mcp-clients.md)). Leave it out if the client is set up otherwise.
- Exit code 0 means success; with 1 the import failed and nothing was changed (e.g. a short name already in use).
- The last three lines install the commit hook that checks the AI marking of every commit – for every new clone and for the repositories already below `source\repos` ([Mark commits](07-tools.md#mark-commits)). Leave them out if your teams do not mark commits.

3. The user opens AzDO MCP Manager and enters their own PAT for each connection under “Connections & PATs”. Until then the connections show that the PAT is missing and tools of these connections fail.

## Portable version

1. Extract `AzdoMcp-<version>-portable.zip` into a folder of its own that you can write to, e.g. `%USERPROFILE%\Tools\AzdoMcp`.
2. Start `AzdoMcp.Manager.exe`.

Differences from the setup:

- No updates. The footer shows “Portable · no admin”. For a new version, extract the new ZIP file.
- No Start menu entry. “Start with Windows” in the tray menu works here too and starts the Manager from the extracted folder.
- The “MCP clients” page enters the actual path of `azdo-mcp.exe` in the extracted folder. If you move the folder, add the clients there again.
- The manual `AzdoMcp-Manual.pdf` is in the extracted folder.
- The user data is in `%LOCALAPPDATA%\AzdoMcpData\`, as with the setup. Setup and portable version therefore share the same connections.

## SmartScreen

Regular versions are digitally signed. Prereleases (e.g. `2.5.0-rc.2`) can be unsigned. If Windows then shows “Windows protected your PC” on start, choose “More info” and then “Run anyway”. Only do this for files from the official release whose checksum matches `SHA256SUMS.txt`.

## AppLocker and WDAC

Some company policies (AppLocker, Windows Defender Application Control) block programs in `%LOCALAPPDATA%`. Then neither the Manager nor the server starts. Two ways out:

- IT allows the folder `%LOCALAPPDATA%\AzdoMcp\`, for regular versions preferably by the signing certificate rather than by path.
- You extract the portable version into a folder where programs are allowed.

Important for the exception: both programs must be allowed to run, `AzdoMcp.Manager.exe` and `azdo-mcp.exe`. The AI client starts the server; if only the Manager is allowed, the client reports that the server does not start.
