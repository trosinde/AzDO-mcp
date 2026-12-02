# Manual images

The pictures in this folder and in [`docs/assets/`](../../assets/) are screenshots of the **real** AzDO MCP Manager,
rendered by the dev tool [`tools/Screenshots`](../../../tools/Screenshots/) from the actual WPF views at twice the
size (shown at half size). The tool runs the Manager on a temporary profile with placeholder data only: the collection
`azdo.example.local`, the projects `SHOP`, `OPS`, `MUSTERLAB`, `Lab` and `ARCHIVE`, the person “Max Muster” and an
in-memory Azure DevOps. No real servers, projects, people or PATs appear.

| Picture | View | Content |
|---|---|---|
| `overview.png` | Overview | server status, figures, connections with projects, clients |
| `connections.png` | Connections & PATs | connection list, PAT, short names, connection test with PAT scope |
| `discovery.png` | Discover projects | step “Projects” of the wizard with the permissions per project |
| `rescan.png` | Rescan | newly visible, no longer visible and changed projects |
| `permissions.png` | Tools & permissions | modes per group, tool, connection and project |
| `clients.png` | MCP clients | one card per client with status and setup prompt |
| `log.png` | Log | tool calls and the panel “Approval required” |
| `tray.png` | Tray | tray menu and approval window |

README pictures in `docs/assets/`: `hero.png` (overview), `feature-discovery.png`, `feature-permissions.png`
(tools & permissions with the approval window), `feature-clients.png`, `feature-log.png`.

## Rendering the pictures again

The tool needs Windows. The workflow [Screenshots](../../../.github/workflows/screenshots.yml) runs it on a GitHub
Windows runner for every pull request that changes the Manager, and uploads the pictures as artifact `screenshots`.
Commit them from there. Locally on Windows, from the repository root:

```powershell
dotnet run -c Release --project tools/Screenshots -- .
```

The file names stay the same so the links in the chapters and the README keep working.
