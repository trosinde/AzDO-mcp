using System.Diagnostics;
using System.Text.Json.Nodes;
using AzdoMcp.Manager.Core.Services;

namespace AzdoMcp.Manager.Core.Clients;

public enum ClientKind
{
    ClaudeCode,
    ClaudeDesktop,
    OpenCode,
    VsCode,
    CopilotCli,
}

/// <summary>OpenCode 1.x keeps servers directly under "mcp", 2.x under "mcp" → "servers".</summary>
public enum OpenCodeFormat
{
    V1,
    V2,
}

public sealed record ClientState(ClientKind Kind, string Name, bool IsConfigured, string? ConfigPath, string? Problem = null, string? Warning = null, string? Detail = null);

public sealed record WriteResult(string Path, string? BackupPath);

/// <summary>
/// Registers azdo-mcp.exe in MCP clients. Writes only the "azure-devops" entry, keeps
/// everything else, backs the file up first and never writes a PAT or URL.
/// </summary>
public sealed class ClientSetupService(ManagerEnvironment env, TimeProvider? time = null)
{
    public const string ServerName = "azure-devops";

    private readonly TimeProvider _time = time ?? TimeProvider.System;

    public static string DisplayName(ClientKind kind) => kind switch
    {
        ClientKind.ClaudeCode => "Claude Code",
        ClientKind.ClaudeDesktop => "Claude Desktop",
        ClientKind.OpenCode => "OpenCode",
        ClientKind.VsCode => "VS Code / GitHub Copilot",
        ClientKind.CopilotCli => "GitHub Copilot CLI",
        _ => kind.ToString(),
    };

    public string ExePath => env.ServerExePath;

    public string ClaudeDesktopConfig => Path.Combine(env.AppData, "Claude", "claude_desktop_config.json");

    public string OpenCodeConfig
    {
        get
        {
            var dir = Path.Combine(env.UserProfile, ".config", "opencode");
            var json = Path.Combine(dir, "opencode.json");
            return File.Exists(json) && !File.Exists(Path.Combine(dir, "opencode.jsonc")) ? json : Path.Combine(dir, "opencode.jsonc");
        }
    }

    public string VsCodeUserConfig => Path.Combine(env.AppData, "Code", "User", "mcp.json");

    public string ClaudeCodeConfig => Path.Combine(env.UserProfile, ".claude.json");

    public string CopilotCliConfig => Path.Combine(env.UserProfile, ".copilot", "mcp-config.json");

    public const string OpenCodeWslConfig = "~/.config/opencode/opencode.json";

    /// <summary>The program path as seen from WSL: C:\Users\… → /mnt/c/Users/….</summary>
    public string OpenCodeWslExePath => ToWslPath(ExePath);

    public static string ToWslPath(string windowsPath)
    {
        if (windowsPath.Length >= 3 && char.IsAsciiLetter(windowsPath[0]) && windowsPath[1] == ':' && windowsPath[2] is '\\' or '/')
        {
            return "/mnt/" + char.ToLowerInvariant(windowsPath[0]) + windowsPath[2..].Replace('\\', '/');
        }

        return windowsPath.Replace('\\', '/');
    }

    public static string VsCodeWorkspaceConfig(string folder) => Path.Combine(folder, ".vscode", "mcp.json");

    /// <summary>Command for Claude Code (user scope).</summary>
    public string ClaudeCodeCommand => $"claude mcp add --scope user {ServerName} -- \"{ExePath}\" --stdio";

    /// <summary>Command for GitHub Copilot CLI (user configuration).</summary>
    public string CopilotCliCommand => $"copilot mcp add {ServerName} -- \"{ExePath}\" --stdio";

    public IReadOnlyList<ClientState> DetectAll() =>
        [Detect(ClientKind.ClaudeCode), Detect(ClientKind.ClaudeDesktop), Detect(ClientKind.CopilotCli), Detect(ClientKind.VsCode), Detect(ClientKind.OpenCode)];

    public ClientState Detect(ClientKind kind)
    {
        var path = kind switch
        {
            ClientKind.ClaudeCode => ClaudeCodeConfig,
            ClientKind.ClaudeDesktop => ClaudeDesktopConfig,
            ClientKind.CopilotCli => CopilotCliConfig,
            ClientKind.OpenCode => OpenCodeConfig,
            _ => VsCodeUserConfig,
        };

        if (!File.Exists(path))
        {
            return new(kind, DisplayName(kind), false, path);
        }

        try
        {
            var root = JsoncEditor.Parse(File.ReadAllText(path));
            if (kind == ClientKind.OpenCode)
            {
                return DetectOpenCode(root, path);
            }

            var entry = kind switch
            {
                ClientKind.ClaudeCode or ClientKind.ClaudeDesktop or ClientKind.CopilotCli => root?["mcpServers"]?[ServerName],
                _ => root?["servers"]?[ServerName],
            };
            return new(kind, DisplayName(kind), PointsToServer(entry), path);
        }
        catch (Exception ex) when (ex is ClientConfigException or IOException or InvalidOperationException)
        {
            return new(kind, DisplayName(kind), false, path, ex.Message);
        }
    }

