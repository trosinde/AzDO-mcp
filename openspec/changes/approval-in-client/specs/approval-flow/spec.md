## ADDED Requirements

### Requirement: Approval in the client
For a call in mode "Ask" the server SHALL ask the user in the AI client (MCP form elicitation) instead of the
Manager when the client announced form elicitation and the setting "Ask in the chat of the AI client when it can" is
on (default on). Accept SHALL allow the call once; decline, cancel or no answer within the approval timeout SHALL deny it.

#### Scenario: Accepted in the client
- **WHEN** Claude Code supports elicitation and the user accepts the question for `update_work_item`
- **THEN** the call is executed and the Manager is not asked

#### Scenario: Declined in the client
- **WHEN** the user declines the question
- **THEN** the tool returns "Denied by the user in the client." and nothing is sent to Azure DevOps

### Requirement: Fallback to the approval window
If the client lacks form elicitation, the setting is off, or the question cannot be shown, the server SHALL use the
Manager's approval window and SHALL NOT send an elicitation request to a client without the capability.

#### Scenario: Client without elicitation
- **WHEN** the client did not announce elicitation
- **THEN** no elicitation request is sent and the Manager's approval window is used

#### Scenario: Question fails
- **WHEN** the elicitation request fails
- **THEN** the server falls back to the Manager's approval window

#### Scenario: Setting off
- **WHEN** the setting is off
- **THEN** every approval goes through the Manager's approval window

## MODIFIED Requirements

### Requirement: Manager not running
If the question is not asked in the client and the Manager cannot be reached, calls in mode "Ask" SHALL be denied immediately with a message telling the user to start the AzDO MCP Manager. Calls in mode "Allowed" SHALL work without the Manager.

#### Scenario: Manager closed
- **WHEN** the Manager is not running, the client cannot show questions and `update_work_item` (Ask) is called
- **THEN** the call is denied with "AzDO MCP Manager not running – approval not possible"

#### Scenario: Manager closed, question in the client
- **WHEN** the Manager is not running and the client supports elicitation
- **THEN** the user is asked in the client and the call runs if accepted
