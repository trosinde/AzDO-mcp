## MODIFIED Requirements

### Requirement: Tray icon and status
The Manager SHALL show the app glyph in white on a blue tile in the notification area, in one of four states: running
(no dot), attention (yellow dot top right: PAT within its lead time or approval pending), error (red dot top right: PAT
expired or connection not usable), stopped (grey tile with pause bars). A click SHALL open the tray menu; a double-click
SHALL open the main window.

#### Scenario: Pending approval
- **WHEN** an approval is pending
- **THEN** the tray icon shows the yellow dot

#### Scenario: Stopped
- **WHEN** the user chooses "Stop all server instances"
- **THEN** the tray icon turns grey with pause bars and the tooltip reads "AzDO MCP Manager – Server paused"

### Requirement: Tray menu
The tray menu SHALL contain: header "AzDO MCP Manager" with status dot and "Server running · N clients active" (or
"Server paused"), one entry per connection with status dot and expiry hint ("PAT in N days", "PAT expired"),
"Open manager", "Open approvals (N)", "Stop all server instances" (while stopped: "Resume all server instances"),
"Start with Windows" with check mark, "Exit". Its colours SHALL come from the theme.

#### Scenario: Connection entry
- **WHEN** the user clicks connection "SHOP" in the menu
- **THEN** the main window opens on "Connections & PATs" with SHOP selected

#### Scenario: Stop and resume
- **WHEN** the user clicks "Stop all server instances" and then "Resume all server instances"
- **THEN** all running server instances reject calls while stopped and serve them again after resuming

#### Scenario: Exit
- **WHEN** the user clicks "Exit"
- **THEN** the Manager exits; running server instances keep serving "Allowed" calls

### Requirement: Autostart without admin
"Start with Windows" SHALL be stored in `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` and start the Manager
minimised to the tray. It SHALL be on by default after installation.

#### Scenario: Toggle autostart
- **WHEN** the user unticks "Start with Windows"
- **THEN** the HKCU Run entry is removed

## ADDED Requirements

### Requirement: Tray tooltip
The tooltip SHALL read "AzDO MCP Manager – <status>", or "AzDO MCP Manager – Open approvals (N)" while approvals are
pending.

#### Scenario: Approval in the tooltip
- **WHEN** one approval is pending
- **THEN** the tooltip reads "AzDO MCP Manager – Open approvals (1)"
