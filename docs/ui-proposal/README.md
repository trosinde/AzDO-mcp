# UI proposal → WPF views

Source: design canvas “AzDO MCP Manager – UI proposal” (artboards as `*.dc.html`). Host, collection and person names
are replaced by placeholders. The artboards are the original design and keep their **German** texts; they are
historical. Since the switch to English (OpenSpec change `switch-to-english`) the English texts of the application are
authoritative, and the pictures in the manual and README are real screenshots (`tools/Screenshots`), not renderings of
these artboards.

| Artboard | Content | WPF view | View model (Manager.Core) |
|---|---|---|---|
| `Main.dc.html` | 1 · Overview (projects per connection) | `src/AzdoMcp.Manager/Views/OverviewView.xaml` | `OverviewViewModel` |
| `Verbindung.dc.html` | 2 · Connection & PAT (PAT scope, discover projects) | `Views/ConnectionsView.xaml` | `ConnectionsViewModel` |
| `Clients.dc.html` | 3 · Connect MCP clients | `Views/ClientsView.xaml` | `ClientsViewModel` |
| `Tools.dc.html` | 4 · Tools & permissions (group → tool → connection → project) | `Views/PermissionsView.xaml` | `PermissionsViewModel` |
| `Protokoll.dc.html` | 5 · Log | `Views/LogView.xaml` | `LogViewModel` |
| `Tray.dc.html` (menu) | 6 · Tray menu | `Tray/TrayMenuWindow.xaml`, `Tray/TrayIcon.cs` | `MainViewModel` (tray properties) |
| `Tray.dc.html` (toast) | 6 · Approval toast | `Tray/ApprovalWindow.xaml` | `ApprovalRequest` (Core/Ipc) |
| `Erkennung.dc.html` | 7 · Project discovery | `Views/ProjectDiscoveryView.xaml` (step “Projects” of the wizard) | `SetupWizardViewModel` |
| `NeuEinlesen.dc.html` | 8 · Rescan | `Views/ProjectRescanView.xaml` | `ProjectRescanViewModel` |
| `ClientsTools.dc.html` | 9 · Connect MCP clients, tool cards (English, current; change `unify-client-setup`) – template for all MCP servers of the family | `Views/ClientsView.xaml` | `ClientsViewModel` (`ToolCard`, `ClientCard`) |

Frame (title bar, navigation, footer “User installation · no admin”, “v… · Updates: …”): `MainWindow.xaml`. Colours,
pills and traffic lights: `Themes/Theme.xaml`.

## Setup wizard (no artboard of its own)

At the owner's request, discovery runs as a wizard that goes through each selected project:
**Connection** (only for a new connection: URL, PAT, test with PAT scope as in artboard 2) → **Projects**
(artboard 7) → **Project k of n** (short name with suggestion and preview, default project, write switch, mode per
tool group, effective permission on the right; style as artboards 2 and 4) → **Summary** → “Apply (N projects)”.
“Rescan” (artboard 8) passes checked new projects to the project steps of the wizard.

## Deliberate deviations from the design

- **Title bar**: standard Windows 11 window frame instead of a rebuilt bar (same look, snap layouts stay).
- **Connections & PATs**: server type wraps, PAT buttons below the field, “Default project” as a list across all
  projects instead of a check box “default connection” (the default applies per project) – too narrow at 1120 px otherwise.
- **Project discovery**: all new projects with at least one readable area are preselected (even code only);
  the artboard shows such a project unchecked.
- **MCP clients**: replaced by artboard 9 (`ClientsTools.dc.html`): one card per tool with a CLI | Desktop toggle,
  folded setup prompt, Copilot CLI and OpenCode 1.x/2.x and WSL.
- **Short names**: “alias” is called “short name” in the UI; under “Connections & PATs” there is a field per project
  below the projects box to rename it (no artboard).
- **Permission display**: instead of one traffic light per area (write / read only / no access), all pages show
  “read | write” per area with yes (green), no (red), n/a or ? (grey, with tooltip). There is no yellow for permissions;
  for “read only” the status names the reason.
- **Tools & permissions**: below each group also “connection · all tools” – the wizard sets project modes per group
  there; “↺” removes an override again.
- **Log**: the check box “do not ask again for this session” is dropped – remembering approvals is out of scope.
- **Overview**: the clients are below the connection table instead of next to it – the read/write grid needs the
  width. Number of active clients as tooltip of the status pill; “Rescan” instead of “N new · rescan” (the number of
  new projects is only known after a query).
- **Approval**: a window of its own at the bottom right instead of a Windows toast (toasts with buttons need a COM
  registration).
