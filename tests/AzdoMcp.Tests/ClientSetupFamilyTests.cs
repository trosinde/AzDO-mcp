using System.Text.Json.Nodes;
using AzdoMcp.Manager.Core.Clients;
using AzdoMcp.Manager.Core.Services;
using AzdoMcp.Manager.Core.ViewModels;

namespace AzdoMcp.Tests;

/// <summary>Change unify-client-setup: Copilot CLI, OpenCode 1.x/2.x and WSL, tool cards with CLI | Desktop toggle.</summary>
public class ClientSetupFamilyTests
{
    private static ClientSetupService Setup(TempDir dir) => new(new ManagerEnvironment
    {
        LocalAppData = Path.Combine(dir.Path, "Local"),
        AppData = Path.Combine(dir.Path, "Roaming"),
        UserProfile = dir.Path,
        AppDirectory = Path.Combine(dir.Path, "Local", "AzdoMcp", "current"),
    });

    [Fact]
    public void Copilot_cli_entry_is_written_and_detected()
    {
        using var dir = new TempDir();
        var s = Setup(dir);
        Assert.Equal(Path.Combine(dir.Path, ".copilot", "mcp-config.json"), s.CopilotCliConfig);
        Assert.False(s.Detect(ClientKind.CopilotCli).IsConfigured);

        Directory.CreateDirectory(Path.GetDirectoryName(s.CopilotCliConfig)!);
        File.WriteAllText(s.CopilotCliConfig, """{ "mcpServers": { "other": { "type": "local", "command": "other.exe" } } }""");
        var r = s.WriteCopilotCli();

        var json = JsonNode.Parse(File.ReadAllText(s.CopilotCliConfig))!;
        var entry = json["mcpServers"]!["azure-devops"]!;
        Assert.Equal("local", entry["type"]!.GetValue<string>());
        Assert.Equal(s.ExePath, entry["command"]!.GetValue<string>());
        Assert.Equal("--stdio", entry["args"]![0]!.GetValue<string>());
        Assert.Equal("*", entry["tools"]![0]!.GetValue<string>());
        Assert.Equal("other.exe", json["mcpServers"]!["other"]!["command"]!.GetValue<string>());
        Assert.NotNull(r.BackupPath);
        Assert.True(s.Detect(ClientKind.CopilotCli).IsConfigured);
        Assert.DoesNotContain("http", File.ReadAllText(s.CopilotCliConfig), StringComparison.Ordinal);
    }

    [Fact]
    public void Copilot_cli_command_and_cli_detection()
    {
        using var dir = new TempDir();
        var s = Setup(dir);
        Assert.Equal($"copilot mcp add azure-devops -- \"{s.ExePath}\" --stdio", s.CopilotCliCommand);
        Assert.Null(ClientSetupService.FindCopilotCli(dir.Path));
        File.WriteAllText(Path.Combine(dir.Path, "copilot.cmd"), "");
        Assert.Equal(Path.Combine(dir.Path, "copilot.cmd"), ClientSetupService.FindCopilotCli(dir.Path));
    }

    [Fact]
    public void Opencode_new_file_gets_format_1x()
    {
        using var dir = new TempDir();
        var s = Setup(dir);
        Assert.Equal(OpenCodeFormat.V1, s.DetectOpenCodeFormat());
        s.WriteOpenCode();
        var json = JsoncEditor.Parse(File.ReadAllText(s.OpenCodeConfig))!;
        Assert.NotNull(json["mcp"]!["azure-devops"]);
        Assert.Null(json["mcp"]!["servers"]);
        var state = s.Detect(ClientKind.OpenCode);
        Assert.True(state.IsConfigured);
        Assert.Equal("format 1.x", state.Detail);
    }

    [Fact]
    public void Opencode_2x_file_gets_entry_under_servers_and_keeps_others()
    {
        using var dir = new TempDir();
        var s = Setup(dir);
        Directory.CreateDirectory(Path.GetDirectoryName(s.OpenCodeConfig)!);
        File.WriteAllText(s.OpenCodeConfig, """
            {
              // comment stays
              "mcp": {
                "servers": {
                  "other": { "type": "local", "command": ["other"] }
                }
              }
            }
            """);
        Assert.Equal(OpenCodeFormat.V2, s.DetectOpenCodeFormat());

        s.WriteOpenCode();
        var text = File.ReadAllText(s.OpenCodeConfig);
        Assert.Contains("// comment stays", text, StringComparison.Ordinal);
        var json = JsoncEditor.Parse(text)!;
        Assert.Equal(s.ExePath, json["mcp"]!["servers"]!["azure-devops"]!["command"]![0]!.GetValue<string>());
        Assert.NotNull(json["mcp"]!["servers"]!["other"]);
        Assert.Null(json["mcp"]!["azure-devops"]);
        var state = s.Detect(ClientKind.OpenCode);
        Assert.True(state.IsConfigured);
        Assert.Null(state.Warning);
        Assert.Equal("format 2.x", state.Detail);
    }

