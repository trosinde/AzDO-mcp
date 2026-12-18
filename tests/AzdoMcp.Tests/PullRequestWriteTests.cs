using System.Net;
using System.Text.Json.Nodes;
using AzdoMcp.Core;
using AzdoMcp.Core.Connections;
using AzdoMcp.Core.Ipc;
using AzdoMcp.Core.Permissions;
using AzdoMcp.Core.Tools;

namespace AzdoMcp.Tests;

public class AiMarkingTests
{
    [Fact]
    public void Trailers_are_read_from_the_last_paragraph()
    {
        var t = AiMarking.Trailers("Fix: retry\n\nBody text: not a trailer\n\nAI-Usage: assisted\nai-tool:  GitHub Copilot (agent)\nAI-Model: claude-sonnet-4-5\n");
        Assert.Equal("assisted", t["AI-Usage"]);
        Assert.Equal("GitHub Copilot (agent)", t["AI-Tool"]);
        Assert.Equal("claude-sonnet-4-5", t["ai-model"]);
        Assert.False(t.ContainsKey("Body text"));
    }

    [Theory]
    [InlineData("Fix\n\nAI-Usage: none", "None")]
    [InlineData("Fix\r\n\r\nAI-Usage: generated\r\nAI-Tool: Claude Code", "Generated")]
    [InlineData("Fix\n\nAI-Usage: Assisted", null)]
    [InlineData("Fix\n\nAI-Usage: maybe", null)]
    [InlineData("Fix without trailers", null)]
    [InlineData("Fix\n\nAI-Usage: assisted\n\nSigned-off-by: Max Muster", null)]
    public void Usage_values(string message, string? expected) => Assert.Equal(expected, AiMarking.Parse("c1", message).Usage?.ToString());

    [Fact]
    public void Highest_level_wins_and_unmarked_never_lowers_it()
    {
        var s = new AiMarkingSummary(
        [
            new("c1", AiUsage.Assisted, "GitHub Copilot (agent)", "gpt-5"),
            new("c2", AiUsage.Generated, "Claude Code", "claude-opus-4-5"),
            new("c3", AiUsage.Assisted, "GitHub Copilot (agent)", "gpt-5, claude-opus-4-5"),
            new("c4", null, null, null),
        ], false);

        Assert.Equal("AI-Generated", s.Label);
        Assert.Equal("4 (generated 1, assisted 2)", s.CountText);
        Assert.Equal(["gpt-5", "claude-opus-4-5"], s.Models);
        Assert.Equal(["GitHub Copilot (agent)", "Claude Code"], s.Tools);
        Assert.Equal("1 commit without AI marking", s.UnmarkedText);
    }

    [Fact]
    public void Only_none_has_no_label()
    {
        var s = new AiMarkingSummary([new("c1", AiUsage.None, null, null)], false);
        Assert.Null(s.Label);
        Assert.Equal("none", s.LevelText);
        Assert.Equal("§0010", AiMarking.Code(s));
    }

    [Fact]
    public void Preview_text_for_the_approval_window()
    {
        var s = new AiMarkingSummary([new("c1", AiUsage.Generated, null, "m1"), new("c2", AiUsage.Assisted, null, null)], false);
        Assert.Equal("AI-Generated (2 commits: generated 1, assisted 1); models m1", AiMarking.PreviewText(s));
    }

    [Fact]
    public void Code_is_at_most_five_characters_and_first()
    {
        var s = new AiMarkingSummary([new("c1", AiUsage.Generated, null, null), new("c2", AiUsage.Assisted, null, null), new("c3", AiUsage.Assisted, null, null), new("c4", null, null, null)], false);

        Assert.Equal("§1201", AiMarking.Code(s));
        Assert.Equal("§1201\nIntro", AiMarking.Description("Intro", s));
        Assert.Equal("§1201", AiMarking.Description(null, s));
    }

