using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using AzdoMcp.Core;
using AzdoMcp.Core.Audit;
using AzdoMcp.Core.Connections;
using AzdoMcp.Core.Permissions;
using AzdoMcp.Core.Tools;

namespace AzdoMcp.Tests;

/// <summary>In-memory project wiki behind the REST paths the tools use. Titles are case-sensitive.</summary>
internal sealed class FakeWiki
{
    private int _version;

    public FakeWiki(Harness h, string wikis = """{"value":[{"id":"w0","name":"Docs","type":"codeWiki"},{"id":"w1","name":"SHOP.wiki","type":"projectWiki"}]}""")
    {
        h.Http.OnRaw("/_apis/wiki/", Respond);
        h.Http.On("/_apis/wiki/wikis?", wikis);
    }

    public SortedDictionary<string, (string Content, string Version)> Pages { get; } = new(StringComparer.Ordinal);

    public List<(HttpMethod Method, string? IfMatch)> Writes { get; } = [];

    /// <summary>Runs before a write is processed, e.g. a change by somebody else.</summary>
    public Action? BeforeWrite { get; set; }

    /// <summary>Answer sent instead of the real one after the write was processed.</summary>
    public HttpStatusCode? AnswerWith { get; set; }

    /// <summary>The write is answered but not carried out.</summary>
    public bool Ignore { get; set; }

    public FakeWiki Add(string path, string content = "Text")
    {
        Pages[path] = (content, $"v{++_version}");
        return this;
    }

    public string Version(string path) => Pages[path].Version;

    private HttpResponseMessage Respond(HttpRequestMessage request)
    {
        var url = request.RequestUri!;
        Assert.Contains("/SHOP/_apis/wiki/wikis/w1/", url.AbsolutePath, StringComparison.Ordinal);
        if (request.Method == HttpMethod.Get)
        {
            return Read(Query(url, "path")!, Query(url, "recursionLevel"));
        }

        var ifMatch = request.Headers.TryGetValues("If-Match", out var v) ? v.Single() : null;
        Writes.Add((request.Method, ifMatch));
        BeforeWrite?.Invoke();
        var body = request.Content is null ? null : JsonNode.Parse(request.Content.ReadAsStringAsync().GetAwaiter().GetResult());
        var path = Query(url, "path") ?? body!["path"]!.GetValue<string>();
        if (ifMatch is not null && Pages.TryGetValue(path, out var current) && ifMatch != $"\"{current.Version}\"")
        {
            return FakeHttp.Json("""{"message":"The page version is outdated."}""", HttpStatusCode.PreconditionFailed);
        }

        if (!Ignore)
        {
            Change(request.Method, path, body);
        }

        return FakeHttp.Json("{}", AnswerWith ?? HttpStatusCode.OK);
    }

    private void Change(HttpMethod method, string path, JsonNode? body)
    {
        if (method == HttpMethod.Put)
        {
            Add(path, body!["content"]!.GetValue<string>());
            return;
        }

        var tree = Pages.Keys.Where(p => p == path || p.StartsWith(path + "/", StringComparison.Ordinal)).ToList();
        foreach (var p in tree)
        {
            var page = Pages[p];
            Pages.Remove(p);
            if (method == HttpMethod.Post)
            {
                Pages[body!["newPath"]!.GetValue<string>() + p[path.Length..]] = page;
            }
        }
    }

    private HttpResponseMessage Read(string path, string? recursion)
    {
        if (path != "/" && !Pages.ContainsKey(path))
        {
            return FakeHttp.Json("""{"message":"Wiki page not found."}""", HttpStatusCode.NotFound);
        }

        var node = Node(path, recursion switch { "full" => 99, "oneLevel" => 1, _ => 0 });
        if (recursion is null && path != "/")
        {
            node["content"] = Pages[path].Content;
        }

        var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(node.ToJsonString(), Encoding.UTF8, "application/json") };
        response.Headers.TryAddWithoutValidation("ETag", $"\"{(path == "/" ? "root" : Pages[path].Version)}\"");
        return response;
    }

    private JsonObject Node(string path, int depth)
    {
        var prefix = path == "/" ? "/" : path + "/";
        var children = Pages.Keys.Where(p => p.StartsWith(prefix, StringComparison.Ordinal) && !p[prefix.Length..].Contains('/')).ToList();
        return new JsonObject
        {
            ["path"] = path,
            ["id"] = path.Length,
            ["order"] = 3,
            ["isParentPage"] = children.Count > 0,
            ["remoteUrl"] = Fake.Collection + "/SHOP/_wiki/wikis/w1?pagePath=" + Uri.EscapeDataString(path),
            ["subPages"] = new JsonArray(depth == 0 ? [] : children.Select(c => (JsonNode)Node(c, depth - 1)).ToArray()),
        };
    }

    private static string? Query(Uri url, string name) =>
        url.Query.TrimStart('?').Split('&').Select(p => p.Split('=', 2)).Where(p => p[0] == name).Select(p => Uri.UnescapeDataString(p[1])).FirstOrDefault();
}

