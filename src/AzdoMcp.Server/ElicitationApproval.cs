using AzdoMcp.Core.Ipc;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace AzdoMcp.Server;

/// <summary>
/// "Ask" as an MCP elicitation: the client shows the question in its own chat and the user accepts or declines.
/// Used only when the client announced form elicitation at startup; otherwise the Manager's window stays.
/// </summary>
internal sealed class ElicitationApproval(McpServer server, TextWriter log) : IClientApproval
{
    public bool IsSupported => server.ClientCapabilities?.Elicitation?.Form is not null;

    public async Task<ApprovalOutcome?> AskAsync(ApprovalRequest request, TimeSpan timeout, CancellationToken ct)
    {
        using var wait = CancellationTokenSource.CreateLinkedTokenSource(ct);
        wait.CancelAfter(timeout);
        try
        {
            var result = await server.ElicitAsync(new ElicitRequestParams
            {
                Message = Message(request),
                RequestedSchema = new ElicitRequestParams.RequestSchema(),
            }, wait.Token).ConfigureAwait(false);
            return result.IsAccepted ? ApprovalOutcome.Approved : ApprovalOutcome.Denied;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return ApprovalOutcome.TimedOut;
        }
        catch (Exception ex) when (ex is McpException or InvalidOperationException or ArgumentException or IOException)
        {
            // The client could not show the question: fall back to the Manager's approval window.
            await log.WriteLineAsync($"Approval in the client not possible ({ex.GetType().Name}) – using the Manager's window.").ConfigureAwait(false);
            return null;
        }
    }

    /// <summary>Text shown in the client: the same title and summary as the Manager's approval window.</summary>
    internal static string Message(ApprovalRequest r) =>
        string.IsNullOrWhiteSpace(r.Summary)
            ? $"{r.Title}\n\nAccept = allow once · Decline = deny."
            : $"{r.Title}\n\n{r.Summary}\n\nAccept = allow once · Decline = deny.";
}
