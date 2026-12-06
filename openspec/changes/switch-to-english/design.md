# Design

## D1 English only, strings stay in code

The strings stay where they are (XAML attributes, C# literals) and are replaced in place. Resource files and a
language switch would touch every view and view model for a second language nobody asked for. If a second language
is wanted later, extracting the then-English strings is a separate change.

## D2 Terms

Fixed English terms, used the same way in UI, server messages, manual and specs:

| German | English |
|---|---|
| Kurzname | short name |
| Schreibschalter | write switch |
| Erlaubt / Nachfragen / Gesperrt | Allowed / Ask / Blocked |
| Lesen / Schreiben (per area) | read / write (column headers “Read”, “Write”) |
| ja / nein / n/a / ? | yes / no / n/a / ? |
| effektives Recht | effective permission |
| Projektrecht | project permission |
| Freigabe | approval |
| Projekte erkennen / Neu einlesen | Discover projects / Rescan |
| Übersicht / Verbindungen & PATs / MCP-Clients / Tools & Rechte / Protokoll | Overview / Connections & PATs / MCP clients / Tools & permissions / Log |
| Work Items lesen / schreiben, Planung | Read work items / Write work items, Planning |

## D3 Culture

The Manager sets `en-US` as thread and UI culture and as `FrameworkElement.Language`. Dates the user reads are
formatted `yyyy-MM-dd`, times `HH:mm`. The audit CSV writes durations with a decimal point.

## D4 Screenshots from the real views

`tools/Screenshots` is a WPF console tool (`net10.0-windows`, not in `AzdoMcp.sln`, not shipped). It references the
Manager, builds a `ManagerContext` on a temporary profile (connections, permissions, audit records, client configs),
uses the in-memory `FakeAzdo` of the tests for discovery and rescan, and connects two simulated MCP servers over a
private named pipe (`AZDOMCP_PIPE`), one of which waits for an approval. It shows the main window off-screen,
navigates through the pages and renders the window content with `RenderTargetBitmap` at scale 2. Tray menu and
approval window are rendered as separate visuals and composed.

The tool needs a Windows desktop session; GitHub's `windows-latest` runner provides one. The workflow uploads the
pictures as an artifact instead of committing them, so a pull request never writes to the repository by itself.

## D5 Manual file names

Chapter files get English names; the test `ManualCompletenessTests` finds chapters by their number prefix (`07-`,
`10-`, `11-`), so it needs no change. The PDF is `AzdoMcp-Manual(-<v>).pdf`, analogous to app-launcher.

## Risks / trade-offs

- [Screenshots differ slightly between runner and user machines (fonts, DPI)] → acceptable; the runner image is the
  reference, the tool can be run locally.
- [Specs edited in place] → only quoted strings and terms change; behaviour stays the same, and the open changes are
  translated with the same term list so their deltas still match the requirement names.
- [Old German log entries] → shown as they are; they expire after 30 days.
