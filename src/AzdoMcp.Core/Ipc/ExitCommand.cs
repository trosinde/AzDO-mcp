using System.Diagnostics;

namespace AzdoMcp.Core.Ipc;

/// <summary>Ends leftover processes for <c>--force</c>; a fake in tests.</summary>
public interface IProcessKiller
{
    /// <summary>Kills the remaining Manager and server processes; returns how many were ended.</summary>
    int KillRemaining();

    /// <summary>True while a Manager or server process from the program folder is still running.</summary>
    bool AnyRemaining();

    /// <summary>Waits until the process has exited; true if it did (or does not exist).</summary>
    bool WaitForExit(int processId, TimeSpan timeout);
}

/// <summary>
/// <c>azdo-mcp.exe exit [--force]</c> and <c>AzdoMcp.Manager.exe --exit [--force]</c>: asks a running Manager
/// over its pipe to stop all server instances and exit (design D3 of change add-exit-command).
/// </summary>
public static class ExitCommand
{
    public const int Ok = 0;
    public const int ServersRemaining = 4;
    public const int NoResponse = 5;

    public static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(2);
    public static readonly TimeSpan ResponseTimeout = TimeSpan.FromSeconds(10);

    public static async Task<int> RunAsync(bool force, IPipeClientTransport transport, IProcessKiller processes, TextWriter output,
        TimeSpan? responseTimeout = null, CancellationToken ct = default)
    {
        var code = await AskManagerAsync(transport, processes, output, responseTimeout ?? ResponseTimeout, ct).ConfigureAwait(false);
        if (code == Ok || !force)
        {
            return code;
        }

        var ended = processes.KillRemaining();
        await output.WriteLineAsync($"Ended {ended} processes.").ConfigureAwait(false);
        return processes.AnyRemaining() ? code : Ok;
    }

    private static async Task<int> AskManagerAsync(IPipeClientTransport transport, IProcessKiller processes, TextWriter output, TimeSpan timeout, CancellationToken ct)
    {
        var stream = await transport.ConnectAsync(ConnectTimeout, ct).ConfigureAwait(false);
        if (stream is null)
        {
            await output.WriteLineAsync("AzDO MCP is not running.").ConfigureAwait(false);
            return Ok;
        }

        var started = Stopwatch.StartNew();
        IpcMessage? result = null;
        await using (stream.ConfigureAwait(false))
        {
            using var wait = CancellationTokenSource.CreateLinkedTokenSource(ct);
            wait.CancelAfter(timeout);
            try
            {
                await new IpcWriter(stream).SendAsync(new IpcMessage { Type = MessageTypes.Shutdown }, wait.Token).ConfigureAwait(false);
                while (result is null)
                {
                    var msg = await IpcFraming.ReadAsync(stream, wait.Token).ConfigureAwait(false);
                    if (msg is null)
                    {
                        break;
                    }

                    if (msg.Type == MessageTypes.ShutdownResult)
                    {
                        result = msg;
                    }
                }

                // The Manager closes the pipe when it exits; drain until then.
                var open = result is not null;
                while (open)
                {
                    open = await IpcFraming.ReadAsync(stream, wait.Token).ConfigureAwait(false) is not null;
                }
            }
            catch (Exception ex) when (ex is OperationCanceledException or IOException or InvalidDataException or System.Text.Json.JsonException)
            {
                if (ct.IsCancellationRequested)
                {
                    throw;
                }
            }
        }

        var left = timeout - started.Elapsed;
        if (result is null || !processes.WaitForExit(result.ProcessId ?? 0, left > TimeSpan.Zero ? left : TimeSpan.Zero))
        {
            await output.WriteLineAsync("AzDO MCP Manager did not respond.").ConfigureAwait(false);
            return NoResponse;
        }

        if (result.Remaining is > 0)
        {
            await output.WriteLineAsync($"{result.Remaining} server instances did not exit.").ConfigureAwait(false);
            return ServersRemaining;
        }

        await output.WriteLineAsync($"AzDO MCP stopped ({result.Stopped ?? 0} server instances).").ConfigureAwait(false);
        return Ok;
    }
}

/// <summary>
/// Real processes: <c>AzdoMcp.Manager.exe</c> and <c>azdo-mcp.exe</c> from the folder of the calling program,
/// never the calling process itself. Processes that cannot be opened (other users) are skipped.
/// </summary>
public sealed class ProgramFolderProcesses(string folder) : IProcessKiller
{
    private static readonly string[] Names = ["AzdoMcp.Manager", "azdo-mcp"];

    public static ProgramFolderProcesses ForCurrentProgram() => new(AppContext.BaseDirectory);

    public int KillRemaining()
    {
        var ended = 0;
        foreach (var p in Find())
        {
            using (p)
            {
                try
                {
                    p.Kill();
                    if (p.WaitForExit(TimeSpan.FromSeconds(5)))
                    {
                        ended++;
                    }
                }
                catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException)
                {
                }
            }
        }

        return ended;
    }

    public bool AnyRemaining()
    {
        var found = Find();
        found.ForEach(p => p.Dispose());
        return found.Count > 0;
    }

    public bool WaitForExit(int processId, TimeSpan timeout)
    {
        try
        {
            using var p = Process.GetProcessById(processId);
            return p.WaitForExit(timeout);
        }
        catch (ArgumentException)
        {
            return true; // already gone
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }

    private List<Process> Find()
    {
        var dir = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar);
        var own = Environment.ProcessId;
        var result = new List<Process>();
        foreach (var name in Names)
        {
            foreach (var p in Process.GetProcessesByName(name))
            {
                if (p.Id != own && InFolder(p, dir))
                {
                    result.Add(p);
                }
                else
                {
                    p.Dispose();
                }
            }
        }

        return result;
    }

    private static bool InFolder(Process p, string dir)
    {
        try
        {
            var file = p.MainModule?.FileName;
            return file is not null && string.Equals(Path.GetDirectoryName(file), dir, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or NotSupportedException)
        {
            return false;
        }
    }
}
