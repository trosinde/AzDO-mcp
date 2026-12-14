# Design

## D1 Reference

`trosinde/SonarQube-mcp`, `src/SonarMcp.Manager/Tray/`: `TrayState` (Running, Attention, Error, Stopped), icon drawn in
code, dot top right (8/24, white ring 1.2/24), grey tile `#8A8A8A` with two pause bars when stopped.

## D2 State mapping

`IsStopped` (host paused) → Stopped; otherwise `OverallLevel` Error → Error; Warning or an open approval → Attention;
else Running.

## D3 Stop and resume

`MainViewModel.StopAllCommand` toggles `ManagerHost.PauseAsync` / `ResumeAsync`, the same calls as the Overview button.
"Restart" stays on the Overview page for reloading connections and permissions.
