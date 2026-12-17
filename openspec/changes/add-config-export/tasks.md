# Tasks

## 1. Core

- [x] 1.1 `ConfigFile`, `ConfigTransfer.Export/Parse/Plan/Apply`, `ConnectionStore.ImportAll` (D1–D3). Verify: `ConfigTransferTests`

## 2. Surfaces

- [x] 2.1 `azdo-mcp.exe config export|import` (D4); import without preview (owner decision). Verify: CI build, `ManualCompletenessTests`
- [x] 2.2 Overview "Export…" / "Import…", `IDialogs.OpenFile` (D4). Verify: CI build (Windows)
- [ ] 2.3 Owner, Windows: export, delete all but one project from the file, change its write switch, import → only that project changed; import into a test profile (`AZDOMCP_DATA`) → connections without PAT

## 3. Docs

- [x] 3.1 Manual chapters 1, 3 (unattended setup), 8, 11. Verify: `ManualCompletenessTests`
- [ ] 3.2 Re-render `overview.png` (owner, Windows, CI artifact `screenshots`)
- [x] 3.3 `openspec validate --all --strict`, CI green, pull request #15