    [Fact]
    public void Counts_above_nine_use_letters_and_stop_at_z()
    {
        var many = Enumerable.Range(0, 40).Select(i => new CommitMarking($"g{i}", AiUsage.Generated, null, null))
            .Concat(Enumerable.Range(0, 12).Select(i => new CommitMarking($"a{i}", AiUsage.Assisted, null, null))).ToList();

        Assert.Equal("§zc00", AiMarking.Code(new AiMarkingSummary(many, false)));
    }

    [Fact]
    public void Too_long_description_is_an_error_not_shortened()
    {
        var s = new AiMarkingSummary([new("c1", AiUsage.Assisted, null, null)], false);

        Assert.Equal(4000, AiMarking.Description(new string('x', 3994), s).Length);
        var ex = Assert.Throws<ToolArgumentException>(() => AiMarking.Description(new string('x', 3995), s));
        Assert.Contains("3995 characters, at most 3994", ex.Message, StringComparison.Ordinal);
        Assert.Throws<ToolArgumentException>(() => AiMarking.CheckLength(new string('x', 3995)));
        AiMarking.CheckLength(new string('x', 3994));
    }

    [Fact]
    public void An_existing_code_or_old_block_is_replaced()
    {
        var s = new AiMarkingSummary([new("c1", AiUsage.None, null, null)], false);

        Assert.Equal("§0010\nIntro", AiMarking.Description("§2000\nIntro", s));
        Assert.Equal("§0010\nIntro", AiMarking.Description("Intro\n\n" + AiMarking.BlockMarker + "\nold block", s));
    }

    [Theory]
    [InlineData("§1201\nIntro", "AI-Generated", 1, 2, 0, 1, "code")]
    [InlineData("§0300", "AI-Assisted", 0, 3, 0, 0, "code")]
    [InlineData("§0020\n", "none", 0, 0, 2, 0, "code")]
    [InlineData("Intro\n\n<!-- ai-marking -->\n---\n**AI marking** (set by AzDO MCP Manager)\n- Level: AI-Generated\n- Commits: 4 (generated 1, assisted 2)\n- 1 commit without AI marking", "AI-Generated", 1, 2, 0, 1, "block")]
    public void Marking_is_read_back(string description, string level, int generated, int assisted, int none, int unmarked, string source)
    {
        var m = AiMarking.Read(description, [])!;

        Assert.Equal((level, generated, assisted, none, unmarked, source), (m.Level, m.Generated!.Value, m.Assisted!.Value, m.None!.Value, m.WithoutMarking!.Value, m.Source));
    }

    [Fact]
    public void Only_label_or_nothing()
    {
        Assert.Equal("AI-Assisted", AiMarking.Read("Some text", ["team", "AI-Assisted"])!.Level);
        Assert.Null(AiMarking.Read("Some text", ["team"]));
        Assert.Null(AiMarking.Read("§12 not a code", []));
        Assert.Null(AiMarking.Read("Price § 1201 in the text", []));
    }
}

public class PullRequestWriteTests
{
    private const string Generated = "Prototype export\n\nAI-Usage: generated\nAI-Tool: Claude Code\nAI-Model: claude-opus-4-5";
    private const string Assisted = "Add retry\n\nAI-Usage: assisted\nAI-Tool: GitHub Copilot (agent)\nAI-Model: gpt-5";

    private static string Commits(params (string Id, string Message, bool Truncated)[] commits) =>
        new JsonObject
        {
            ["count"] = commits.Length,
            ["value"] = new JsonArray(commits.Select(c => (JsonNode)new JsonObject
            {
                ["commitId"] = c.Id,
                ["comment"] = c.Truncated ? c.Message.Split('\n')[0] : c.Message,
                ["commentTruncated"] = c.Truncated ? true : null,
            }).ToArray()),
        }.ToJsonString();

