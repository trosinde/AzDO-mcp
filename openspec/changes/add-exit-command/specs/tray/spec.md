## ADDED Requirements

### Requirement: Exit from the command line
`AzdoMcp.Manager.exe --exit` and `azdo-mcp.exe exit` SHALL ask a running Manager over its pipe to shut down. The
Manager SHALL ask every server instance to exit (at most 5 s), write an audit record, remove the tray icon and exit.
The command SHALL wait until the Manager has exited (at most 10 s) and SHALL NOT open a window or tray icon.

#### Scenario: Stop everything
- **WHEN** the Manager runs with two server instances and the user runs `azdo-mcp.exe exit`
- **THEN** both server instances exit, the tray icon disappears, the output is "AzDO MCP stopped (2 server instances)." and the exit code is 0

#### Scenario: Nothing running
- **WHEN** no Manager runs and the user runs `azdo-mcp.exe exit`
- **THEN** the output is "AzDO MCP is not running." and the exit code is 0

### Requirement: Exit codes of the exit command
The exit command SHALL return 0 when everything stopped or nothing ran, 4 when server instances did not exit and 5
when the Manager did not respond or did not end in time.

#### Scenario: Server instance stays
- **WHEN** one server instance does not exit within 5 s
- **THEN** the output is "1 server instances did not exit.", the Manager exits anyway and the exit code is 4

#### Scenario: Manager hangs
- **WHEN** the Manager does not answer within 10 s
- **THEN** the output is "AzDO MCP Manager did not respond." and the exit code is 5

### Requirement: Forced exit
Only with `--force` SHALL the exit command kill the remaining `AzdoMcp.Manager.exe` and `azdo-mcp.exe` processes
from the same program folder, and only after exit code 4 or 5. Without `--force` it SHALL never kill a process.

#### Scenario: Force
- **WHEN** the Manager does not answer and the user runs `azdo-mcp.exe exit --force`
- **THEN** the remaining processes from the program folder are killed, the output names how many and the exit code is 0

#### Scenario: Without force
- **WHEN** the Manager does not answer and the user runs `azdo-mcp.exe exit`
- **THEN** no process is killed