public class WikiToolTests
{
    private static JsonNode Ok(ToolCallResult r)
    {
        Assert.False(r.IsError, r.Text);
        return JsonNode.Parse(r.Text)!;
    }

    private static void Refused(ToolCallResult r, string text, FakeWiki wiki)
    {
        Assert.True(r.IsError, r.Text);
        Assert.Contains(text, r.Text, StringComparison.Ordinal);
        Assert.Empty(wiki.Writes);
    }

    [Fact]
    public async Task Lists_one_level_or_the_whole_tree()
    {
        using var h = new Harness("SHOP");
        _ = new FakeWiki(h).Add("/A").Add("/A/B").Add("/A/B/C").Add("/D");

        var top = Ok(await h.Call("get_wiki_pages", new { project = "SHOP" }));
        Assert.Equal(["/A", "/D"], top["pages"]!.AsArray().Select(p => p!["path"]!.GetValue<string>()));
        Assert.True(top["pages"]![0]!["hasSubpages"]!.GetValue<bool>());

        var all = Ok(await h.Call("get_wiki_pages", new { path = "/A", recursive = true, project = "SHOP" }));
        Assert.Equal(["/A/B", "/A/B/C"], all["pages"]!.AsArray().Select(p => p!["path"]!.GetValue<string>()));
    }

    [Fact]
    public async Task Reads_a_page_with_its_version()
    {
        using var h = new Harness("SHOP");
        var wiki = new FakeWiki(h).Add("/Über uns", "# Titel\nText");

        var json = Ok(await h.Call("get_wiki_page", new { path = "Über uns/", project = "SHOP" }));

        Assert.Equal("# Titel\nText", json["content"]!.GetValue<string>());
        Assert.Equal(wiki.Version("/Über uns"), json["version"]!.GetValue<string>());
        Assert.True(json["complete"]!.GetValue<bool>());
    }

