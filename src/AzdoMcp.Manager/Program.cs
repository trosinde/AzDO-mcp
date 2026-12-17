using System.Runtime.InteropServices;
using AzdoMcp.Core.Ipc;
using AzdoMcp.Manager.Core.Services;
using AzdoMcp.Manager.Platform;
using Velopack;

namespace AzdoMcp.Manager;

public static class Program
{
    private const int AttachParentProcess = -1;

    /// <summary>
    /// Velopack must run first: during install/update/uninstall it calls the exe with special
    /// arguments, runs the hook and exits before any window appears.
    /// </summary>
    [STAThread]
    public static void Main(string[] args)
    {
        VelopackApp.Build()
            .OnAfterInstallFastCallback(_ => Autostart().Enable())
            .OnBeforeUninstallFastCallback(_ => Autostart().Disable())
            .SetArgs(args)
            .Run();

        // --exit: stop a running Manager and its server instances, then end without any window (change add-exit-command).
        if (args.Contains("--exit"))
        {
            Environment.Exit(RunExit(args.Contains("--force")));
        }

        var app = new App();
        app.InitializeComponent();
        app.Run();
    }

    private static int RunExit(bool force)
    {
        // A GUI program has no console; write to the one of the calling shell if there is one.
        using var output = AttachConsole(AttachParentProcess)
            ? new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true }
            : StreamWriter.Null;

        return ExitCommand.RunAsync(force, new NamedPipeClientTransport(PipeNames.ForCurrentUser()), ProgramFolderProcesses.ForCurrentProgram(), output)
            .GetAwaiter().GetResult();
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AttachConsole(int processId);

    private static AutostartService Autostart() =>
        new(new WindowsRunKey(), Path.Combine(AppContext.BaseDirectory, "AzdoMcp.Manager.exe"));
}
