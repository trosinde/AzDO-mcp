using AzdoMcp.Core.Connections;
using AzdoMcp.Manager.Core.Services;
using AzdoMcp.Manager.Core.Clients;
using AzdoMcp.Manager.Core.ViewModels;

namespace AzdoMcp.Tests;

public class ClientPromptTests
{
    private static ClientSetupService Setup(TempDir dir) => new(new ManagerEnvironment
    {
        LocalAppData = Path.Combine(dir.Path, "Local"),
        AppData = Path.Combine(dir.Path, "Roaming"),
        UserProfile = dir.Path,
        AppDirectory = Path.Combine(dir.Path, "Local", "AzdoMcp", "current"),
    });

    private static readonly ClientKind[] All = [ClientKind.ClaudeCode, ClientKind.ClaudeDesktop, ClientKind.CopilotCli, ClientKind.VsCode, ClientKind.OpenCode];

    [Fact]
    public void Claude_code_prompt_runs_add_and_checks_list()
    {
        using var dir = new TempDir();
        var s = Setup(dir);
        var p = s.Prompt(ClientKind.ClaudeCode);
        Assert.Contains(s.ClaudeCodeCommand, p);
        Assert.Contains("claude mcp list", p);
        Assert.Equal("Paste into Claude Code", ClientSetupService.PromptTarget(ClientKind.ClaudeCode));
    }

    [Fact]
    public void Opencode_prompt_checks_version_and_keeps_both_formats()
    {
        using var dir = new TempDir();
        var s = Setup(dir);
        var p = s.Prompt(ClientKind.OpenCode);
        Assert.StartsWith("First run opencode --version.", p, StringComparison.Ordinal);
        Assert.Contains(s.OpenCodeConfig, p);
        Assert.Contains("\"azure-devops\": " + s.OpenCodeEntry().ToJsonString(), p);
        Assert.Contains("\"type\":\"local\"", p);
        Assert.Contains("with OpenCode 2.x under “mcp” → “servers”", p);
        Assert.Contains("Do not move other servers between the two levels.", p);
        Assert.DoesNotContain("move its entries up", p);
        Assert.Contains("backup copy", p);
    }

    [Fact]
    public void Opencode_wsl_prompt_uses_mnt_path()
    {
        using var dir = new TempDir();
        var s = Setup(dir);
        var p = s.OpenCodeWslPrompt();
        Assert.Contains("~/.config/opencode/opencode.json in WSL", p);
        Assert.Contains(s.OpenCodeWslExePath, p);
        Assert.Contains("opencode --version", p);
    }

    [Fact]
    public void Copilot_cli_prompt_runs_add_and_checks_list()
    {
        using var dir = new TempDir();
        var s = Setup(dir);
        var p = s.Prompt(ClientKind.CopilotCli);
        Assert.Contains(s.CopilotCliCommand, p);
        Assert.Contains("~/.copilot/mcp-config.json", p);
        Assert.Contains("copilot mcp list", p);
        Assert.Contains("tokens", p);
        Assert.Equal("Paste into Copilot CLI", ClientSetupService.PromptTarget(ClientKind.CopilotCli));
        Assert.Equal("Paste into Copilot Chat in agent mode", ClientSetupService.PromptTarget(ClientKind.VsCode));
    }

    [Fact]
    public void Desktop_prompt_is_for_an_assistant_with_file_access()
    {
        using var dir = new TempDir();
        var s = Setup(dir);
        Assert.Equal("for an assistant with file access (e.g. Claude Code)", ClientSetupService.PromptTarget(ClientKind.ClaudeDesktop));
        var p = s.Prompt(ClientKind.ClaudeDesktop);
        Assert.Contains("claude_desktop_config.json", p);
        Assert.Contains("“mcpServers”", p);
    }