    [Fact]
    public async Task A_part_of_a_page_has_no_version()
    {
        using var h = new Harness("SHOP");
        _ = new FakeWiki(h).Add("/A", "1\n2\n3\n4").Add("/Long", new string('x', WikiTools.MaxAnswer - 10) + "\n" + new string('y', 50));

        var part = Ok(await h.Call("get_wiki_page", new { path = "/A", fromLine = 2, maxLines = 2, project = "SHOP" }));
        Assert.Equal("2\n3", part["content"]!.GetValue<string>());
        Assert.Equal(4, part["nextLine"]!.GetValue<int>());
        Assert.False(part["complete"]!.GetValue<bool>());
        Assert.Null(part["version"]);

        var first = Ok(await h.Call("get_wiki_page", new { path = "/Long", project = "SHOP" }));
        Assert.Equal(2, first["nextLine"]!.GetValue<int>());
        Assert.Null(first["version"]);

        Assert.Contains("only 4 lines", (await h.Call("get_wiki_page", new { path = "/A", fromLine = 9, project = "SHOP" })).Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Missing_page_names_other_spelling()
    {
        using var h = new Harness("SHOP");
        _ = new FakeWiki(h).Add("/Guides").Add("/Guides/Setup");
        var r = await h.Call("get_wiki_page", new { path = "/Guides/setup", project = "SHOP" });
        Assert.True(r.IsError);
        Assert.Contains("Did you mean “/Guides/Setup”?", r.Text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"value":[{"id":"w0","type":"codeWiki"}]}""", "has no project wiki")]
    [InlineData("""{"value":[{"id":"w1","type":"projectWiki"},{"id":"w2","type":"projectWiki"}]}""", "2 project wikis")]
    public async Task Only_a_single_project_wiki_is_used(string wikis, string message)
    {
        using var h = new Harness("SHOP");
        var wiki = new FakeWiki(h, wikis);
        Refused(await h.Call("create_wiki_page", new { path = "/A", content = "x", project = "SHOP" }), message, wiki);
        Assert.Empty(h.Manager.Requests); // refused before the user is asked
    }

    [Fact]
    public async Task Creates_a_page_and_reads_it_back()
    {
        using var h = new Harness("SHOP");
        var wiki = new FakeWiki(h).Add("/Guides");

        var json = Ok(await h.Call("create_wiki_page", new { path = "/Guides/Prüfung A-1", content = "# Neu", project = "SHOP" }));

        Assert.Equal("# Neu", wiki.Pages["/Guides/Prüfung A-1"].Content);
        Assert.Equal(wiki.Version("/Guides/Prüfung A-1"), json["version"]!.GetValue<string>());
        var write = wiki.Writes.Single();
        Assert.Equal(HttpMethod.Put, write.Method);
        Assert.Null(write.IfMatch);
        var ask = h.Manager.Requests.Single();
        Assert.Equal("Claude Code wants to create wiki page /Guides/Prüfung A-1 in SHOP", ask.Title);
        Assert.Contains("“# Neu”", ask.Summary, StringComparison.Ordinal);
        Assert.True(h.Records()[^1].IsWrite);
    }

    [Theory]
    [InlineData("/A", "already exists")]
    [InlineData("/X/Y", "parent page “/X” does not exist")]
    [InlineData("/", "root of the wiki")]
    [InlineData("/A//B", "empty part")]
    [InlineData("/A/C#", "not allowed")]
    [InlineData("/A/.hidden", "not allowed")]
    public async Task Create_refuses_before_asking(string path, string message)
    {
        using var h = new Harness("SHOP");
        var wiki = new FakeWiki(h).Add("/A", "Old");
        Refused(await h.Call("create_wiki_page", new { path, content = "x", project = "SHOP" }), message, wiki);
        Assert.Empty(h.Manager.Requests);
        Assert.Equal("Old", wiki.Pages["/A"].Content);
    }

    [Fact]
    public async Task Too_long_path_and_too_large_page()
    {
        using var h = new Harness("SHOP");
        var wiki = new FakeWiki(h);
        Refused(await h.Call("create_wiki_page", new { path = "/" + new string('a', 235), content = "x", project = "SHOP" }), "236 characters, at most 235", wiki);
        Refused(await h.Call("create_wiki_page", new { path = "/A", content = new string('x', WikiTools.MaxPageBytes + 1), project = "SHOP" }), "larger than 18 MB", wiki);
    }

    [Fact]
    public async Task Replaces_the_page_with_the_version_as_if_match()
    {
        using var h = new Harness("SHOP");
        var wiki = new FakeWiki(h).Add("/A", "1\n2");
        var version = wiki.Version("/A");

        Ok(await h.Call("update_wiki_page", new { path = "/A", content = "1\n3\n4", version, project = "SHOP" }));

        Assert.Equal("1\n3\n4", wiki.Pages["/A"].Content);
        Assert.Equal((HttpMethod.Put, $"\"{version}\""), wiki.Writes.Single());
        Assert.Contains("2 lines added, 1 removed", h.Manager.Requests.Single().Summary, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Edits_change_only_the_given_text()
    {
        using var h = new Harness("SHOP");
        var wiki = new FakeWiki(h).Add("/A", "# T\r\nold line\r\nend");

        Ok(await h.Call("update_wiki_page", new { path = "/A", edits = new[] { new { oldText = "old line\nend", newText = "new line\nend" }, new { oldText = "# T", newText = "# Title" } }, project = "SHOP" }));

        Assert.Equal("# Title\r\nnew line\r\nend", wiki.Pages["/A"].Content);
    }

    [Theory]
    [InlineData("gone", "is not on the page")]
    [InlineData("aa", "occurs more than once")]
    [InlineData("", "needs “oldText”")]
    [InlineData("b", "already has this content")]
    public async Task Edits_that_do_not_fit_change_nothing(string oldText, string message)
    {
        using var h = new Harness("SHOP");
        var wiki = new FakeWiki(h).Add("/A", "aaa b");
        Refused(await h.Call("update_wiki_page", new { path = "/A", edits = new[] { new { oldText, newText = "b" } }, project = "SHOP" }), message, wiki);
    }

    [Fact]
    public async Task Update_needs_the_current_version()
    {
        using var h = new Harness("SHOP");
        var wiki = new FakeWiki(h).Add("/A", "Old");
        Refused(await h.Call("update_wiki_page", new { path = "/A", content = "x", project = "SHOP" }), "needs “version”", wiki);
        Refused(await h.Call("update_wiki_page", new { path = "/A", content = "x", version = "v0", project = "SHOP" }), "changed in the meantime", wiki);
        Refused(await h.Call("update_wiki_page", new { path = "/A", project = "SHOP" }), "either “edits” or “content”", wiki);
        Refused(await h.Call("update_wiki_page", new { path = "/A", edits = "x", project = "SHOP" }), "must be a list of objects", wiki);
        Refused(await h.Call("update_wiki_page", new { path = "/B", content = "x", version = "v1", project = "SHOP" }), "does not exist", wiki);
    }

    [Fact]
    public async Task Change_at_the_last_moment_is_not_overwritten()
    {
        using var h = new Harness("SHOP");
        var wiki = new FakeWiki(h).Add("/A", "Old");
        wiki.BeforeWrite = () => wiki.Add("/A", "By Max");

        var r = await h.Call("update_wiki_page", new { path = "/A", content = "Mine", version = wiki.Version("/A"), project = "SHOP" });

        Assert.True(r.IsError);
        Assert.Contains("changed in the meantime – nothing overwritten", r.Text, StringComparison.Ordinal);
        Assert.Equal("By Max", wiki.Pages["/A"].Content);
        Assert.Equal("412 changed meanwhile", h.Records()[^1].Result);
    }

    [Fact]
    public async Task Lost_answer_is_checked_and_never_sent_again()
    {
        using var h = new Harness("SHOP");
        var wiki = new FakeWiki(h).Add("/A", "Old");
        wiki.AnswerWith = HttpStatusCode.GatewayTimeout;

        Ok(await h.Call("update_wiki_page", new { path = "/A", content = "New", version = wiki.Version("/A"), project = "SHOP" }));
        Assert.Single(wiki.Writes);

        wiki.Ignore = true;
        var lost = await h.Call("update_wiki_page", new { path = "/A", content = "Newer", version = wiki.Version("/A"), project = "SHOP" });
        Assert.True(lost.IsError);
        Assert.Contains("has not arrived so far", lost.Text, StringComparison.Ordinal);
        Assert.Equal(2, wiki.Writes.Count);

        wiki.AnswerWith = null;
        var silent = await h.Call("update_wiki_page", new { path = "/A", content = "Newer", version = wiki.Version("/A"), project = "SHOP" });
        Assert.True(silent.IsError);
        Assert.Contains("does not show it as sent", silent.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Failed_check_says_the_outcome_is_unclear()
    {
        using var h = new Harness("SHOP");
        var wiki = new FakeWiki(h).Add("/A", "Old");
        wiki.AnswerWith = HttpStatusCode.BadGateway;
        h.Http.Throw = r => wiki.Writes.Count > 0 && r.Method == HttpMethod.Get ? new HttpRequestException("down") : null;

        var r = await h.Call("update_wiki_page", new { path = "/A", content = "New", version = wiki.Version("/A"), project = "SHOP" });

        Assert.True(r.IsError);
        Assert.Contains("Outcome unclear", r.Text, StringComparison.Ordinal);
        Assert.Single(wiki.Writes);
    }

    [Fact]
    public async Task Renames_with_subpages_and_reports_links()
    {
        using var h = new Harness("SHOP");
        var wiki = new FakeWiki(h).Add("/A").Add("/A/Old name", "[up](/D)").Add("/A/Old name/Sub")
            .Add("/D", "[a](/A/Old-name.md#x) [b](/A/Old%20name/Sub) [c](https://example.com/A/Old-name) [d](/A)");
        var version = wiki.Version("/A/Old name");

        var json = Ok(await h.Call("move_wiki_page", new { path = "/A/Old name", newPath = "/A/New", version, project = "SHOP" }));

        Assert.Equal(["/A", "/A/New", "/A/New/Sub", "/D"], wiki.Pages.Keys);
        Assert.Equal((HttpMethod.Post, $"\"{version}\""), wiki.Writes.Single());
        Assert.Equal(1, json["subpagesMoved"]!.GetValue<int>());
        var affected = json["affectedLinks"]!.AsArray().Single()!;
        Assert.Equal("/D", affected["page"]!.GetValue<string>());
        Assert.Equal(["/A/Old-name.md#x", "/A/Old%20name/Sub"], affected["links"]!.AsArray().Select(l => l!.GetValue<string>()));
        Assert.True(json["linkCheckComplete"]!.GetValue<bool>());
        Assert.Contains("/A/Old name → /A/New, 1 subpages, links to correct on 1 pages", h.Manager.Requests.Single().Summary, StringComparison.Ordinal);
        Assert.Contains("pagemoves?", h.Http.Requests.Single(r => r.Method == HttpMethod.Post).Url, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Changes_only_the_position()
    {
        using var h = new Harness("SHOP");
        var wiki = new FakeWiki(h).Add("/A").Add("/B");

        var json = Ok(await h.Call("move_wiki_page", new { path = "/B", newOrder = 0, version = wiki.Version("/B"), project = "SHOP" }));

        Assert.Null(json["affectedLinks"]);
        var body = JsonNode.Parse(h.Http.Requests.Single(r => r.Method == HttpMethod.Post).Body!)!;
        Assert.Equal(("/B", "/B", 0), (body["path"]!.GetValue<string>(), body["newPath"]!.GetValue<string>(), body["newOrder"]!.GetValue<int>()));
    }

    [Theory]
    [InlineData("/A", "/D", "already exists")]
    [InlineData("/A", "/A/B/A", "below itself")]
    [InlineData("/A", "/X/A", "parent page “/X” does not exist")]
    [InlineData("/A", "/A", "already there")]
    [InlineData("/A", null, "Nothing to change")]
    [InlineData("/", "/Z", "root of the wiki")]
    public async Task Move_refuses(string path, string? newPath, string message)
    {
        using var h = new Harness("SHOP");
        var wiki = new FakeWiki(h).Add("/A").Add("/A/B").Add("/D");
        Refused(await h.Call("move_wiki_page", new { path, newPath, version = wiki.Version("/A"), project = "SHOP" }), message, wiki);
        Assert.Empty(h.Manager.Requests);
    }

    [Fact]
    public async Task Move_checks_version_position_and_length_of_subpages()
    {
        using var h = new Harness("SHOP");
        var wiki = new FakeWiki(h).Add("/A").Add("/A/" + new string('b', 200));
        Refused(await h.Call("move_wiki_page", new { path = "/A", newPath = "/B", version = "v0", project = "SHOP" }), "changed in the meantime", wiki);
        Refused(await h.Call("move_wiki_page", new { path = "/A", newOrder = -1, version = wiki.Version("/A"), project = "SHOP" }), "0 or more", wiki);
        Refused(await h.Call("move_wiki_page", new { path = "/A", newPath = "/" + new string('c', 50), version = wiki.Version("/A"), project = "SHOP" }), "Path too long", wiki);
    }

    [Fact]
    public async Task Large_wiki_is_not_completely_checked_for_links()
    {
        using var h = new Harness("SHOP");
        var wiki = new FakeWiki(h).Add("/A");
        for (var i = 0; i < WikiLinks.MaxPages; i++)
        {
            wiki.Add($"/P{i}");
        }

        var json = Ok(await h.Call("move_wiki_page", new { path = "/A", newPath = "/B", version = wiki.Version("/A"), project = "SHOP" }));
        Assert.False(json["linkCheckComplete"]!.GetValue<bool>());
    }

    [Theory]
    [InlineData("[x](./B)", "/A/C", "/A/B", "/A/N", 1)] // neighbour renamed
    [InlineData("[x](./C)", "/A/B", "/A/B", "/D/B", 1)] // the page itself moves away from its neighbour
    [InlineData("[x](./C)", "/A/B/D", "/A/B", "/E", 0)] // both move together
    [InlineData("[x](../A/B)", "/D/E", "/A", "/N", 1)]
    [InlineData("[x](<A page>)", "/C", "/A page", "/N", 1)]
    [InlineData("[x](/_wiki/wikis/w?pagePath=%2FA%2FB&x=1)", "/C", "/A", "/N", 1)]
    [InlineData("[x](mailto:me@example.com) [y](#anchor) [z](//host/A)", "/C", "/A", "/N", 0)]
    public void Broken_links(string content, string page, string from, string to, int expected) =>
        Assert.Equal(expected, WikiLinks.Broken(content, page, from, to).Count);

    [Fact]
    public async Task Deletes_a_page_without_subpages()
    {
        using var h = new Harness("SHOP");
        var wiki = new FakeWiki(h).Add("/A").Add("/AB");

        var json = Ok(await h.Call("delete_wiki_page", new { path = "/A", version = wiki.Version("/A"), project = "SHOP" }));

        Assert.Equal(["/AB"], wiki.Pages.Keys);
        Assert.Equal(["/A"], json["deleted"]!.AsArray().Select(p => p!.GetValue<string>()));
        Assert.Equal("Claude Code wants to delete wiki page /A in SHOP", h.Manager.Requests.Single().Title);
    }

    [Fact]
    public async Task Subpages_are_only_deleted_on_request()
    {
        using var h = new Harness("SHOP");
        var wiki = new FakeWiki(h).Add("/A").Add("/A/B").Add("/A/B/C").Add("/D");
        var version = wiki.Version("/A");
        Refused(await h.Call("delete_wiki_page", new { path = "/A", version, project = "SHOP" }), "2 subpages that would be deleted too: /A/B, /A/B/C", wiki);
        Refused(await h.Call("delete_wiki_page", new { path = "/A", version = "v0", includeSubpages = true, project = "SHOP" }), "changed in the meantime", wiki);
        Refused(await h.Call("delete_wiki_page", new { path = "/", version, includeSubpages = true, project = "SHOP" }), "root of the wiki", wiki);
        Assert.Empty(h.Manager.Requests);

        Ok(await h.Call("delete_wiki_page", new { path = "/A", version, includeSubpages = true, project = "SHOP" }));
        Assert.Equal(["/D"], wiki.Pages.Keys);
        Assert.Contains("and 2 subpages: /A/B, /A/B/C", h.Manager.Requests.Single().Summary, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Subpage_added_during_the_approval_stops_the_deletion()
    {
        using var h = new Harness("SHOP");
        var wiki = new FakeWiki(h).Add("/A").Add("/A/B");
        var approval = new AddingApproval(() => wiki.Add("/A/New"));

        var r = await h.Call("delete_wiki_page", new { path = "/A", version = wiki.Version("/A"), includeSubpages = true, project = "SHOP" }, approval);

        Refused(r, "New subpages since the approval: /A/New", wiki);
        Assert.Equal(3, wiki.Pages.Count);
    }

    private sealed class AddingApproval(Action change) : AzdoMcp.Core.Ipc.IClientApproval
    {
        public bool IsSupported => true;

        public Task<AzdoMcp.Core.Ipc.ApprovalOutcome?> AskAsync(AzdoMcp.Core.Ipc.ApprovalRequest request, TimeSpan timeout, CancellationToken ct)
        {
            change();
            return Task.FromResult<AzdoMcp.Core.Ipc.ApprovalOutcome?>(AzdoMcp.Core.Ipc.ApprovalOutcome.Approved);
        }
    }

    [Fact]
    public async Task Groups_follow_mode_write_switch_and_right()
    {
        Assert.Equal(PermissionMode.Allowed, PermissionSettings.DefaultFor(ToolGroup.WikiRead));
        Assert.Equal(PermissionMode.Ask, PermissionSettings.DefaultFor(ToolGroup.WikiWrite));
        Assert.Equal(AccessArea.Wiki, Access.AreaOf(ToolGroup.WikiWrite));

        using var h = new Harness("SHOP");
        var wiki = new FakeWiki(h).Add("/A");
        var delete = new { path = "/A", version = wiki.Version("/A"), project = "SHOP" };

        h.Permissions.Update(s => s.Tools["delete_wiki_page"] = PermissionMode.Blocked);
        Refused(await h.Call("delete_wiki_page", delete), "blocked", wiki);
        h.Permissions.Update(s => s.Tools.Clear());

        h.SetProject("SHOP", p => p.AllowWrite = false);
        Refused(await h.Call("delete_wiki_page", delete), "write switch off", wiki);
        h.SetProject("SHOP", p => p.AllowWrite = true);

        h.SetConn("SHOP", c => c.PatScope = Acc.Of(Acc.W, wiki: Acc.N));
        Refused(await h.Call("get_wiki_page", new { path = "/A", project = "SHOP" }), "Wiki: no access", wiki);
        h.SetConn("SHOP", c => c.PatScope = null);

        h.Permissions.Update(s => s.Groups[ToolGroup.WikiWrite] = PermissionMode.Allowed);
        Ok(await h.Call("delete_wiki_page", delete));
        Assert.Empty(h.Manager.Requests);
        Assert.Equal(AuditOutcome.Ok, h.Records()[^1].Outcome);
    }
}
