using System.Windows.Threading;
using AzdoMcp.Core;
using AzdoMcp.Core.Audit;
using AzdoMcp.Core.Azdo;
using AzdoMcp.Core.Connections;
using AzdoMcp.Core.Discovery;
using AzdoMcp.Core.Ipc;
using AzdoMcp.Core.Permissions;
using AzdoMcp.Manager.Core.Clients;
using AzdoMcp.Manager.Core.Ipc;
using AzdoMcp.Manager.Core.Services;
using AzdoMcp.Manager.Core.ViewModels;
using AzdoMcp.Manager.Platform;
using AzdoMcp.Tests;

namespace AzdoMcp.Screenshots;

/// <summary>
/// A complete Manager on a temporary profile, with placeholder data only: collection azdo.example.local,
/// projects SHOP, OPS, Musterlab, user "Max Muster". Azure DevOps is the in-memory <see cref="FakeAzdo"/>;
/// two simulated MCP servers connect over a private named pipe and one of them waits for an approval.
/// </summary>
public sealed class Fixture : IAsyncDisposable
{
    private const string Collection = "https://azdo.example.local/DefaultCollection";
    private const string Pat = "screenshotpat0123456789abcdefghijklmnopqrstuvwxyz";

    private readonly string _dir;
    private readonly List<ManagerChannel> _servers = [];
    private readonly CancellationTokenSource _stop = new();

    private Fixture(string dir, ManagerContext context, string serverConnectionId)
    {
        _dir = dir;
        Context = context;
        ServerConnectionId = serverConnectionId;
    }

    public ManagerContext Context { get; }

    /// <summary>The temporary user profile; shown as <see cref="DisplayProfile"/> in the pictures.</summary>
    public string Profile => Path.Combine(_dir, "profile");

    /// <summary>Placeholder user folder that replaces the temporary profile path in rendered texts.</summary>
    public const string DisplayProfile = @"C:\Users\max.muster";

    /// <summary>The on-prem connection "tfs" (SHOP, OPS, Musterlab).</summary>
    public string ServerConnectionId { get; }

