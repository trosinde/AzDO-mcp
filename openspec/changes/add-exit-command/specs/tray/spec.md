## ADDED Requirements

### Requirement: Exit from the command line
`AzdoMcp.Manager.exe --exit` and `azdo-mcp.exe exit` SHALL ask a running Manager over its pipe to shut down. The
Manager SHALL ask every server instance to exit (at most 5 s), write an audit record, remove the tray icon and exit.
The command SHALL wait until the Manager has exited (at most 10 s), SHALL NOT open a window or tray icon, and SHALL
report "AzDO MCP stopped (N server instances)." with exit code 0. If no Manager runs, it SHALL report
"AzDO MCP is not running." with exit code 0. Server instances that did not exit SHALL give exit code 4, a Manager
that does not respond exit code 5. Only with `--force` SHALL remaining `AzdoMcp.Manager.exe` and `azdo-mcp.exe`
processes from the same program folder be killed.

#### Scenario: Stop everything
- **WHEN** the Manager runs with two server instances and the user runs `azdo-mcp.exe exit`
- **THEN** both server instances exit, the tray icon disappears, the output is "AzDO MCP stopped (2 server instances)." and the exit code is 0

#### Scenario: Nothing running
- **WHEN** no Manager runs and the user runs `azdo-mcp.exe exit`
- **THEN** the output is "AzDO MCP is not running." and the exit code is 0

#### Scenario: Manager hangs
- **WHEN** the Manager does not answer within 10 s
- **THEN** the output is "AzDO MCP Manager did not respond.", the exit code is 5 and no process is killed

#### Scenario: Force
- **WHEN** the Manager does not answer and the user runs `azdo-mcp.exe exit --force`
- **THEN** the remaining processes from the program folder are killed and the exit code is 0
