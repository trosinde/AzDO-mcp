## ADDED Requirements

### Requirement: Export without PATs
The Manager ("Export…" on the Overview) and `azdo-mcp.exe config export` SHALL write connections, projects and the
explicitly set modes of every level to a readable JSON file. The file SHALL NOT contain a PAT, PAT expiry, test
results or internal IDs.

#### Scenario: Export
- **WHEN** the user exports a configuration with two connections
- **THEN** the file names both connections and their projects and contains no PAT

### Requirement: Partial import
An import SHALL overwrite only what the file contains and SHALL NOT delete anything. Connections SHALL be matched by
name and projects by name within their connection. A missing connection SHALL be created without a PAT; a missing
project SHALL be added with the write switch off.

#### Scenario: One project only
- **WHEN** the user imports a file that contains only project SHOP with the write switch off
- **THEN** SHOP's write switch is off and every other project, connection and mode is unchanged

#### Scenario: New computer
- **WHEN** the user imports an export into an empty configuration
- **THEN** the connections are created without PAT and the user is asked to enter the PATs

### Requirement: Modes on import
Tools and tool groups the file does not mention SHALL keep their mode. Unknown tools, tool groups and modes in the
file SHALL be ignored and listed. The mode "Default" SHALL remove a setting.

#### Scenario: Tool removed in a later version
- **WHEN** the file sets a mode for a tool this version does not know
- **THEN** that entry is ignored and listed, the rest is imported

### Requirement: Import confirmation and all-or-nothing
The Manager SHALL show the changes and ignored entries and import only after confirmation. `azdo-mcp.exe config
import <file>` SHALL import at once without a preview and then list the changes and ignored entries. If validation
fails (e.g. a short name already in use), nothing SHALL be imported.

#### Scenario: Command line
- **WHEN** the user runs `azdo-mcp.exe config import azdo-mcp-config.json`
- **THEN** the file is imported without a question and the output lists what changed

#### Scenario: Short name conflict
- **WHEN** the file gives a project a short name another project already uses
- **THEN** nothing is imported and the message names the short name