    public static async Task<Fixture> CreateAsync(Dispatcher dispatcher)
    {
        var dir = Path.Combine(Path.GetTempPath(), "azdomcp-screenshots", Guid.NewGuid().ToString("N"));
        var profile = Path.Combine(dir, "profile");
        Directory.CreateDirectory(profile);
        var paths = new AppPaths(Path.Combine(dir, "data"));
        paths.EnsureCreated();

        var env = new ManagerEnvironment
        {
            LocalAppData = Path.Combine(profile, "AppData", "Local"),
            AppData = Path.Combine(profile, "AppData", "Roaming"),
            UserProfile = profile,
            AppDirectory = Path.Combine(profile, "AppData", "Local", "AzdoMcp", "current"),
            Version = "2.5.0",
        };
        Directory.CreateDirectory(env.AppDirectory);

        // Azure DevOps as seen by the PAT: OPS lost write access, Lab is new, Archive is gone.
        var azdo = new FakeAzdo { PageSize = 10 };
        azdo.Projects.Clear();
        azdo.Projects.AddRange(
        [
            new("id-shop", "SHOP", true, true, true, true, true),
            new("id-ops", "OPS", true, false, true, false, true),
            new("id-musterlab", "Musterlab", true, true, true, true, true),
            new("id-lab", "Lab", true, false, true, false, false),
        ]);

        var store = new ConnectionStore(paths, new PlainProtector());
        var today = DateOnly.FromDateTime(DateTime.Today);
        var all = AreaRights.All(Check.Yes, Check.Yes);
        var readOnly = AreaRights.All(Check.Yes, Check.NotTestable);
        readOnly[AccessArea.WorkItems] = new AreaAccess(Check.Yes, Check.Yes);
        var server = store.Save(new Connection
        {
            Name = "tfs",
            ServerType = ServerType.Server,
            CollectionUrl = Collection,
            PatExpires = today.AddDays(120),
            ReminderDays = 14,
            PatScope = all,
            LastTested = DateTimeOffset.Now.AddHours(-2),
            LastDiscovery = DateTimeOffset.Now.AddDays(-12),
            Projects =
            [
                new ProjectEntry { AzdoId = "id-shop", Name = "SHOP", Alias = "SHOP", IsDefault = true, AllowWrite = true, ProjectRights = all },
                new ProjectEntry { AzdoId = "id-ops", Name = "OPS", Alias = "OPS", AllowWrite = true, ProjectRights = readOnly },
                new ProjectEntry { AzdoId = "id-musterlab", Name = "Musterlab", Alias = "MUSTERLAB", AllowWrite = false, ProjectRights = all },
                new ProjectEntry { AzdoId = "id-archive", Name = "Archive", Alias = "ARCHIVE", AllowWrite = false, ProjectRights = readOnly },
            ],
        }, Pat);
        store.Save(new Connection
        {
            Name = "services",
            ServerType = ServerType.Services,
            CollectionUrl = "https://dev.azure.com/example-org",
            PatExpires = today.AddDays(5),
            ReminderDays = 7,
            PatScope = readOnly,
            LastTested = DateTimeOffset.Now.AddDays(-1),
            Projects = [new ProjectEntry { AzdoId = "id-web", Name = "Web", Alias = "WEB", AllowWrite = false, ProjectRights = readOnly }],
        }, Pat);

        var permissions = new PermissionStore(paths);
        var settings = new PermissionSettings();
        settings.Groups[ToolGroup.WorkItemsWrite] = PermissionMode.Ask;
        settings.ForConnection(server.Id).Tools["update_work_item"] = PermissionMode.Allowed;
        settings.Tools["add_work_item_attachment"] = PermissionMode.Blocked;
        permissions.Save(settings);

        var audit = new AuditLog(paths);
        SeedLog(audit);

        var host = new ManagerHost(new NamedPipeServerTransport(PipeNames.ForCurrentUser()));
        host.Start();

        var clients = new ClientSetupService(env);
        clients.WriteEntry(clients.ClaudeCodeConfig, ["mcpServers", ClientSetupService.ServerName], clients.ClaudeDesktopEntry());
        clients.WriteOpenCode();

        var context = new ManagerContext
        {
            Paths = paths,
            Connections = store,
            Permissions = permissions,
            Audit = audit,
            Host = host,
            Tester = new ConnectionTester(new AzdoClientFactory(azdo)),
            Discovery = new ProjectDiscovery(new AzdoClientFactory(azdo)),
            Clients = clients,
            Autostart = new AutostartService(new MemoryRunKey(), env.ManagerExePath),
            Reminders = new ReminderScheduler(paths),
            Environment = env,
            Dialogs = new SilentDialogs(),
            Dispatcher = new WpfDispatcher(dispatcher),
            UpdateStatus = "Updates: up to date",
            LegacyCandidates = [],
        };

        var fixture = new Fixture(dir, context, server.Id);
        await fixture.ConnectServersAsync(host);
        return fixture;
    }

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        foreach (var s in _servers)
        {
            await s.DisposeAsync();
        }

