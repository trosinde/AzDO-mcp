# Proposal

## Why

The configuration (connections, projects, short names, write switches, modes on every level) can only be built up by
hand in each Manager. Moving to another computer, handing a starting point to colleagues or keeping a backup needs a
readable file that never contains a PAT. People also want to take over only a part of it, e.g. one project.

## What changes

- "Export…" on the Overview and `azdo-mcp.exe config export [<file>]`: a readable JSON file with connections (name,
  server type, collection URL, reminder), projects (name, short name, default, write switch) and the explicitly set
  modes of every level. No PAT, no PAT expiry, no test results, no internal IDs.
- "Import…" in the Manager shows what would change and merges after confirmation; `azdo-mcp.exe config import <file>`
  merges at once without a preview and lists what it changed (for scripts).
  - Only what the file contains is overwritten; nothing is deleted. A cut-down file imports only that part.
  - Matching by connection name and, within it, by project name. Missing connections are created without a PAT,
    missing projects are added with the write switch off.
  - Tools and groups not in the file keep their mode (new tools keep their default). Unknown tools, groups or modes in
    the file are ignored and listed. `Default` removes a setting.
  - All-or-nothing: a short-name conflict imports nothing.

## Impact

- New `src/AzdoMcp.Core/Connections/ConfigTransfer.cs`, `ConnectionStore.ImportAll`,
  `src/AzdoMcp.Server/ConfigCommand.cs`, Overview view model and view, `IDialogs.OpenFile`.
- New spec `config-transfer`; manual chapters 1, 8 and 11.
- No new packages, no change to PAT storage.