    [Fact]
    public void Wsl_path_conversion()
    {
        Assert.Equal("/mnt/c/Users/max.muster/AppData/Local/AzdoMcp/current/azdo-mcp.exe",
            ClientSetupService.ToWslPath(@"C:\Users\max.muster\AppData\Local\AzdoMcp\current\azdo-mcp.exe"));
        Assert.Equal("/mnt/d/tools/azdo-mcp.exe", ClientSetupService.ToWslPath(@"D:\tools\azdo-mcp.exe"));
        Assert.Equal("relative/azdo-mcp.exe", ClientSetupService.ToWslPath(@"relative\azdo-mcp.exe"));
    }

    [Fact]
    public void Wsl_entry_uses_mnt_path()
    {
        using var dir = new TempDir();
        var s = Setup(dir);
        var entry = s.OpenCodeWslEntry();
        Assert.Equal(s.OpenCodeWslExePath, entry["command"]![0]!.GetValue<string>());
        Assert.Equal("--stdio", entry["command"]![1]!.GetValue<string>());
        Assert.True(entry["enabled"]!.GetValue<bool>());
    }

    [Fact]
    public async Task Page_has_three_tools_with_cli_first()
    {
        await using var m = new ManagerHarness();
        var vm = new ClientsViewModel(m.Ctx);
        Assert.Equal(
            [("Claude Code", "Claude Desktop"), ("Copilot CLI", "VS Code"), ("OpenCode", "OpenCode Desktop")],
            vm.Tools.Select(t => (t.Cli.Name, t.Desktop.Name)));
        Assert.All(vm.Tools, t => Assert.Same(t.Cli, t.Active));
        Assert.All(vm.Tools, t => Assert.Equal(("CLI", "Desktop"), (t.Cli.Badge, t.Desktop.Badge)));

        var claude = vm.Tools[0];
        claude.ShowDesktopCommand.Execute(null);
        Assert.True(claude.IsDesktop);
        Assert.Same(claude.Desktop, claude.Active);
        claude.ShowCliCommand.Execute(null);
        Assert.Same(claude.Cli, claude.Active);
    }

    [Fact]
    public async Task Page_prompt_is_folded_and_copy_works_folded()
    {
        await using var m = new ManagerHarness();
        var vm = new ClientsViewModel(m.Ctx);
        var copilot = vm.Tools[1].Cli;
        Assert.False(copilot.IsPromptOpen);
        Assert.Equal("Show prompt", copilot.PromptToggleText);

        copilot.CopyPromptCommand!.Execute(null);
        Assert.Equal(m.Ctx.Clients.Prompt(ClientKind.CopilotCli), m.Dialogs.Clipboard);

        copilot.TogglePromptCommand.Execute(null);
        Assert.True(copilot.IsPromptOpen);
        Assert.Equal("Hide prompt", copilot.PromptToggleText);
    }

    [Fact]
    public async Task Page_opencode_wsl_switch()
    {
        await using var m = new ManagerHarness();
        var vm = new ClientsViewModel(m.Ctx);
        var openCode = vm.Tools[2].Cli;
        Assert.True(openCode.HasPlatformSwitch);
        Assert.True(openCode.IsWindows);
        Assert.Contains(m.Ctx.Clients.ExePath.Replace("\\", "\\\\", StringComparison.Ordinal), openCode.Snippet, StringComparison.Ordinal);

        openCode.ShowWslCommand!.Execute(null);
        Assert.True(openCode.IsWsl);
        Assert.Contains(m.Ctx.Clients.OpenCodeWslExePath, openCode.Snippet, StringComparison.Ordinal);
        Assert.Equal(m.Ctx.Clients.OpenCodeWslPrompt(), openCode.Prompt);
        Assert.Equal(["Copy JSON"], openCode.Actions.Select(a => a.Text));
        Assert.Equal("copy to set up", openCode.Status.Text);

        openCode.CopyPromptCommand!.Execute(null);
        Assert.Equal(m.Ctx.Clients.OpenCodeWslPrompt(), m.Dialogs.Clipboard);

        openCode.ShowWindowsCommand!.Execute(null);
        Assert.Equal("not set up", openCode.Status.Text);
    }

    [Fact]
    public async Task Page_opencode_desktop_has_no_prompt_and_mirrors_status()
    {
        await using var m = new ManagerHarness();
        var vm = new ClientsViewModel(m.Ctx);
        var desktop = vm.Tools[2].Desktop;
        Assert.True(desktop.IsInfoOnly);
        Assert.False(desktop.HasPrompt);
        Assert.Null(desktop.Snippet);
        Assert.Equal(ClientsViewModel.OpenCodeDesktopText, desktop.Location);
        Assert.DoesNotContain(desktop, vm.Cards);
        Assert.Equal(("uses OpenCode config", "n"), (desktop.Status.Text, desktop.Status.Tone));

        m.Ctx.Clients.WriteOpenCode();
        vm.Refresh();
        Assert.Equal(("uses OpenCode config", "g"), (desktop.Status.Text, desktop.Status.Tone));
    }
}