        await Context.Host.DisposeAsync();
        try
        {
            Directory.Delete(_dir, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    private static void SeedLog(AuditLog audit)
    {
        var now = DateTimeOffset.Now;
        var calls = new (int MinutesAgo, string Client, string Tool, string Conn, AuditOutcome Outcome, string Result, bool Write, int? Wi, long Ms)[]
        {
            (2, "Claude Code", "get_work_item", "SHOP", AuditOutcome.Ok, "OK", false, 48211, 310),
            (3, "Claude Code", "search_work_items", "SHOP", AuditOutcome.Ok, "OK", false, null, 820),
            (7, "OpenCode", "get_pull_requests", "OPS", AuditOutcome.Ok, "OK", false, null, 1240),
            (9, "Claude Code", "update_work_item", "SHOP", AuditOutcome.Ok, "OK", true, 48190, 450),
            (14, "OpenCode", "analyze_test_results", "OPS", AuditOutcome.Ok, "OK", false, null, 2310),
            (21, "Claude Code", "get_test_runs", "WEB", AuditOutcome.Error, "403 scope missing", false, null, 180),
            (26, "Claude Code", "add_work_item_comment", "SHOP", AuditOutcome.Denied, "denied", true, 48177, 0),
            (33, "OpenCode", "get_builds", "OPS", AuditOutcome.Ok, "OK", false, null, 960),
            (41, "Claude Code", "trace_links", "SHOP", AuditOutcome.Ok, "OK", false, 48100, 1730),
            (55, "Claude Code", "create_work_item", "MUSTERLAB", AuditOutcome.Blocked, "Blocked for MUSTERLAB (write switch off)", true, null, 0),
            (68, "OpenCode", "list_projects", "tfs", AuditOutcome.Ok, "OK", false, null, 40),
            (90, "Claude Code", "get_branches", "SHOP", AuditOutcome.Ok, "OK", false, null, 1110),
        };
        foreach (var c in calls)
        {
            audit.Append(new AuditRecord
            {
                Time = now.AddMinutes(-c.MinutesAgo),
                Client = c.Client,
                Tool = c.Tool,
                Connection = c.Conn,
                Outcome = c.Outcome,
                Result = c.Result,
                IsWrite = c.Write,
                WorkItemId = c.Wi,
                DurationMs = c.Ms,
            });
        }
    }

    private async Task ConnectServersAsync(ManagerHost host)
    {
        foreach (var name in new[] { "claude-code", "opencode" })
        {
            var channel = new ManagerChannel(new NamedPipeClientTransport(PipeNames.ForCurrentUser()), version: "2.5.0");
            channel.SetClientName(name);
            channel.Start();
            _servers.Add(channel);
        }

        for (var i = 0; i < 100 && host.Instances.Count < _servers.Count; i++)
        {
            await Task.Delay(100);
        }

        foreach (var s in _servers)
        {
            s.NotifyCall();
        }

        // Left open on purpose: the log page and the approval window show it.
        _ = _servers[0].RequestApprovalAsync(new ApprovalRequest
        {
            Client = "Claude Code",
            Tool = "update_work_item",
            Connection = "SHOP",
            WorkItemId = 48211,
            Title = "Claude Code wants to change #48211 in SHOP",
            Summary = "update_work_item: Status Active → Resolved, Priority 2 → 1",
            CreatedAt = DateTimeOffset.Now,
            ExpiresAt = DateTimeOffset.Now.AddMinutes(2),
            ProcessId = Environment.ProcessId,
        }, _stop.Token);

        for (var i = 0; i < 100 && host.PendingApprovals.Count == 0; i++)
        {
            await Task.Delay(100);
        }
    }

    /// <summary>Placeholder PATs only; nothing secret to protect.</summary>
    private sealed class PlainProtector : ISecretProtector
    {
        public byte[] Protect(byte[] plain) => plain;

        public byte[] Unprotect(byte[] blob) => blob;
    }

    private sealed class MemoryRunKey : IRunKey
    {
        private readonly Dictionary<string, string> _values = new() { ["AzdoMcp"] = "x" };

        public string? Get(string name) => _values.GetValueOrDefault(name);

        public void Set(string name, string value) => _values[name] = value;

        public void Delete(string name) => _values.Remove(name);
    }

    private sealed class SilentDialogs : IDialogs
    {
        public bool Confirm(string title, string message) => false;

        public bool? AskSaveChanges(string message) => null;

        public void Info(string title, string message) => Console.WriteLine($"[info] {title}: {message}");

        public void Error(string title, string message) => Console.Error.WriteLine($"[error] {title}: {message}");

        public string? SaveFile(string title, string defaultName, string filter) => null;

        public string? OpenFile(string title, string filter) => null;

        public string? PickFolder(string title) => null;

        public void OpenUrl(string url)
        {
        }

        public void OpenFolder(string path)
        {
        }

        public void CopyText(string text)
        {
        }
    }
}
