using AzdoMcp.Core.Ipc;
using AzdoMcp.Manager.Core.Ipc;

namespace AzdoMcp.Tests;

/// <summary>Change add-exit-command: "azdo-mcp.exe exit" and "AzdoMcp.Manager.exe --exit".</summary>
public sealed class ExitCommandTests : IAsyncDisposable
{
    private readonly InMemoryPipeHub _hub = new();
    private readonly ManagerHost _host;
    private readonly List<ManagerChannel> _channels = [];
    private readonly FakeKiller _killer = new();
    private readonly StringWriter _out = new();

    public ExitCommandTests()
    {
        _host = new ManagerHost(_hub) { ShutdownServerTimeout = TimeSpan.FromSeconds(2) };
    }

    private ManagerChannel Server(string client, bool exitsOnRequest = true)
    {
        var c = new ManagerChannel(_hub, retryInterval: TimeSpan.FromHours(1));
        c.SetClientName(client);
        if (exitsOnRequest)
        {
            c.ExitRequested += () => _ = c.DisposeAsync().AsTask();
        }

        c.Start();
        _channels.Add(c);
        return c;
    }

    /// <summary>Like App: the Manager exits (closes its pipe) once asked to shut down.</summary>
    private void ExitManagerOnShutdown(Action<int>? onShutdown = null) =>
        _host.ShutdownRequested += (_, stopped) =>
        {
            onShutdown?.Invoke(stopped);
            _ = _host.DisposeAsync().AsTask();
        };

    [Fact]
    public async Task Not_running_reports_success()
    {
        _hub.Available = false;

        var code = await ExitCommand.RunAsync(false, _hub, _killer, _out, ct: TestContext.Current.CancellationToken);

        Assert.Equal(ExitCommand.Ok, code);
        Assert.Equal("AzDO MCP is not running.", _out.ToString().Trim());
        Assert.Equal(0, _killer.Killed);
    }

    [Fact]
    public async Task Stops_manager_and_server_instances()
    {
        var reported = -1;
        ExitManagerOnShutdown(n => reported = n);
        _host.Start();
        Server("Claude Code");
        Server("OpenCode");
        await Eventually.True(() => _host.Instances.Count == 2);

        var code = await ExitCommand.RunAsync(false, _hub, _killer, _out, ct: TestContext.Current.CancellationToken);

        Assert.Equal(ExitCommand.Ok, code);
        Assert.Equal("AzDO MCP stopped (2 server instances).", _out.ToString().Trim());
        Assert.Equal(2, reported);
        Assert.Empty(_host.Instances);
        Assert.Equal(Environment.ProcessId, _killer.WaitedFor);
    }

    [Fact]
    public async Task The_exit_command_is_not_listed_as_a_server_instance()
    {
        var instancesSeen = new System.Collections.Concurrent.ConcurrentQueue<int>();
        _host.Changed += (_, _) => instancesSeen.Enqueue(_host.Instances.Count);
        ExitManagerOnShutdown();
        _host.Start();

        var code = await ExitCommand.RunAsync(false, _hub, _killer, _out, ct: TestContext.Current.CancellationToken);

        Assert.Equal(ExitCommand.Ok, code);
        Assert.Equal("AzDO MCP stopped (0 server instances).", _out.ToString().Trim());
        Assert.All(instancesSeen, n => Assert.Equal(0, n));
    }

    [Fact]
    public async Task Server_instance_that_does_not_exit_gives_code_4()
    {
        ExitManagerOnShutdown();
        _host.Start();
        Server("Claude Code");
        Server("OpenCode", exitsOnRequest: false);
        await Eventually.True(() => _host.Instances.Count == 2);

        var code = await ExitCommand.RunAsync(false, _hub, _killer, _out, ct: TestContext.Current.CancellationToken);

        Assert.Equal(ExitCommand.ServersRemaining, code);
        Assert.Equal("1 server instances did not exit.", _out.ToString().Trim());
        Assert.Equal(0, _killer.Killed);
    }

    [Fact]
    public async Task Manager_that_does_not_answer_gives_code_5_and_kills_nothing()
    {
        var silent = new SilentManager();

        var code = await ExitCommand.RunAsync(false, silent, _killer, _out, responseTimeout: TimeSpan.FromMilliseconds(300), ct: TestContext.Current.CancellationToken);

        Assert.Equal(ExitCommand.NoResponse, code);
        Assert.Equal("AzDO MCP Manager did not respond.", _out.ToString().Trim());
        Assert.Equal(0, _killer.Killed);
    }

    [Fact]
    public async Task Manager_process_that_does_not_end_gives_code_5()
    {
        ExitManagerOnShutdown();
        _host.Start();
        _killer.ProcessExits = false;

        var code = await ExitCommand.RunAsync(false, _hub, _killer, _out, ct: TestContext.Current.CancellationToken);

        Assert.Equal(ExitCommand.NoResponse, code);
    }

    [Fact]
    public async Task Force_kills_after_no_response()
    {
        var silent = new SilentManager();
        _killer.Remaining = 3;

        var code = await ExitCommand.RunAsync(true, silent, _killer, _out, responseTimeout: TimeSpan.FromMilliseconds(300), ct: TestContext.Current.CancellationToken);

        Assert.Equal(ExitCommand.Ok, code);
        Assert.Equal(3, _killer.Killed);
        Assert.Contains("Ended 3 processes.", _out.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Force_keeps_the_code_when_processes_survive()
    {
        var silent = new SilentManager();
        _killer.Remaining = 1;
        _killer.Unkillable = true;

        var code = await ExitCommand.RunAsync(true, silent, _killer, _out, responseTimeout: TimeSpan.FromMilliseconds(300), ct: TestContext.Current.CancellationToken);

        Assert.Equal(ExitCommand.NoResponse, code);
    }

    [Fact]
    public async Task Force_does_nothing_when_the_manager_exits_normally()
    {
        ExitManagerOnShutdown();
        _host.Start();
        _killer.Remaining = 1;

        var code = await ExitCommand.RunAsync(true, _hub, _killer, _out, ct: TestContext.Current.CancellationToken);

        Assert.Equal(ExitCommand.Ok, code);
        Assert.Equal(0, _killer.Killed);
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var c in _channels)
        {
            await c.DisposeAsync();
        }

        await _host.DisposeAsync();
    }

    private sealed class FakeKiller : IProcessKiller
    {
        public int Remaining { get; set; }

        public bool Unkillable { get; set; }

        public bool ProcessExits { get; set; } = true;

        public int Killed { get; private set; }

        public int? WaitedFor { get; private set; }

        public int KillRemaining()
        {
            if (Unkillable)
            {
                return 0;
            }

            Killed = Remaining;
            Remaining = 0;
            return Killed;
        }

        public bool AnyRemaining() => Remaining > 0;

        public bool WaitForExit(int processId, TimeSpan timeout)
        {
            WaitedFor = processId;
            return ProcessExits;
        }
    }

    /// <summary>A Manager that accepts the connection but never answers.</summary>
    private sealed class SilentManager : IPipeClientTransport
    {
        public Task<Stream?> ConnectAsync(TimeSpan timeout, CancellationToken ct)
        {
            var toManager = new System.IO.Pipelines.Pipe();
            var fromManager = new System.IO.Pipelines.Pipe();
            return Task.FromResult<Stream?>(new DuplexStream(fromManager.Reader.AsStream(), toManager.Writer.AsStream()));
        }
    }
}
