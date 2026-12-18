<#
.SYNOPSIS
  Installs the AzDO MCP commit-msg hook that checks the AI marking trailers (AI-Usage, AI-Tool, AI-Model).

.DESCRIPTION
  Three ways, each one command:
    .\Install-CommitHook.ps1                         the repository in the current folder
    .\Install-CommitHook.ps1 -Path C:\src\shop       one repository
    .\Install-CommitHook.ps1 -Scan C:\src            every repository below a folder (4 levels)
    .\Install-CommitHook.ps1 -NewClones              every repository you clone or init from now on
  A different existing commit-msg hook is never replaced without -Force (the old one is kept as commit-msg.bak).
  No admin rights; writes only into the repositories and, with -NewClones, into your user profile and ~/.gitconfig.

.PARAMETER Variant
  Shell (default, tested; runs with the sh of Git for Windows) or PowerShell (same rules, check in PowerShell).
#>
[CmdletBinding(DefaultParameterSetName = 'Repository')]
param(
    [Parameter(ParameterSetName = 'Repository', Position = 0)] [string] $Path = '.',
    [Parameter(ParameterSetName = 'Scan', Mandatory)] [string] $Scan,
    [Parameter(ParameterSetName = 'NewClones', Mandatory)] [switch] $NewClones,
    [ValidateSet('Shell', 'PowerShell')] [string] $Variant = 'Shell',
    [switch] $Force
)
$ErrorActionPreference = 'Stop'
$source = $PSScriptRoot
# @(...) around the whole if: a single hashtable must stay an array.
$files = @(if ($Variant -eq 'Shell') { @{ From = 'linux/commit-msg'; To = 'commit-msg' } }
           else { @{ From = 'windows/commit-msg'; To = 'commit-msg' }; @{ From = 'windows/commit-msg.ps1'; To = 'commit-msg.ps1' } })
foreach ($f in $files) {
    if (-not (Test-Path -LiteralPath (Join-Path $source $f.From))) { throw "Hook file missing: $($f.From). Unpack the whole ZIP." }
}
if (-not (Get-Command git -ErrorAction SilentlyContinue)) { throw 'Git was not found. Install Git for Windows and try again.' }

function Read-Normalized([string] $File) { (Get-Content -LiteralPath $File -Raw) -replace "`r`n", "`n" }

# Copies the hook into a hooks folder. Returns 'installed', 'unchanged' or 'skipped'.
function Copy-Hook([string] $HooksDir, [string] $Label) {
    $target = Join-Path $HooksDir 'commit-msg'
    $wanted = Join-Path $source $files[0].From
    $unchanged = $false
    if (Test-Path -LiteralPath $target) {
        $unchanged = (Read-Normalized $target) -eq (Read-Normalized $wanted)
        if (-not $unchanged -and -not $Force) {
            Write-Host "  ${Label}: skipped - it already has a different commit-msg hook (-Force replaces it, the old one is kept as commit-msg.bak)."
            return 'skipped'
        }
        if (-not $unchanged) { Copy-Item -LiteralPath $target -Destination "$target.bak" -Force }
    }
    New-Item -ItemType Directory -Force -Path $HooksDir | Out-Null
    foreach ($f in $files) {
        # Hooks need LF line endings for the sh of Git; write them without BOM.
        $text = Read-Normalized (Join-Path $source $f.From)
        [IO.File]::WriteAllText((Join-Path $HooksDir $f.To), $text, [Text.UTF8Encoding]::new($false))
    }
    if ($IsLinux -or $IsMacOS) { & chmod +x (Join-Path $HooksDir 'commit-msg') }
    if ($unchanged) { Write-Host "  ${Label}: already installed."; return 'unchanged' }
    Write-Host "  ${Label}: commit-msg hook installed ($Variant)."
    return 'installed'
}

function Install-InRepository([string] $Repo) {
    $top = (& git -C $Repo rev-parse --show-toplevel 2>$null)
    if ($LASTEXITCODE -ne 0 -or -not $top) { throw "'$Repo' is not inside a Git repository." }
    $hooks = (& git -C $top rev-parse --git-path hooks 2>$null)
    if (-not [IO.Path]::IsPathRooted($hooks)) { $hooks = Join-Path $top $hooks }
    $hooks = [IO.Path]::GetFullPath($hooks)
    $gitDir = [IO.Path]::GetFullPath((& git -C $top rev-parse --absolute-git-dir))
    $topFull = [IO.Path]::GetFullPath($top)
    if (-not ($hooks.StartsWith($gitDir, [StringComparison]::OrdinalIgnoreCase) -or $hooks.StartsWith($topFull, [StringComparison]::OrdinalIgnoreCase))) {
        Write-Host "  ${top}: skipped - it uses a shared hooks folder ($hooks, core.hooksPath). Put the hook there yourself."
        return 'skipped'
    }
    return Copy-Hook $hooks $top
}

function Find-Repositories([string] $Folder, [int] $Depth) {
    if (Test-Path -LiteralPath (Join-Path $Folder '.git')) { return ,$Folder }   # nested repositories keep their own hooks
    if ($Depth -eq 0) { return @() }
    $skip = 'node_modules', 'bin', 'obj', 'packages'
    $found = @()
    foreach ($d in (Get-ChildItem -LiteralPath $Folder -Directory -ErrorAction SilentlyContinue)) {
        if ($d.Name.StartsWith('.') -or $skip -contains $d.Name) { continue }
        $found += Find-Repositories $d.FullName ($Depth - 1)
    }
    return $found
}

switch ($PSCmdlet.ParameterSetName) {
    'Repository' {
        $r = Install-InRepository (Resolve-Path -LiteralPath $Path).Path
        if ($r -eq 'skipped') { exit 2 }
    }
    'Scan' {
        if (-not (Test-Path -LiteralPath $Scan -PathType Container)) { throw "Folder '$Scan' does not exist." }
        $repos = @(Find-Repositories (Resolve-Path -LiteralPath $Scan).Path 4)
        $count = @{ installed = 0; unchanged = 0; skipped = 0; failed = 0 }
        foreach ($repo in $repos) {
            try { $count[(Install-InRepository $repo)]++ } catch { Write-Host "  ${repo}: $($_.Exception.Message)"; $count.failed++ }
        }
        Write-Host "$($repos.Count) repositories: $($count.installed) installed, $($count.unchanged) already had it, $($count.skipped) skipped, $($count.failed) failed."
        if ($count.failed -gt 0) { exit 1 }
    }
    'NewClones' {
        $template = Join-Path $HOME '.git-templates\azdo-mcp'
        $current = (& git config --global --get init.templateDir 2>$null)
        if ($current -and ([IO.Path]::GetFullPath($current) -ne [IO.Path]::GetFullPath($template)) -and -not $Force) {
            throw "Git already uses the template folder '$current' (init.templateDir). Put the hook into its hooks folder yourself, or use -Force to replace the setting."
        }
        $script:Force = $true
        Copy-Hook (Join-Path $template 'hooks') $template | Out-Null
        & git config --global init.templateDir $template
        if ($LASTEXITCODE -ne 0) { throw 'Could not set init.templateDir in your global Git configuration.' }
        Write-Host "Every repository you clone or init from now on gets the hook. For existing ones: .\Install-CommitHook.ps1 -Scan <folder>"
    }
}
exit 0