    /// <summary>Repository "web" with default branch main, branch feature/retry (tip c2) and no open pull request.</summary>
    private static Harness Setup(params (string Id, string Message, bool Truncated)[] commits)
    {
        var h = new Harness("SHOP");
        h.Http.On("repositories/web/refs?filter=heads/feature/retry", """{"value":[{"name":"refs/heads/feature/retry","objectId":"c2"}]}""");
        h.Http.On("repositories/web?api-version", """{"name":"web","defaultBranch":"refs/heads/main"}""");
        h.Http.On("pullrequests?searchCriteria.sourceRefName", """{"value":[]}""");
        h.Http.On("itemVersion.version=feature/retry&", Commits(commits));
        h.Http.On("repositories/web/pullrequests?api-version", """{"pullRequestId":7,"repository":{"name":"web"}}""", method: HttpMethod.Post);
        h.Http.On("pullRequests/7/commits", Commits(commits));
        h.Http.On("pullRequests/7/labels", """{"name":"x"}""", method: HttpMethod.Post);
        foreach (var c in commits.Where(c => c.Truncated))
        {
            h.Http.On($"repositories/web/commits/{c.Id}?", new JsonObject { ["commitId"] = c.Id, ["comment"] = c.Message }.ToJsonString());
        }

        return h;
    }

    private static Task<ToolCallResult> Create(Harness h, object? extra = null) =>
        h.Call("create_pull_request", extra ?? new { repository = "web", sourceBranch = "feature/retry", title = "Retry the handshake", project = "SHOP" });

    private static RecordedRequest Post(Harness h, string match) =>
        h.Http.Requests.Single(r => r.Method == HttpMethod.Post && r.Url.Contains(match, StringComparison.OrdinalIgnoreCase));

    [Fact]
    public async Task Creates_into_the_default_branch_with_label_and_block()
    {
        using var h = Setup(("c2", Generated, false), ("c1", Assisted, true));
        var r = await Create(h);

        Assert.False(r.IsError, r.Text);
        var json = JsonNode.Parse(r.Text)!;
        Assert.Equal(7, json["id"]!.GetValue<int>());
        Assert.Equal("main", json["targetBranch"]!.GetValue<string>());
        Assert.EndsWith("/SHOP/_git/web/pullrequest/7", json["url"]!.GetValue<string>());
        Assert.Equal("AI-Generated", json["aiMarking"]!["level"]!.GetValue<string>());
        Assert.True(json["aiMarking"]!["labelSet"]!.GetValue<bool>());

        var body = JsonNode.Parse(Post(h, "repositories/web/pullrequests?").Body!)!;
        Assert.Equal("refs/heads/feature/retry", body["sourceRefName"]!.GetValue<string>());
        Assert.Equal("refs/heads/main", body["targetRefName"]!.GetValue<string>());
        Assert.False(body["isDraft"]!.GetValue<bool>());
        var description = body["description"]!.GetValue<string>();
        Assert.Equal("§1100", description);

        Assert.Contains("AI-Generated", Post(h, "pullRequests/7/labels").Body);
        Assert.Contains(h.Http.Requests, x => x.Url.Contains("repositories/web/commits/c1?", StringComparison.Ordinal)); // truncated message read in full
        Assert.DoesNotContain(h.Http.Requests, x => x.Method == HttpMethod.Patch); // preview equals the pull request's commits

        var rec = h.Records()[^1];
        Assert.True(rec.IsWrite);
        Assert.Equal("OK", rec.Result);
    }

