using AzdoMcp.Core.Connections;
using AzdoMcp.Core.Ipc;
using AzdoMcp.Core.Permissions;
using AzdoMcp.Core.Tools;

namespace AzdoMcp.Tests;

/// <summary>Change approval-in-client: "Ask" as MCP elicitation when the client supports it, else the Manager's window.</summary>
public sealed class ClientApprovalTests : IDisposable
{
    private const string WorkItem = """{"id":9,"rev":3,"fields":{"System.Title":"Crash","System.State":"Active"}}""";
    private readonly Harness _h = new("SHOP");

    public ClientApprovalTests()
    {
        _h.Http.On("_apis/wit/workitems/9", WorkItem);
    }

    private Task<ToolCallResult> Update(IClientApproval? approval) =>
        _h.Call("update_work_item", new { id = 9, state = "Resolved" }, approval);

    private bool Patched => _h.Http.Requests.Any(r => r.Method == HttpMethod.Patch);

    [Fact]
    public async Task Supported_client_is_asked_instead_of_the_manager()
    {
        var client = new FakeClientApproval { Outcome = ApprovalOutcome.Approved };

        var r = await Update(client);

        Assert.False(r.IsError, r.Text);
        Assert.Single(client.Requests);
        Assert.Equal("Claude Code wants to change #9 in SHOP", client.Requests[0].Title);
        Assert.Empty(_h.Manager.Requests);
        Assert.True(Patched);
    }

    [Fact]
    public async Task Declined_in_the_client_changes_nothing()
    {
        var r = await Update(new FakeClientApproval { Outcome = ApprovalOutcome.Denied });

        Assert.True(r.IsError);
        Assert.Equal("Denied by the user in the client.", r.Text);
        Assert.False(Patched);
        Assert.Empty(_h.Manager.Requests);
    }

    [Fact]
    public async Task No_answer_in_the_client_is_denied()
    {
        var r = await Update(new FakeClientApproval { Outcome = ApprovalOutcome.TimedOut });

        Assert.True(r.IsError);
        Assert.StartsWith("No answer – denied in the client (after 2 min)", r.Text, StringComparison.Ordinal);
        Assert.False(Patched);
    }

    [Fact]
    public async Task Client_without_support_uses_the_manager()
    {
        var client = new FakeClientApproval { IsSupported = false };
        _h.Manager.Outcome = ApprovalOutcome.Denied;

        var r = await Update(client);

        Assert.Empty(client.Requests);
        Assert.Single(_h.Manager.Requests);
        Assert.Equal("Denied by the user.", r.Text);
    }

    [Fact]
    public async Task Failed_question_falls_back_to_the_manager()
    {
        var client = new FakeClientApproval { Outcome = null };
        _h.Manager.Outcome = ApprovalOutcome.Approved;

        var r = await Update(client);

        Assert.False(r.IsError, r.Text);
        Assert.Single(client.Requests);
        Assert.Single(_h.Manager.Requests);
        Assert.True(Patched);
    }

    [Fact]
    public async Task Setting_off_always_uses_the_manager()
    {
        _h.Permissions.Update(s => s.AskInClient = false);
        var client = new FakeClientApproval { Outcome = ApprovalOutcome.Approved };
        _h.Manager.Outcome = ApprovalOutcome.Denied;

        var r = await Update(client);

        Assert.Empty(client.Requests);
        Assert.Single(_h.Manager.Requests);
        Assert.True(r.IsError);
    }

    [Fact]
    public async Task Allowed_tools_ask_nobody()
    {
        var client = new FakeClientApproval();

        await _h.Call("get_work_item", new { id = 9 }, client);

        Assert.Empty(client.Requests);
        Assert.Empty(_h.Manager.Requests);
    }

    [Fact]
    public void Default_is_on_and_part_of_the_export()
    {
        Assert.True(new PermissionSettings().AsksInClient);
        _h.Permissions.Update(s => s.AskInClient = false);

        var json = ConfigTransfer.Serialize(ConfigTransfer.Export(_h.Store.GetAll(), _h.Permissions.Get(), DateTimeOffset.Now));
        Assert.Contains("\"askInClient\": false", json, StringComparison.Ordinal);

        using var target = new Harness("SHOP");
        var plan = ConfigTransfer.Plan(ConfigTransfer.Parse(json), target.Store.GetAll(), target.Permissions.Get(), DateTimeOffset.Now);
        ConfigTransfer.Apply(plan, target.Store, target.Permissions);
        Assert.False(target.Permissions.Get().AsksInClient);
        Assert.Contains(plan.Changes, c => c.Contains("off", StringComparison.Ordinal));
    }

    [Fact]
    public void Question_text_names_title_summary_and_choices()
    {
        var text = AzdoMcp.Server.ElicitationApproval.Message(new ApprovalRequest
        {
            Title = "Claude Code wants to change #9 in SHOP",
            Summary = "update_work_item: Status Active → Resolved",
        });

        Assert.Equal("Claude Code wants to change #9 in SHOP\n\nupdate_work_item: Status Active → Resolved\n\nAccept = allow once · Decline = deny.", text);
    }

    public void Dispose() => _h.Dispose();

    private sealed class FakeClientApproval : IClientApproval
    {
        public bool IsSupported { get; init; } = true;

        public ApprovalOutcome? Outcome { get; init; } = ApprovalOutcome.Approved;

        public List<ApprovalRequest> Requests { get; } = [];

        public Task<ApprovalOutcome?> AskAsync(ApprovalRequest request, TimeSpan timeout, CancellationToken ct)
        {
            Requests.Add(request);
            return Task.FromResult(Outcome);
        }
    }
}
