# Proposal

## Why

All MCP servers of the family (AzDO, SonarQube, Dependency-Track, Polarion, ServiceNow, Outlook, Intranet) shall find,
offer and install updates the same way; Polarion MCP sets the form. Here the Manager has no built-in update source: without a hand-made `update.json` it shows "Updates: not configured" and never updates. It also checks only at start and never offers prereleases to a prerelease installation.

## What changes

- GitHub releases of `trosinde/AzDO-mcp` are the default feed; `update.json` can still name another source or turn updates off with `"source": ""`.
- The installed Manager checks again every six hours while it runs (silently, result in the footer).
- A prerelease installation also follows prereleases (`UpdateSettings.IncludePrereleases`).
- The manual chapter *Update and uninstall* describes this.

## Impact

- `src/AzdoMcp.Manager.Core/Services/UpdateService.cs`, `src/AzdoMcp.Manager/Updater.cs`, `src/AzdoMcp.Manager/App.xaml.cs`, `docs/manual/10-update-and-uninstall.md`, tests `UpdaterStatusTests`.
- Spec `packaging`: requirement "Updates".