    [Fact]
    public async Task Approval_shows_ai_marking()
    {
        using var h = Setup(("c2", Generated, false), ("c1", Assisted, false));
        await Create(h);

        var request = Assert.Single(h.Manager.Requests);
        Assert.Equal("Claude Code wants to create a pull request in SHOP", request.Title);
        Assert.Contains("feature/retry → main", request.Summary);
        Assert.Contains("AI-Generated (2 commits: generated 1, assisted 1)", request.Summary);
        Assert.DoesNotContain(h.Records(), x => x.Result.Contains("Retry the handshake", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Denied_creates_nothing()
    {
        using var h = Setup(("c2", Generated, false));
        h.Manager.Outcome = ApprovalOutcome.Denied;
        var r = await Create(h);

        Assert.True(r.IsError);
        Assert.DoesNotContain(h.Http.Requests, x => x.Method != HttpMethod.Get);
    }

    [Fact]
    public async Task Draft_with_work_items()
    {
        using var h = Setup(("c2", Assisted, false));
        var r = await Create(h, new { repository = "web", sourceBranch = "refs/heads/feature/retry", targetBranch = "main", title = "Retry", draft = true, workItemIds = new[] { 4711 } });

        Assert.False(r.IsError, r.Text);
        var body = JsonNode.Parse(Post(h, "repositories/web/pullrequests?").Body!)!;
        Assert.True(body["isDraft"]!.GetValue<bool>());
        Assert.Equal("4711", body["workItemRefs"]![0]!["id"]!.GetValue<string>());
        Assert.Contains("AI-Assisted", Post(h, "pullRequests/7/labels").Body);
    }

    [Fact]
    public async Task Missing_source_branch_creates_nothing()
    {
        using var h = Setup(("c2", Assisted, false));
        h.Http.On("repositories/web/refs?filter=heads/feature/retry", """{"value":[{"name":"refs/heads/feature/retry-old","objectId":"c9"}]}""");
        var r = await Create(h);

        Assert.True(r.IsError);
        Assert.Equal("Branch “feature/retry” not found in web – push it first.", r.Text);
        Assert.DoesNotContain(h.Http.Requests, x => x.Method == HttpMethod.Post);
    }

    [Fact]
    public async Task Active_pull_request_is_returned()
    {
        using var h = Setup(("c2", Assisted, false));
        h.Http.On("pullrequests?searchCriteria.sourceRefName", """{"value":[{"pullRequestId":5,"repository":{"name":"web"}}]}""");
        var r = await Create(h);

        Assert.False(r.IsError, r.Text);
        var json = JsonNode.Parse(r.Text)!;
        Assert.True(json["existing"]!.GetValue<bool>());
        Assert.Equal(5, json["id"]!.GetValue<int>());
        Assert.DoesNotContain(h.Http.Requests, x => x.Method == HttpMethod.Post);
    }

    [Fact]
    public async Task Only_none_sets_no_label()
    {
        using var h = Setup(("c2", "Fix typo\n\nAI-Usage: none", false));
        var r = await Create(h);

        Assert.False(r.IsError, r.Text);
        Assert.Equal("none", JsonNode.Parse(r.Text)!["aiMarking"]!["level"]!.GetValue<string>());
        Assert.DoesNotContain(h.Http.Requests, x => x.Url.Contains("/labels", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Commit_without_marking_is_named_but_does_not_block()
    {
        using var h = Setup(("c2", Assisted, false), ("c1abcdef99", "Quick fix", false));
        var r = await Create(h);

        Assert.False(r.IsError, r.Text);
        var json = JsonNode.Parse(r.Text)!;
        Assert.Equal(1, json["aiMarking"]!["withoutMarking"]!.GetValue<int>());
        Assert.Contains("1 commit without AI marking: c1abcdef", json["notes"]!.ToJsonString());
        Assert.Equal("§0101", JsonNode.Parse(Post(h, "repositories/web/pullrequests?").Body!)!["description"]!.GetValue<string>());
    }

    [Fact]
    public async Task Too_long_description_creates_nothing()
    {
        using var h = Setup(("c2", Generated, false));
        var r = await Create(h, new { repository = "web", sourceBranch = "feature/retry", title = "Retry", description = new string('x', 3995), project = "SHOP" });

        Assert.True(r.IsError);
        Assert.Contains("Description too long", r.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(h.Http.Requests, x => x.Method == HttpMethod.Post);
    }

    [Fact]
    public async Task Label_failure_keeps_the_pull_request()
    {
        using var h = Setup(("c2", Generated, false));
        h.Http.On("pullRequests/7/labels", """{"message":"not supported"}""", HttpStatusCode.NotFound, HttpMethod.Post);
        var r = await Create(h);

        Assert.False(r.IsError, r.Text);
        var json = JsonNode.Parse(r.Text)!;
        Assert.False(json["aiMarking"]!["labelSet"]!.GetValue<bool>());
        Assert.Contains("could not be set", json["notes"]!.ToJsonString());
    }

    [Fact]
    public async Task Pull_request_commits_replace_the_preview()
    {
        using var h = Setup(("c2", Assisted, false));
        h.Http.On("pullRequests/7/commits", Commits(("c2", Assisted, false), ("c0", Generated, false)));
        h.Http.On("repositories/web/pullrequests/7?", """{"pullRequestId":7}""", method: HttpMethod.Patch);
        var r = await Create(h);

        Assert.False(r.IsError, r.Text);
        var patch = h.Http.Requests.Single(x => x.Method == HttpMethod.Patch);
        Assert.Equal("§1100", JsonNode.Parse(patch.Body!)!["description"]!.GetValue<string>());
        Assert.Contains("AI-Generated", Post(h, "pullRequests/7/labels").Body);
        Assert.Contains("differ from the preview", JsonNode.Parse(r.Text)!["notes"]!.ToJsonString());
    }

    /// <summary>Pull request 9 in repository web (ID r1) of project SHOP with the given description and labels.</summary>
    private static Harness SetupUpdate(string description, string[] labels, params (string Id, string Message, bool Truncated)[] commits)
    {
        var h = new Harness("SHOP");
        var labelJson = new JsonArray(labels.Select(l => (JsonNode)new JsonObject { ["name"] = l }).ToArray());
        h.Http.On("_apis/git/pullrequests/9?", new JsonObject
        {
            ["pullRequestId"] = 9,
            ["description"] = description,
            ["repository"] = new JsonObject { ["id"] = "r1", ["name"] = "web", ["project"] = new JsonObject { ["name"] = "SHOP" } },
        }.ToJsonString(), method: HttpMethod.Get);
        h.Http.On("pullRequests/9/commits", Commits(commits));
        h.Http.On("pullRequests/9/labels?", new JsonObject { ["value"] = labelJson }.ToJsonString(), method: HttpMethod.Get);
        h.Http.On("pullRequests/9/labels", """{"name":"x"}""", method: HttpMethod.Post);
        h.Http.On("pullRequests/9/labels/", "{}", method: HttpMethod.Delete);
        h.Http.On("repositories/r1/pullrequests/9?", """{"pullRequestId":9}""", method: HttpMethod.Patch);
        return h;
    }

    private static string PatchedDescription(Harness h) =>
        JsonNode.Parse(h.Http.Requests.Single(x => x.Method == HttpMethod.Patch).Body!)!["description"]!.GetValue<string>();

    [Fact]
    public async Task Update_overwrites_the_description_and_fixes_the_label()
    {
        using var h = SetupUpdate("§0100\nOld text", ["AI-Assisted"], ("c2", Assisted, false), ("c3", Generated, false));
        var r = await h.Call("update_pull_request", new { id = 9, description = "New text", project = "SHOP" });

        Assert.False(r.IsError, r.Text);
        Assert.Equal("§1100\nNew text", PatchedDescription(h));
        Assert.Contains("AI-Generated", Post(h, "pullRequests/9/labels").Body);
        Assert.Contains(h.Http.Requests, x => x.Method == HttpMethod.Delete && x.Url.Contains("labels/AI-Assisted", StringComparison.Ordinal));
        var json = JsonNode.Parse(r.Text)!;
        Assert.Equal("§1100", json["aiMarking"]!["code"]!.GetValue<string>());
        Assert.True(json["aiMarking"]!["labelSet"]!.GetValue<bool>());
    }

    [Fact]
    public async Task Update_without_description_keeps_the_text_and_renews_the_code()
    {
        using var h = SetupUpdate("§0100\nOld text", ["AI-Assisted"], ("c2", Assisted, false), ("c4", Assisted, false));
        var r = await h.Call("update_pull_request", new { id = 9, title = "Better title", project = "SHOP" });

        Assert.False(r.IsError, r.Text);
        Assert.Equal("§0200\nOld text", PatchedDescription(h));
        Assert.Equal("Better title", JsonNode.Parse(h.Http.Requests.Single(x => x.Method == HttpMethod.Patch).Body!)!["title"]!.GetValue<string>());
        Assert.DoesNotContain(h.Http.Requests, x => x.Method == HttpMethod.Post || x.Method == HttpMethod.Delete); // label already right
    }

    [Fact]
    public async Task Update_sets_a_missing_label()
    {
        using var h = SetupUpdate("Text without code", [], ("c3", Generated, false));
        var r = await h.Call("update_pull_request", new { id = 9, project = "SHOP" });

        Assert.False(r.IsError, r.Text);
        Assert.Equal("§1000\nText without code", PatchedDescription(h));
        Assert.Contains("AI-Generated", Post(h, "pullRequests/9/labels").Body);
    }

    [Fact]
    public async Task Update_with_too_long_description_changes_nothing()
    {
        using var h = SetupUpdate("§0100\nOld text", [], ("c2", Assisted, false));
        var r = await h.Call("update_pull_request", new { id = 9, description = new string('x', 3995), project = "SHOP" });

        Assert.True(r.IsError);
        Assert.Contains("Description too long", r.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(h.Http.Requests, x => x.Method == HttpMethod.Patch || x.Method == HttpMethod.Post);
    }

    [Fact]
    public async Task Update_refuses_a_pull_request_of_another_project()
    {
        using var h = SetupUpdate("x", [], ("c2", Assisted, false));
        h.Http.On("_apis/git/pullrequests/9?", """{"pullRequestId":9,"repository":{"id":"r1","name":"web","project":{"name":"OTHER"}}}""", method: HttpMethod.Get);
        var r = await h.Call("update_pull_request", new { id = 9, description = "New", project = "SHOP" });

        Assert.True(r.IsError);
        Assert.Contains("does not exist in SHOP", r.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(h.Http.Requests, x => x.Method == HttpMethod.Patch);
    }

    private const string MaxId = "11111111-1111-1111-1111-111111111111";
    private const string ErikaId = "22222222-2222-2222-2222-222222222222";

    private static string Person(string id, string name, string account) =>
        new JsonObject { ["id"] = id, ["providerDisplayName"] = name, ["isActive"] = true, ["properties"] = new JsonObject { ["Account"] = new JsonObject { ["$value"] = account } } }.ToJsonString();

    /// <summary>Identity search: "muster-1" finds Max, "muster-2" Erika, "muster" both, "Max Muster" nobody (only account names are searched), else nobody.</summary>
    private static void People(Harness h)
    {
        var max = Person(MaxId, "Max Muster", "muster-1");
        var erika = Person(ErikaId, "Erika Muster", "muster-2");
        h.Http.On("_apis/identities?", """{"count":0,"value":[]}""");
        h.Http.On("filterValue=muster&", $$"""{"count":2,"value":[{{max}},{{erika}}]}""");
        h.Http.On("filterValue=muster-1&", $$"""{"count":1,"value":[{{max}}]}""");
        h.Http.On("filterValue=muster-2&", $$"""{"count":1,"value":[{{erika}}]}""");
    }

    private const string AdminId = "33333333-3333-3333-3333-333333333333";

    private static string DomainPerson(string id, string name, string domain, string account, bool active = true) =>
        new JsonObject
        {
            ["id"] = id, ["providerDisplayName"] = name, ["isActive"] = active,
            ["properties"] = new JsonObject
            {
                ["Account"] = new JsonObject { ["$value"] = account },
                ["Domain"] = new JsonObject { ["$value"] = domain },
                ["Mail"] = new JsonObject { ["$value"] = "max.muster@example.com" },
            },
        }.ToJsonString();

    /// <summary>Max has a normal and an admin account with the same display name, plus an old inactive one.</summary>
    private static void TwoAccounts(Harness h)
    {
        var normal = DomainPerson(MaxId, "Max Muster", "EXAMPLE", "muster-1");
        var admin = DomainPerson(AdminId, "Max Muster", "EXAMPLE", "a-muster-1");
        var old = DomainPerson("44444444-4444-4444-4444-444444444444", "Max Muster", "OLD", "mmuster", active: false);
        h.Http.On("_apis/identities?", """{"count":0,"value":[]}""");
        h.Http.On("filterValue=Max Muster&", $$"""{"count":3,"value":[{{normal}},{{admin}},{{old}}]}""");
        h.Http.On("filterValue=muster-1&", $$"""{"count":2,"value":[{{normal}},{{admin}}]}""");
    }

    [Fact]
    public async Task Find_identities_lists_the_accounts_of_a_name()
    {
        using var h = new Harness("SHOP");
        TwoAccounts(h);

        var r = await h.Call("find_identities", new { query = "Max Muster", project = "SHOP" });

        Assert.False(r.IsError, r.Text);
        var json = JsonNode.Parse(r.Text)!;
        Assert.Equal([@"EXAMPLE\a-muster-1", @"EXAMPLE\muster-1"], json["people"]!.AsArray().Select(p => p!["account"]!.GetValue<string>()));
        Assert.Contains("ask the user which account", json["note"]!.GetValue<string>(), StringComparison.Ordinal);
        Assert.Equal(3, JsonNode.Parse((await h.Call("find_identities", new { query = "Max Muster", includeInactive = true, project = "SHOP" })).Text)!["count"]!.GetValue<int>());
        Assert.True((await h.Call("find_identities", new { query = "M", project = "SHOP" })).IsError);
    }

    [Fact]
    public async Task Account_with_domain_picks_the_right_one_and_never_the_admin_account()
    {
        using var h = SetupUpdate("x", [], ("c2", Assisted, false));
        TwoAccounts(h);
        h.Http.On("pullRequests/9/reviewers/", "{}", method: HttpMethod.Put);

        var right = await h.Call("add_pull_request_reviewers", new { id = 9, reviewers = new[] { @"EXAMPLE\muster-1" }, project = "SHOP" });
        var wrongDomain = await h.Call("add_pull_request_reviewers", new { id = 9, reviewers = new[] { @"OTHER\muster-1" }, project = "SHOP" });

        Assert.False(right.IsError, right.Text);
        Assert.Single(h.Http.Requests, x => x.Method == HttpMethod.Put && x.Url.Contains($"reviewers/{MaxId}", StringComparison.Ordinal));
        Assert.DoesNotContain(h.Http.Requests, x => x.Url.Contains($"reviewers/{AdminId}", StringComparison.Ordinal));
        Assert.True(wrongDomain.IsError);
        Assert.Contains("find_identities", wrongDomain.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Reviewers_are_added_by_account_name()
    {
        using var h = SetupUpdate("x", [], ("c2", Assisted, false));
        People(h);
        h.Http.On("pullRequests/9/reviewers/", "{}", method: HttpMethod.Put);

        var r = await h.Call("add_pull_request_reviewers", new { id = 9, reviewers = new[] { "muster-1", @"EXAMPLE\muster-2" }, required = true, project = "SHOP" });

        Assert.False(r.IsError, r.Text);
        var puts = h.Http.Requests.Where(x => x.Method == HttpMethod.Put).ToList();
        Assert.Equal(2, puts.Count);
        Assert.Contains(puts, x => x.Url.Contains($"reviewers/{MaxId}", StringComparison.Ordinal));
        Assert.Contains(puts, x => x.Url.Contains($"reviewers/{ErikaId}", StringComparison.Ordinal));
        Assert.All(puts, x => Assert.True(JsonNode.Parse(x.Body!)!["isRequired"]!.GetValue<bool>()));
        Assert.Contains("Erika Muster", r.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Partial_or_unknown_account_adds_nobody()
    {
        using var h = SetupUpdate("x", [], ("c2", Assisted, false));
        People(h);

        var partial = await h.Call("add_pull_request_reviewers", new { id = 9, reviewers = new[] { "muster-1", "muster" }, project = "SHOP" });
        var unknown = await h.Call("add_pull_request_reviewers", new { id = 9, reviewers = new[] { "Max Muster" }, project = "SHOP" });

        Assert.True(partial.IsError);
        Assert.Contains("No person with account name “muster”", partial.Text, StringComparison.Ordinal);
        Assert.Contains("Max Muster (muster-1)", partial.Text, StringComparison.Ordinal);
        Assert.True(unknown.IsError);
        Assert.Contains("not the display name or mail address", unknown.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(h.Http.Requests, x => x.Method == HttpMethod.Put);
    }

    [Fact]
    public async Task Mentions_in_a_new_pull_request_become_ids()
    {
        using var h = Setup(("c2", Generated, false));
        People(h);

        var r = await Create(h, new
        {
            repository = "web", sourceBranch = "feature/retry", title = "Retry", project = "SHOP",
            description = "@{muster-1} and @{EXAMPLE\\muster-2} please review. Mail me at me@example.com. @erika.muster@example.com `@{Code}`",
        });

        Assert.False(r.IsError, r.Text);
        var description = JsonNode.Parse(Post(h, "repositories/web/pullrequests?").Body!)!["description"]!.GetValue<string>();
        Assert.Equal($"§1000\n@<{MaxId}> and @<{ErikaId}> please review. Mail me at me@example.com. @erika.muster@example.com `@{{Code}}`", description);
        Assert.Equal(["Max Muster (muster-1)", "Erika Muster (muster-2)"],
            JsonNode.Parse(r.Text)!["mentioned"]!.AsArray().Select(x => x!.GetValue<string>()));
    }

    [Fact]
    public async Task Unknown_mention_creates_nothing()
    {
        using var h = Setup(("c2", Generated, false));
        People(h);

        var r = await Create(h, new { repository = "web", sourceBranch = "feature/retry", title = "Retry", project = "SHOP", description = "@{nobody} look" });

        Assert.True(r.IsError);
        Assert.Contains("No person with account name", r.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(h.Http.Requests, x => x.Method == HttpMethod.Post);
    }

    [Fact]
    public async Task Mentions_in_an_updated_description_become_ids()
    {
        using var h = SetupUpdate("§0100\nOld", ["AI-Assisted"], ("c2", Assisted, false));
        People(h);

        var r = await h.Call("update_pull_request", new { id = 9, description = "Ping @{muster-1}", project = "SHOP" });

        Assert.False(r.IsError, r.Text);
        Assert.Equal($"§0100\nPing @<{MaxId}>", PatchedDescription(h));
    }

    [Fact]
    public void Write_group_defaults_to_ask()
    {
        using var h = new Harness("SHOP");
        var tool = ToolCatalog.Find("create_pull_request")!;
        Assert.True(tool.IsWrite);
        Assert.Equal(PermissionMode.Ask, PermissionEvaluator.Evaluate(tool, h.Proj("SHOP"), new PermissionSettings()).Mode);
        Assert.Equal(AccessArea.Code, Access.AreaOf(ToolGroup.PullRequestsWrite));
        Assert.Equal("Write pull requests", ToolGroup.PullRequestsWrite.Display());
    }

    [Fact]
    public async Task Write_switch_blocks_pull_requests()
    {
        using var h = Setup(("c2", Assisted, false));
        h.SetProject("SHOP", p => p.AllowWrite = false);
        var r = await Create(h);

        Assert.True(r.IsError);
        Assert.Contains("write switch off", r.Text);
        Assert.Empty(h.Http.Requests);
    }

    [Fact]
    public async Task Code_write_no_blocks()
    {
        using var h = Setup(("c2", Assisted, false));
        h.SetConn("SHOP", c => c.PatScope = new AreaRights { Areas = { [AccessArea.Code] = new AreaAccess(Check.Yes, Check.No) } });
        var tools = ToolCatalog.All;
        var settings = new PermissionSettings();

        Assert.Equal(PermissionMode.Blocked, PermissionEvaluator.Evaluate(tools.Single(t => t.Name == "create_pull_request"), h.Proj("SHOP"), settings).Mode);
        Assert.Equal(PermissionMode.Ask, PermissionEvaluator.Evaluate(tools.Single(t => t.Name == "update_work_item"), h.Proj("SHOP"), settings).Mode);
        var r = await Create(h);
        Assert.True(r.IsError);
        Assert.Contains("read only", r.Text);
    }
}
