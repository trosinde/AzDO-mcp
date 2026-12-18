# Proposal

## Why

"Ask" always opens the Manager's approval window next to the clock, outside the chat the user is working in. MCP
clients that support elicitation (e.g. Claude Code) can show the question in their own chat, which keeps the user in
one place and works even when the Manager is not running.

## What changes

- For a call in mode "Ask" the server asks in the client (MCP form elicitation) when the client announced the
  capability at startup and the setting "Ask in the chat of the AI client when it can" is on (default on).
- Accept = allow once, decline/cancel = deny, no answer within the approval timeout = deny.
- If the client cannot show the question, or showing it fails, the server uses the Manager's approval window as
  before. A client without the capability is never sent the request.
- New setting in `permissions.json` (`askInClient`), checkbox on "Tools & permissions", part of the configuration
  export and import.

## Impact

- `ToolExecutor` (new overload with `IClientApproval`), `IClientApproval` in `AzdoMcp.Core.Ipc`,
  `ElicitationApproval` in `AzdoMcp.Server`, `PermissionSettings.AskInClient`, `ConfigTransfer`,
  `PermissionsViewModel` and view; manual chapters 1, 6, 8, 11; spec `approval-flow`.
- No new packages (MCP SDK 2.4.0 already offers `ElicitAsync`).
