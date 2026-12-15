# Tasks

## 1. Tray

- [x] 1.1 `TrayState` and new icon (tile, white glyph, dot top right, stopped grey) (D1, D2). Verify: CI build (Windows)
- [x] 1.2 `MainViewModel.StopAllCommand`, `IsStopped`, `StopMenuText` (D3). Verify: `TrayModelTests.Tray_stop_and_resume_all_server_instances`
- [x] 1.3 Menu: stop/resume, "Start with Windows", no "Open log folder", theme colours. Verify: CI build, screenshot `tray.png`

## 2. Docs

- [x] 2.1 Manual: old entry names replaced. Verify: `ManualCompletenessTests`
- [x] 2.2 `openspec validate --all --strict`
- [ ] 2.3 Re-render `tray.png` with `tools/Screenshots` (owner, Windows) — from the CI artifact `screenshots`