    private static bool PointsToServer(JsonNode? entry) =>
        entry is not null && entry.ToJsonString().Contains("azdo-mcp", StringComparison.OrdinalIgnoreCase);

    private static ClientState DetectOpenCode(JsonNode? root, string path)
    {
        var format = OpenCodeFormatOf(root);
        var direct = PointsToServer(root?["mcp"]?[ServerName]);
        var nested = PointsToServer(root?["mcp"]?["servers"]?[ServerName]);
        var detail = format == OpenCodeFormat.V2 ? "format 2.x" : "format 1.x";
        return new(ClientKind.OpenCode, DisplayName(ClientKind.OpenCode), direct || nested, path,
            Warning: direct && nested ? OpenCodeDuplicateWarning : null, Detail: detail);
    }

    public const string OpenCodeDuplicateWarning = "“azure-devops” is under “mcp” and under “mcp” → “servers” – keep one";

    public const string CopilotCliMissing = "Copilot CLI (“copilot”) not found on PATH – copy the command or write the file.";

    /// <summary>2.x when "mcp" holds an object "servers", otherwise 1.x (also for a missing file).</summary>
    public static OpenCodeFormat OpenCodeFormatOf(JsonNode? root) =>
        root?["mcp"]?["servers"] is JsonObject ? OpenCodeFormat.V2 : OpenCodeFormat.V1;

    /// <summary>Format of the OpenCode config on disk; 1.x when the file is missing or not valid JSON.</summary>
    public OpenCodeFormat DetectOpenCodeFormat(string? path = null)
    {
        var file = path ?? OpenCodeConfig;
        try
        {
            return File.Exists(file) ? OpenCodeFormatOf(JsoncEditor.Parse(File.ReadAllText(file))) : OpenCodeFormat.V1;
        }
        catch (Exception ex) when (ex is ClientConfigException or IOException or InvalidOperationException)
        {
            return OpenCodeFormat.V1;
        }
    }

    public static IReadOnlyList<string> OpenCodeEntryPath(OpenCodeFormat format) =>
        format == OpenCodeFormat.V2 ? new[] { "mcp", "servers", ServerName } : new[] { "mcp", ServerName };

    public JsonObject ClaudeDesktopEntry() => new() { ["command"] = ExePath, ["args"] = new JsonArray("--stdio") };

    public JsonObject OpenCodeEntry() => new() { ["type"] = "local", ["command"] = new JsonArray(ExePath, "--stdio"), ["enabled"] = true };

    public JsonObject VsCodeEntry() => new() { ["type"] = "stdio", ["command"] = ExePath, ["args"] = new JsonArray("--stdio") };

    public JsonObject CopilotCliEntry() => new()
    {
        ["type"] = "local",
        ["command"] = ExePath,
        ["args"] = new JsonArray("--stdio"),
        ["tools"] = new JsonArray("*"),
    };

    public JsonObject OpenCodeWslEntry() => new() { ["type"] = "local", ["command"] = new JsonArray(OpenCodeWslExePath, "--stdio"), ["enabled"] = true };

    public WriteResult WriteClaudeDesktop() => WriteEntry(ClaudeDesktopConfig, ["mcpServers", ServerName], ClaudeDesktopEntry());

    /// <summary>Writes into the level of the format the existing file uses; other servers stay where they are.</summary>
    public WriteResult WriteOpenCode(string? path = null)
    {
        var file = path ?? OpenCodeConfig;
        return WriteEntry(file, OpenCodeEntryPath(DetectOpenCodeFormat(file)), OpenCodeEntry());
    }

    public WriteResult WriteCopilotCli() => WriteEntry(CopilotCliConfig, ["mcpServers", ServerName], CopilotCliEntry());

    public WriteResult WriteVsCode(string? workspaceFolder = null) =>
        WriteEntry(workspaceFolder is null ? VsCodeUserConfig : VsCodeWorkspaceConfig(workspaceFolder), ["servers", ServerName], VsCodeEntry());

    private const string FileRules = "Make a backup copy of the file first, change nothing else (no tokens, headers or other servers either) and keep the JSON valid.";

