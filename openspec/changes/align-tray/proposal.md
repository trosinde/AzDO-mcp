# Proposal

## Why

All MCP servers of the family (AzDO, SonarQube, Dependency-Track, Polarion, ServiceNow, Outlook, Intranet) shall have
the same tray icon and tray menu. SonarQube MCP and Dependency-Track MCP set the current form. AzDO MCP has the same menu
window but older details: an outline glyph without a stopped state, "Restart servers" instead of stopping and resuming,
"Start at sign-in" instead of "Start with Windows", an extra "Open log folder" entry and fixed light colours in the menu.

## What changes

- **Icon**: the glyph (three squares and a plus) in white on a blue tile. Four states as in SonarQube MCP: running (no
  dot), attention (yellow dot: approval waiting or PAT expiring), error (red dot: PAT expired or connection not usable),
  stopped (grey tile with pause bars). The dot sits top right with a white ring.
- **Menu**: "Restart servers" becomes "Stop all server instances" / "Resume all server instances" (the same pause the
  Overview already offers). "Start at sign-in" becomes "Start with Windows". "Open log folder" is removed; the Log page
  covers it. The menu takes its colours from the theme.
- **Tooltip** while stopped reads "AzDO MCP Manager – Server paused".

No change to connections, permissions, approvals, PAT reminders or the server.

## Impact

- `src/AzdoMcp.Manager/Tray/*`, `src/AzdoMcp.Manager/App.xaml.cs`, `MainViewModel` (stop/resume).
- Spec `tray`, manual chapters that name the old entries.
