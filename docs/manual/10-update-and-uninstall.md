# Update and uninstall

## Update

The installed version (`AzdoMcp-win-Setup.exe`) keeps itself up to date: at start and every six hours while it runs, the Manager checks the GitHub releases of the project. The footer shows the result; a click on "Update available" asks before anything is installed. Running server instances are asked to exit, the update is installed and the Manager restarts in the tray; your AI clients start the new server on their next call. A prerelease installation (for example 2.1.0-rc.1) also gets newer prereleases, a regular one only regular releases. The portable version has no updates.

### Use another update source

Without further setting the source is GitHub releases of the project. You (or your IT) can name another source, or turn updates off, with a small file in the data folder.

Create the file `%LOCALAPPDATA%\AzdoMcpData\update.json`:

```json
{ "source": "https://<server>/<velopack-releases>/" }
```

`source` can be:

| Kind | Example |
|---|---|
| Web address of a release folder | `https://azdo.example.local/releases/azdo-mcp/` |
| Network or local folder | `\\fileserver\software\AzdoMcp` or `C:\Updates\AzdoMcp` |
| GitHub releases of a repository | `github:trosinde/AzDO-mcp` |

The folder or address must contain the release files that belong to every release (among others `RELEASES` and the `.nupkg` packages). With `github:` the repository must be publicly reachable.

`"source": ""` turns updates off. Optionally, `"checkOnStart": false` turns off the automatic checks (at start and every six hours):

```json
{ "source": "github:trosinde/AzDO-mcp", "checkOnStart": false }
```

After creating or changing `update.json`, exit the Manager (tray menu “Exit”) and start it again.

### Update status in the footer

At the bottom left, the Manager shows the installation type and below it the version with the update status, e.g. “v2.5.0 · Updates: up to date”.

| Footer | Meaning |
|---|---|
| “Updates: up to date” | The update source was checked; there is no newer version. |
| “Update available” | A newer version is ready; the version is in parentheses, e.g. “Update available (2.6.0)”. The text is a link (“Update now”). |
| “Updates: not configured” | Installed version, updates turned off with `"source": ""` in `update.json`. |
| “Updates: checking …” | The check is running. |
| “Installing update …” | The update is being downloaded and installed. |
| “Updates: error” | Check or installation failed, e.g. source not reachable ([Messages and troubleshooting](09-messages-and-troubleshooting.md)). |
| “Updates: off” | Portable version or developer build: updates are not possible. |

The line above shows the installation type: “User installation · no admin” for the installed version, “Portable · no admin” for the portable version.

### Install an update

The Manager checks the source at start. It only installs after you confirm:

1. Click “Update available” in the footer.
2. Read the question “Install version 2.6.0?”: “Running MCP servers are stopped; the clients start them again on the next call. The Manager restarts afterwards.” Confirm with “Yes”.
3. The Manager asks all running MCP servers to exit, downloads the update, replaces the program files and restarts (minimized to the tray).

If servers are still running after 5 seconds, the update stops: “Update failed” with “… MCP servers are still running – please close the clients and try again.” Then close all MCP clients and click again.

What stays the same on an update:

- The path of the server `%LOCALAPPDATA%\AzdoMcp\current\azdo-mcp.exe`. The MCP clients do not need to be set up again.
- All user data in `%LOCALAPPDATA%\AzdoMcpData\`: connections, PATs, permissions, log, `update.json`.
- “Start with Windows”.

**Without an update source** you update by running the new `AzdoMcp-win-Setup.exe`. It installs over the existing version; the data is kept. Close the MCP clients first.

**Portable version:** exit the Manager and the clients, extract the content of the new `AzdoMcp-<version>-portable.zip` into the same folder and replace the old files. If the folder stays the same, the entries in the clients stay valid too.

### After the update: migration of older versions

Manager and server take over data of older versions automatically on first read, and only once. No setting is lost.

| From version | What happens | Backup |
|---|---|---|
| 1.x (`config.json` with PATs in plain text) | The overview reports e.g. “1 PAT found in plain text”. After “Import”, the entries are grouped per collection into connections, the PATs are encrypted and the old file is deleted. | – |
| 2.0 | Each old connection becomes a connection with one project (short name, write switch and default as before). The PAT stays valid. | `connections.v1.bak.json` |
| 2.1 | Stored permissions are converted cautiously to read/write; for work items, “read only” becomes write “no”, so nothing becomes writable before the next discovery. | `connections.v2.bak.json` |

After updating from 2.1 or older: run “Rescan” once for every connection. Only the new discovery returns the checked permissions. Since version 2.4 there is the area “Pipelines”; existing projects show “?” there until you run “Rescan”.

**Back to 2.1:** install the older version and copy `connections.v2.bak.json` to `connections.json` (in the data folder). Changes made after the update are lost.

## Uninstall

### Installed version

1. Close the MCP clients.
2. “Settings” → “Apps” → “Installed apps” → “AzDO MCP Manager” → “Uninstall”.

Uninstalling needs no admin rights. It removes the program folder `%LOCALAPPDATA%\AzdoMcp\` with Manager and server, the Start menu entry and “Start with Windows”.

**Kept** is the data folder `%LOCALAPPDATA%\AzdoMcpData\` with connections, encrypted PATs, permissions, log and `update.json`. A later reinstallation finds everything again.

**Also kept** are the entries `azure-devops` in the configuration files of the MCP clients. After uninstalling they point to a file that no longer exists; the clients then report that the server does not start. Remove the entries in the client, e.g. for Claude Code with `claude mcp remove --scope user azure-devops`, for the other clients in their file ([MCP clients](05-mcp-clients.md)). You can delete the backups `*.azdo-mcp-backup-*` next to these files.

### Portable version

1. Turn off “Start with Windows” in the tray menu if it is on.
2. Exit the Manager (tray menu “Exit”) and close the MCP clients.
3. Delete the folder of the portable version.
4. Remove the entries in the MCP clients (as above).

### Remove all data

If connections, PATs and log should go too, delete this folder after uninstalling:

```text
%LOCALAPPDATA%\AzdoMcpData\
```

This removes the encrypted PATs. Also revoke the PATs in Azure DevOps (“User settings” → “Personal access tokens”) if they are no longer needed.