    /// <summary>
    /// Prompt to paste into an AI assistant that sets up the server itself. Built from the same entry the
    /// one-click write uses; contains no PAT, collection URL or project name.
    /// </summary>
    public string Prompt(ClientKind kind) => kind switch
    {
        ClientKind.ClaudeCode =>
            $"Set up the MCP server “{ServerName}” for me: run {ClaudeCodeCommand}. If the entry already exists, " +
            $"remove it first with claude mcp remove --scope user {ServerName}. Then check with claude mcp list that “{ServerName}” is connected. " +
            "Do not add any tokens or PATs – AzDO MCP Manager manages them.",
        ClientKind.ClaudeDesktop =>
            $"Edit the file {ClaudeDesktopConfig}: under “mcpServers”, add or replace the entry {Entry(ClaudeDesktopEntry())}. " +
            FileRules + " Then quit and restart Claude Desktop.",
        ClientKind.OpenCode => OpenCodePrompt(OpenCodeConfig, OpenCodeEntry()),
        ClientKind.CopilotCli =>
            $"Set up the MCP server “{ServerName}” for me: run {CopilotCliCommand}. If an entry with this name already exists in " +
            $"~/.copilot/mcp-config.json, replace it. Then check with copilot mcp list that “{ServerName}” is listed. " +
            "Do not add any tokens, PATs or headers – AzDO MCP Manager manages them.",
        _ =>
            $"Edit my VS Code user file {VsCodeUserConfig}: under “servers”, add or replace the entry {Entry(VsCodeEntry())}. " +
            FileRules + $" Then open “MCP: List Servers” in VS Code and start “{ServerName}”.",
    };

    /// <summary>Prompt for OpenCode running in WSL; the program path is the /mnt/… path.</summary>
    public string OpenCodeWslPrompt() => OpenCodePrompt(OpenCodeWslConfig + " in WSL", OpenCodeWslEntry());

    private static string Entry(JsonObject o) => $"\"{ServerName}\": {o.ToJsonString()}";

    private static string OpenCodePrompt(string file, JsonObject entry) =>
        $"First run opencode --version. Then edit the file {file} (or opencode.jsonc next to it if that exists): with OpenCode 1.x the entry " +
        "belongs directly under “mcp”, with OpenCode 2.x under “mcp” → “servers”. " +
        $"Add or replace the entry {Entry(entry)} there. Do not move other servers between the two levels. " +
        FileRules + " Then restart OpenCode.";

    /// <summary>Who the prompt is for.</summary>
    public static string PromptTarget(ClientKind kind) => kind switch
    {
        ClientKind.ClaudeCode => "Paste into Claude Code",
        ClientKind.ClaudeDesktop => "for an assistant with file access (e.g. Claude Code)",
        ClientKind.OpenCode => "Paste into OpenCode",
        ClientKind.CopilotCli => "Paste into Copilot CLI",
        _ => "Paste into Copilot Chat in agent mode",
    };

    /// <summary>Question to check the setup after restarting the client.</summary>
    public static string TestQuestion(string? kurzname) => kurzname is null
        ? "Test question after the restart: “Which Azure DevOps projects do you know?”"
        : $"Test question after the restart: “Which Azure DevOps projects do you know?” or “Show the open bugs in {kurzname}”";

    /// <summary>Adds or replaces the entry; backs up an existing file; refuses invalid JSON.</summary>
    public WriteResult WriteEntry(string path, IReadOnlyList<string> entryPath, JsonNode entry)
    {
        var exists = File.Exists(path);
        var original = exists ? File.ReadAllText(path) : "";
        var updated = JsoncEditor.SetProperty(original, entryPath, entry);

        string? backup = null;
        if (exists)
        {
            backup = $"{path}.azdo-mcp-backup-{_time.GetLocalNow():yyyyMMddHHmmss}";
            File.Copy(path, backup, overwrite: true);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var tmp = path + ".azdo-mcp-tmp";
        File.WriteAllText(tmp, updated);
        File.Move(tmp, path, overwrite: true);
        return new WriteResult(path, backup);
    }

    /// <summary>Finds the claude CLI on PATH (claude.exe or claude.cmd).</summary>
    public static string? FindClaudeCli(string? pathVariable = null) => FindCli("claude", pathVariable);

    /// <summary>Finds the GitHub Copilot CLI on PATH (copilot.exe or copilot.cmd).</summary>
    public static string? FindCopilotCli(string? pathVariable = null) => FindCli("copilot", pathVariable);

    private static string? FindCli(string command, string? pathVariable)
    {
        var path = pathVariable ?? Environment.GetEnvironmentVariable("PATH") ?? "";
        foreach (var dir in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            foreach (var name in new[] { command + ".exe", command + ".cmd", command + ".bat" })
            {
                var candidate = Path.Combine(dir.Trim('"'), name);
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }
        }

        return null;
    }

    /// <summary>Runs "claude mcp add …". Returns (success, output).</summary>
    public async Task<(bool Ok, string Output)> RunClaudeCodeAsync(CancellationToken ct = default)
    {
        var cli = FindClaudeCli();
        if (cli is null)
        {
            return (false, "Claude Code CLI (“claude”) not found. Copy the command and run it in a terminal.");
        }

        var psi = new ProcessStartInfo(cli)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var a in new[] { "mcp", "add", "--scope", "user", ServerName, "--", ExePath, "--stdio" })
        {
            psi.ArgumentList.Add(a);
        }

        using var p = Process.Start(psi) ?? throw new InvalidOperationException("claude could not be started.");
        var stdout = p.StandardOutput.ReadToEndAsync(ct);
        var stderr = p.StandardError.ReadToEndAsync(ct);
        await p.WaitForExitAsync(ct);
        var output = ((await stdout) + (await stderr)).Trim();
        return (p.ExitCode == 0, output);
    }
}
