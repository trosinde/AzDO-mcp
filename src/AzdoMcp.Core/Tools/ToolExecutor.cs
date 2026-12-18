using System.Diagnostics;
using System.Text.Json;
using AzdoMcp.Core.Audit;
using AzdoMcp.Core.Azdo;
using AzdoMcp.Core.Connections;
using AzdoMcp.Core.Ipc;
using AzdoMcp.Core.Permissions;

namespace AzdoMcp.Core.Tools;

public sealed record ToolCallResult(string Text, bool IsError);

/// <summary>
/// Resolves the connection, applies permissions (block / approval / pause), runs one tool,
/// maps errors and writes the audit record.
/// </summary>
public sealed class ToolExecutor
{
    public const string PausedText = "Paused by the user";
    public const string DeniedText = "Denied by the user";
    public const string TimedOutText = "No answer – denied";
    public const string NoManagerText = "AzDO MCP Manager not running – approval not possible";

    private readonly ConnectionStore _store;
    private readonly AzdoClientFactory _clients;
    private readonly AuditLog _audit;
    private readonly PermissionStore _permissions;
    private readonly IManagerChannel _manager;
    private readonly TimeProvider _time;

    public ToolExecutor(ConnectionStore store, AzdoClientFactory clients, AuditLog audit,
        PermissionStore? permissions = null, IManagerChannel? manager = null, TimeProvider? time = null)
    {
        _store = store;
        _clients = clients;
        _audit = audit;
        _permissions = permissions ?? new PermissionStore(store.Paths);
        _manager = manager ?? new NoManagerChannel();
        _time = time ?? TimeProvider.System;
    }

    public PermissionStore Permissions => _permissions;

    /// <summary>Instructions for MCP initialize with the current Short names.</summary>
    public string Instructions()
    {
        try
        {
            return ServerInstructions.Build(_store.AllProjects());
        }
        catch (ConfigurationException)
        {
            return ServerInstructions.Build([]);
        }
    }

    /// <summary>Tools to offer in tools/list for the current configuration.</summary>
    public IReadOnlyList<ToolDefinition> VisibleTools()
    {
        try
        {
            return ToolListing.Visible(_permissions.Get(), _store.AllProjects());
        }
        catch (ConfigurationException)
        {
            return ToolCatalog.All;
        }
    }

    public Task<ToolCallResult> ExecuteAsync(string toolName, IReadOnlyDictionary<string, JsonElement>? arguments, string clientName, CancellationToken ct = default) =>
        ExecuteAsync(toolName, arguments, clientName, null, ct);

