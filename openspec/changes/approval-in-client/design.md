# Design

## D1 Decision per call

`McpSetup` passes an `ElicitationApproval` for the calling MCP session to `ToolExecutor.ExecuteAsync`. In `AskAsync`
the executor first builds the same `ApprovalRequest` as today (title, summary, audit "waiting for approval"), then:

1. `IsSupported` (client capability `elicitation.form`) and setting on → ask in the client.
2. Result Approved / Denied / TimedOut → done. Result null (exception) → step 3.
3. Manager's approval window as before.

## D2 Elicitation request

Form mode with an empty schema: the decision is the action (accept / decline / cancel), no fields to fill.
Message = title, summary and "Accept = allow once · Decline = deny." Timeout = the approval timeout (2 min); the
SDK request is cancelled when it expires.

## D3 Texts

"Denied by the user in the client.", "No answer – denied in the client (after 2 min).", audit result
"denied in the client". Approved calls are logged as today ("OK" or the Azure DevOps error).

## D4 Trust

The answer comes from the client. A client configured to answer elicitations automatically (e.g. a hook) could
approve without the user. The setting allows forcing the Manager's window; the manual says so.