    [Fact]
    public void Vscode_prompt_uses_user_mcp_json()
    {
        using var dir = new TempDir();
        var s = Setup(dir);
        var p = s.Prompt(ClientKind.VsCode);
        Assert.Contains(s.VsCodeUserConfig, p);
        Assert.Contains("\"type\":\"stdio\"", p);
    }

    [Fact]
    public async Task Prompts_contain_no_secrets_urls_or_project_names()
    {
        await using var m = new ManagerHarness();
        m.H.Store.Save(new Connection
        {
            Name = "tfs",
            CollectionUrl = Fake.Collection,
            Projects = [new ProjectEntry { Name = "Demo Project One", Alias = "SHOP", IsDefault = true }],
        }, Fake.Pat);
        var vm = new ClientsViewModel(m.Ctx);
        foreach (var prompt in vm.Cards.Select(c => c.Prompt).Append(m.Ctx.Clients.OpenCodeWslPrompt()))
        {
            Assert.DoesNotContain(Fake.Pat, prompt);
            Assert.DoesNotContain("azdo.example.local", prompt);
            Assert.DoesNotContain("Demo Project One", prompt);
            Assert.Contains("tokens", prompt);
        }
    }

    [Fact]
    public async Task Test_question_with_and_without_projects()
    {
        await using (var empty = new ManagerHarness())
        {
            Assert.Equal("Test question after the restart: “Which Azure DevOps projects do you know?”", new ClientsViewModel(empty.Ctx).Cards[0].TestQuestion);
        }

        await using var m = new ManagerHarness("SHOP");
        Assert.Contains("“Show the open bugs in SHOP”", new ClientsViewModel(m.Ctx).Cards[0].TestQuestion);
    }

    [Fact]
    public async Task Copy_prompt_puts_it_on_the_clipboard()
    {
        await using var m = new ManagerHarness();
        var vm = new ClientsViewModel(m.Ctx);
        var card = vm.Cards.Single(c => c.Kind == ClientKind.OpenCode);
        card.CopyPromptCommand!.Execute(null);
        Assert.Equal(card.Prompt, m.Dialogs.Clipboard);
    }

    [Fact]
    public async Task Opencode_servers_block_is_valid_and_duplicate_is_flagged()
    {
        await using var m = new ManagerHarness();
        var path = m.Ctx.Clients.OpenCodeConfig;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, """
            { "mcp": { "servers": { "azure-devops": { "type": "local", "command": ["azdo-mcp.exe", "--stdio"] }, "other": { "type": "local" } } } }
            """);
        var state = m.Ctx.Clients.Detect(ClientKind.OpenCode);
        Assert.True(state.IsConfigured);
        Assert.Null(state.Warning);
        Assert.Equal("format 2.x", state.Detail);
        var card = new ClientsViewModel(m.Ctx).Cards.Single(c => c.Kind == ClientKind.OpenCode);
        Assert.Equal(("set up · format 2.x", "g"), (card.Status.Text, card.Status.Tone));

        File.WriteAllText(path, """
            { "mcp": { "azure-devops": { "type": "local", "command": ["azdo-mcp.exe", "--stdio"] }, "servers": { "azure-devops": { "type": "local", "command": ["azdo-mcp.exe", "--stdio"] } } } }
            """);
        Assert.Equal(ClientSetupService.OpenCodeDuplicateWarning, m.Ctx.Clients.Detect(ClientKind.OpenCode).Warning);
        card = new ClientsViewModel(m.Ctx).Cards.Single(c => c.Kind == ClientKind.OpenCode);
        Assert.Equal(("check", "y"), (card.Status.Text, card.Status.Tone));
        Assert.Equal(ClientSetupService.OpenCodeDuplicateWarning, card.Warning);
    }

    [Fact]
    public void Every_client_has_a_prompt()
    {
        using var dir = new TempDir();
        var s = Setup(dir);
        Assert.All(All, k => Assert.Contains("azure-devops", s.Prompt(k)));
    }
}