    /// <summary>Runs a tool; with <paramref name="clientApproval"/>, "Ask" is asked in the client when it supports that.</summary>
    public async Task<ToolCallResult> ExecuteAsync(string toolName, IReadOnlyDictionary<string, JsonElement>? arguments, string clientName, IClientApproval? clientApproval, CancellationToken ct = default)
    {
        var started = Stopwatch.GetTimestamp();
        var tool = ToolCatalog.Find(toolName);
        var args = new ToolArgs(arguments);
        ProjectRef? target = null;
        int? workItemId = null;
        string? pat = null;

        string? requestId = null;
        _manager.SetClientName(clientName);
        _manager.NotifyCall();

        ToolCallResult Finish(string text, bool isError, AuditOutcome outcome, string result)
        {
            if (pat is not null)
            {
                text = SecretScrubber.Scrub(text, pat);
            }

            TryAudit(new AuditRecord
            {
                Time = _time.GetUtcNow(),
                Client = clientName,
                Tool = toolName,
                Connection = target?.Alias,
                DurationMs = (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds,
                Outcome = outcome,
                Result = result,
                IsWrite = tool?.IsWrite ?? false,
                WorkItemId = workItemId,
                RequestId = requestId,
                ProcessId = Environment.ProcessId,
            });
            return new ToolCallResult(text, isError);
        }

        if (tool is null)
        {
            return Finish($"Unknown tool “{toolName}”.", true, AuditOutcome.Error, "unknown tool");
        }

        if (_manager.IsPaused)
        {
            return Finish(PausedText + " – resume in AzDO MCP Manager.", true, AuditOutcome.Blocked, "paused");
        }

        try
        {
            AzdoClient? client = null;
            if (tool.NeedsConnection)
            {
                target = Resolve(args.String("project"), out var error);
                if (target is null)
                {
                    return Finish(error!, true, AuditOutcome.Error, "no connection");
                }

            }

            PermissionDecision decision;
            try
            {
                decision = PermissionEvaluator.Evaluate(tool, target, _permissions.Get());
            }
            catch (ConfigurationException ex)
            {
                // Fail closed: an unreadable permission file never grants rights.
                return Finish($"Permissions not readable – open AzDO MCP Manager. {ex.Message}", true, AuditOutcome.Blocked, "blocked");
            }

            if (decision.Mode == PermissionMode.Blocked)
            {
                workItemId = SafeId(args);
                return Finish(decision.Reason + ".", true, AuditOutcome.Blocked, "blocked");
            }

            if (target is not null)
            {
                pat = _store.GetPat(target.Connection);
                client = _clients.Create(target, pat);
            }

            // Work item IDs are collection-wide: an item of another project is refused before any
            // approval request or write, so project settings cannot be bypassed.
            if (target is not null && client is not null && WorkItemIdTools.Contains(tool.Name) && SafeId(args) is { } checkId)
            {
                if (await ForeignProjectAsync(client, target, checkId, ct).ConfigureAwait(false) is { } foreign)
                {
                    workItemId = checkId;
                    return Finish(foreign, true, AuditOutcome.Blocked, "denied");
                }
            }

            if (decision.Mode == PermissionMode.Ask)
            {
                var denied = await AskAsync(tool, args, target, client, clientName, started, clientApproval, ct).ConfigureAwait(false);
                requestId = denied.RequestId;
                workItemId = SafeId(args);
                if (denied.Result is { } refusal)
                {
                    return Finish(refusal.Text, true, AuditOutcome.Denied, refusal.Audit);
                }
            }

            var invocation = new ToolInvocation
            {
                Args = args,
                Client = client,
                Store = _store,
                Time = _time,
                Permissions = _permissions.Get(),
                ProjectAlias = target?.Alias,
                Target = target,
                CancellationToken = ct,
            };

            try
            {
                var text = await tool.Handler(invocation).ConfigureAwait(false);
                workItemId = invocation.WorkItemId;
                MarkAuth(target?.Connection, failed: false);
                return Finish(text, false, AuditOutcome.Ok, "OK");
            }
            finally
            {
                workItemId ??= invocation.WorkItemId;
            }
        }
        catch (AzdoApiException ex)
        {
            if (ex.Kind == AzdoErrorKind.Unauthorized)
            {
                MarkAuth(target?.Connection, failed: true);
            }

            return Finish(ex.Message, true, AuditOutcome.Error, ex.ShortResult);
        }
        catch (ToolArgumentException ex)
        {
            return Finish(ex.Message, true, AuditOutcome.Error, "invalid parameters");
        }
        catch (SecretUnreadableException ex)
        {
            return Finish(ex.Message, true, AuditOutcome.Error, SecretUnreadableException.ShortText);
        }
        catch (ConfigurationException ex)
        {
            return Finish($"Configuration invalid – open AzDO MCP Manager. {ex.Message}", true, AuditOutcome.Error, "configuration invalid");
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            return Finish("Canceled.", true, AuditOutcome.Error, "canceled");
        }
        catch (Exception ex) when (ex is IOException or JsonException or InvalidOperationException or FormatException or UnauthorizedAccessException)
        {
            return Finish($"Internal error ({ex.GetType().Name}): {ex.Message}", true, AuditOutcome.Error, "internal error");
        }
    }

    private async Task<(string RequestId, (string Text, string Audit)? Result)> AskAsync(
        ToolDefinition tool, ToolArgs args, ProjectRef? target, AzdoClient? client, string clientName, long started, IClientApproval? clientApproval, CancellationToken ct)
    {
        var now = _time.GetUtcNow();
        var request = new ApprovalRequest
        {
            Client = clientName,
            Tool = tool.Name,
            Connection = target?.Alias,
            WorkItemId = SafeId(args),
            Title = ChangeSummary.Title(clientName, tool, args, target?.Alias),
            Summary = await ChangeSummary.BuildAsync(tool, args, client, ct).ConfigureAwait(false),
            CreatedAt = now,
            ExpiresAt = now + _manager.ApprovalTimeout,
            ProcessId = Environment.ProcessId,
        };

        TryAudit(new AuditRecord
        {
            Time = now,
            Client = clientName,
            Tool = tool.Name,
            Connection = target?.Alias,
            DurationMs = (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds,
            Outcome = AuditOutcome.Pending,
            Result = "waiting for approval",
            IsWrite = tool.IsWrite,
            WorkItemId = request.WorkItemId,
            RequestId = request.RequestId,
            ProcessId = Environment.ProcessId,
        });

        // In the client's own chat when it can show the question (MCP elicitation), otherwise the Manager's window.
        ApprovalOutcome? inClient = null;
        if (clientApproval is { IsSupported: true } && AsksInClient())
        {
            inClient = await clientApproval.AskAsync(request, _manager.ApprovalTimeout, ct).ConfigureAwait(false);
        }

        var outcome = inClient ?? await _manager.RequestApprovalAsync(request, ct).ConfigureAwait(false);
        var where = inClient is null ? "" : " in the client";
        return (request.RequestId, outcome switch
        {
            ApprovalOutcome.Approved => null,
            ApprovalOutcome.Denied => (DeniedText + where + ".", "denied" + where),
            ApprovalOutcome.TimedOut => (TimedOutText + where + " (after " + _manager.ApprovalTimeout.TotalMinutes.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " min).", "denied" + where),
            _ => (NoManagerText + ". Start the Manager or set the tool to “Allowed” under “Tools & permissions”.", "denied – Manager not running"),
        });
    }

    private bool AsksInClient()
    {
        try
        {
            return _permissions.Get().AsksInClient;
        }
        catch (ConfigurationException)
        {
            return false; // unreadable settings: keep the Manager's window
        }
    }

    private static int? SafeId(ToolArgs args)
    {
        try
        {
            return args.Int("id");
        }
        catch (ToolArgumentException)
        {
            return null;
        }
    }

    /// <summary>Finds the configured project for a "project" argument; error text lists the configured aliases.</summary>
    private static readonly HashSet<string> WorkItemIdTools =
    [
        "get_work_item", "get_linked_work_items", "get_work_item_revisions",
        "update_work_item", "add_work_item_comment", "update_work_item_comment", "add_work_item_relation", "add_work_item_attachment",
    ];

    /// <summary>Error text when the item lies in another project; null when it belongs to the target or cannot be read.</summary>
    private static async Task<string?> ForeignProjectAsync(AzdoClient client, ProjectRef target, int id, CancellationToken ct)
    {
        string? owner;
        try
        {
            var item = await client.GetAsync($"{client.CollectionUrl}/_apis/wit/workitems/{id}?fields=System.TeamProject&api-version={AzdoClient.ApiVersion}", ct).ConfigureAwait(false);
            owner = item?["fields"]?["System.TeamProject"]?.GetValue<string>();
        }
        catch (AzdoApiException ex) when (ex.Kind is AzdoErrorKind.NotFound or AzdoErrorKind.Forbidden or AzdoErrorKind.BadRequest or AzdoErrorKind.NotAvailable)
        {
            return null; // the tool itself reports "not found" / "no access"
        }

        if (owner is null || string.Equals(owner, target.Project.Name, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var configured = target.Connection.Projects.FirstOrDefault(p => string.Equals(p.Name, owner, StringComparison.OrdinalIgnoreCase));
        return configured is null
            ? $"Work item {id} does not belong to {target.Alias}"
            : $"Work item {id} does not belong to {target.Alias} – it is in {configured.Alias}";
    }

    public ProjectRef? Resolve(string? alias, out string? error)
    {
        var all = _store.AllProjects();
        if (all.Count == 0)
        {
            error = "No project configured – in AzDO MCP Manager, add a connection under “Connections & PATs” and discover projects.";
            return null;
        }

        var found = _store.FindProject(alias);
        if (found is not null)
        {
            error = null;
            return found;
        }

        var names = string.Join(", ", all.Select(p => p.Alias));
        error = string.IsNullOrWhiteSpace(alias)
            ? $"No default project set. Give “project”: {names}."
            : $"Unknown short name “{alias}”. Configured: {names}.";
        return null;
    }

    private void MarkAuth(Connection? connection, bool failed)
    {
        if (connection is null || (connection.LastAuthFailure is not null) == failed)
        {
            return;
        }

        try
        {
            _store.Update(connection.Id, c => c.LastAuthFailure = failed ? _time.GetUtcNow() : null);
        }
        catch (Exception ex) when (ex is IOException or TimeoutException or UnauthorizedAccessException)
        {
            // Status is informational; never fail a call because of it.
        }
    }

    private void TryAudit(AuditRecord record)
    {
        try
        {
            _audit.Append(record);
        }
        catch (Exception ex) when (ex is IOException or TimeoutException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Log not writable: {ex.Message}");
        }
    }
}

public static class ClientNames
{
    /// <summary>Maps MCP clientInfo names to the names shown in the Manager.</summary>
    public static string Display(string? clientInfoName)
    {
        if (string.IsNullOrWhiteSpace(clientInfoName))
        {
            return "unknown";
        }

        var n = clientInfoName.Trim().ToLowerInvariant();
        return n switch
        {
            _ when n.Contains("claude-code") || n == "claude code" => "Claude Code",
            _ when n.Contains("claude") => "Claude Desktop",
            _ when n.Contains("opencode") => "OpenCode",
            _ when n.Contains("visual studio code") || n.Contains("vscode") || n.Contains("copilot") => "VS Code / Copilot",
            _ => clientInfoName.Trim(),
        };
    }
}
