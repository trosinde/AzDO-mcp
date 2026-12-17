# Design

## D1 File

camelCase JSON, `format: "azdo-mcp-config"`, `version: 1`. Names instead of IDs, because IDs differ per computer.
Modes as strings, keys are tool group names (`WorkItemsWrite`) or tool names (`update_work_item`). Only explicitly
set modes are exported, so inherited and default modes stay inherited after an import.

## D2 Merge

`ConfigTransfer.Plan` works on copies and returns the change list, the ignored entries and the new connections;
`Apply` stores connections first (`ConnectionStore.ImportAll`, one write, validation as for saving) and then the
modes. If the connections fail validation, nothing is written. Every field of the file is optional; a missing
field keeps the current value.

## D3 PAT

Export never reads the secret store. Import never writes it: an existing connection keeps its PAT, a new one has
none and shows "PAT not readable" until the user enters it.

## D4 Surfaces

Manager: buttons "Export…" and "Import…" in the Overview header; import confirms with the change list.
CLI: `config export [<file>]` (stdout without file), `config import <file>` stores at once without a preview and
prints the change list afterwards (owner decision: no preview on the command line).
