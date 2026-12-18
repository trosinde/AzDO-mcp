using System.Diagnostics;

namespace AzdoMcp.Tests;

/// <summary>Runs alone: the many Git and PowerShell processes would slow down timing-sensitive tests running in parallel.</summary>
[CollectionDefinition(nameof(CommitHookCollection), DisableParallelization = true)]
public sealed class CommitHookCollection;

/// <summary>
/// Change add-commit-msg-hook: the scripts in hooks/ with a real Git. Linux runs the shell installer and hook,
/// Windows the PowerShell installer with both variants (Git for Windows runs the hook with its own sh).
/// </summary>
[Collection(nameof(CommitHookCollection))]
public sealed class CommitHookTests : IDisposable
{
    private static readonly string Hooks = Path.Combine(RepoRoot(), "hooks");
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "azdo-hook-" + Guid.NewGuid().ToString("N"));

    public CommitHookTests()
    {
        Directory.CreateDirectory(_dir);
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "AzdoMcp.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }

    private static (int Code, string Output) Run(string file, string workDir, IDictionary<string, string>? env, params string[] args)
    {
        var psi = new ProcessStartInfo(file)
        {
            WorkingDirectory = workDir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var a in args)
        {
            psi.ArgumentList.Add(a);
        }

        foreach (var (k, v) in env ?? new Dictionary<string, string>())
        {
            psi.Environment[k] = v;
        }

        using var p = Process.Start(psi)!;
        var stdout = p.StandardOutput.ReadToEndAsync();
        var stderr = p.StandardError.ReadToEndAsync();
        p.WaitForExit(60_000);
        return (p.ExitCode, stdout.Result + stderr.Result);
    }

    private string NewRepo(string name)
    {
        var repo = Path.Combine(_dir, name);
        Directory.CreateDirectory(repo);
        Run("git", repo, null, "init", "-q");
        Run("git", repo, null, "config", "user.email", "max.muster@example.com");
        Run("git", repo, null, "config", "user.name", "Max Muster");
        Run("git", repo, null, "config", "commit.gpgsign", "false");
        File.WriteAllText(Path.Combine(repo, "a.txt"), "a");
        Run("git", repo, null, "add", "a.txt");
        return repo;
    }

    /// <summary>Commits a change with the message; true if Git accepted it.</summary>
    private static (bool Ok, string Output) Commit(string repo, string message)
    {
        File.AppendAllText(Path.Combine(repo, "a.txt"), "x");
        Run("git", repo, null, "add", "a.txt");
        var file = Path.Combine(repo, "..", Path.GetFileName(repo) + "-msg.txt");
        File.WriteAllText(file, message.ReplaceLineEndings("\n"));
        var (code, output) = Run("git", repo, null, "commit", "-q", "-F", file);
        return (code == 0, output);
    }

    private static void AssertRules(string repo)
    {
        var missing = Commit(repo, "Fix\n");
        Assert.False(missing.Ok);
        Assert.Contains("AI-Usage: none|assisted|generated' is missing", missing.Output, StringComparison.Ordinal);
        Assert.False(Commit(repo, "Fix\n\nAI-Usage: Assisted\nAI-Tool: Copilot\nAI-Model: auto\n").Ok);
        Assert.False(Commit(repo, "Fix\n\nAI-Usage: assisted\nAI-Tool: Copilot\n").Ok);
        Assert.True(Commit(repo, "Fix\n\nAI-Usage: none\n").Ok);
        Assert.True(Commit(repo, "Fix\n\nAI-Usage: generated\nAI-Tool: Claude Code\nAI-Model: claude-sonnet-4-5\n").Ok);
        Assert.True(Commit(repo, "fixup! Fix\n").Ok);
    }

    private static (int Code, string Output) PowerShellInstall(string workDir, params string[] args) =>
        Run("powershell.exe", workDir, null, ["-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(Hooks, "Install-CommitHook.ps1"), .. args]);

    [Fact]
    public void Shell_installer_and_hook_enforce_the_marking()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Shell installer is tested on Linux; Windows tests the PowerShell installer.");
        var repo = NewRepo("shop");

        var (code, output) = Run("sh", repo, null, Path.Combine(Hooks, "install-commit-hook.sh"));

        Assert.Equal(0, code);
        Assert.Contains("commit-msg hook installed", output, StringComparison.Ordinal);
        AssertRules(repo);
    }

    [Fact]
    public void Shell_installer_keeps_a_foreign_hook_unless_forced()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Linux only.");
        var repo = NewRepo("other");
        var hook = Path.Combine(repo, ".git", "hooks", "commit-msg");
        File.WriteAllText(hook, "#!/bin/sh\nexit 0\n");

        var (skipped, output) = Run("sh", repo, null, Path.Combine(Hooks, "install-commit-hook.sh"));
        Assert.Equal(2, skipped);
        Assert.Contains("different commit-msg hook", output, StringComparison.Ordinal);
        Assert.Equal("#!/bin/sh\nexit 0\n", File.ReadAllText(hook));

        Assert.Equal(0, Run("sh", repo, null, Path.Combine(Hooks, "install-commit-hook.sh"), "--force").Code);
        Assert.True(File.Exists(hook + ".bak"));
        Assert.False(Commit(repo, "Fix\n").Ok);
    }

    [Fact]
    public void Shell_installer_scans_a_folder_and_sets_up_new_clones()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Linux only.");
        NewRepo(Path.Combine("src", "a"));
        NewRepo(Path.Combine("src", "deep", "b"));
        var home = Path.Combine(_dir, "home");
        Directory.CreateDirectory(home);
        var env = new Dictionary<string, string> { ["HOME"] = home, ["XDG_CONFIG_HOME"] = home };

        var scan = Run("sh", _dir, env, Path.Combine(Hooks, "install-commit-hook.sh"), "--scan", Path.Combine(_dir, "src"));
        Assert.Equal(0, scan.Code);
        Assert.True(File.Exists(Path.Combine(_dir, "src", "deep", "b", ".git", "hooks", "commit-msg")));

        Assert.Equal(0, Run("sh", _dir, env, Path.Combine(Hooks, "install-commit-hook.sh"), "--new-clones").Code);
        Run("git", _dir, env, "init", "-q", "fresh");
        Assert.True(File.Exists(Path.Combine(_dir, "fresh", ".git", "hooks", "commit-msg")));
    }

    [Theory]
    [InlineData("Shell")]
    [InlineData("PowerShell")]
    public void PowerShell_installer_and_both_variants_enforce_the_marking(string variant)
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows only (powershell.exe, Git for Windows).");
        var repo = NewRepo("shop-" + variant);

        var (code, output) = PowerShellInstall(repo, "-Variant", variant);

        Assert.True(code == 0, output);
        Assert.True(File.Exists(Path.Combine(repo, ".git", "hooks", "commit-msg")));
        Assert.Equal(variant == "PowerShell", File.Exists(Path.Combine(repo, ".git", "hooks", "commit-msg.ps1")));
        AssertRules(repo);
    }

    [Fact]
    public void PowerShell_installer_scans_and_skips_a_foreign_hook()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows only.");
        NewRepo(Path.Combine("src", "a"));
        var other = NewRepo(Path.Combine("src", "deep", "b"));
        File.WriteAllText(Path.Combine(other, ".git", "hooks", "commit-msg"), "#!/bin/sh\nexit 0\n");

        var (code, output) = PowerShellInstall(_dir, "-Scan", Path.Combine(_dir, "src"));

        Assert.True(code == 0, output);
        Assert.Contains("2 repositories: 1 installed, 0 already had it, 1 skipped, 0 failed.", output, StringComparison.Ordinal);
        Assert.True(File.Exists(Path.Combine(_dir, "src", "a", ".git", "hooks", "commit-msg")));
        Assert.Equal("#!/bin/sh\nexit 0\n", File.ReadAllText(Path.Combine(other, ".git", "hooks", "commit-msg")));

        var forced = PowerShellInstall(other, "-Force");
        Assert.True(forced.Code == 0, forced.Output);
        Assert.True(File.Exists(Path.Combine(other, ".git", "hooks", "commit-msg.bak")));
        Assert.False(Commit(other, "Fix\n").Ok);
    }

    public void Dispose()
    {
        try
        {
            foreach (var f in Directory.EnumerateFiles(_dir, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(f, FileAttributes.Normal); // Git marks objects read-only on Windows
            }

            Directory.Delete(_dir, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }
}
