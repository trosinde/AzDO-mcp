# AzDO MCP – commit-msg hook, PowerShell variant (Windows PowerShell 5.1 and PowerShell 7)
# Checks the AI marking trailers of a commit message – the same rules as hooks/linux/commit-msg.
param([Parameter(Mandatory)][string] $MessageFile)

function Fail([string] $Text) {
    [Console]::Error.WriteLine("Commit rejected: $Text")
    [Console]::Error.WriteLine('Add the AI marking as the last paragraph of the message, e.g.:')
    [Console]::Error.WriteLine('  AI-Usage: assisted')
    [Console]::Error.WriteLine('  AI-Tool: GitHub Copilot')
    [Console]::Error.WriteLine('  AI-Model: auto')
    [Console]::Error.WriteLine("or 'AI-Usage: none'. See the AzDO MCP manual, chapter Tools - Mark commits.")
    exit 1
}

# Merge commits and fixup/squash/amend commits are not checked.
$gitDir = git rev-parse --git-dir
if (Test-Path -LiteralPath (Join-Path $gitDir 'MERGE_HEAD')) { exit 0 }
$first = Get-Content -LiteralPath $MessageFile -TotalCount 1
if ($first -match '^(fixup|squash|amend)! ') { exit 0 }

$trailers = @(git interpret-trailers --parse $MessageFile)
function Get-Trailer([string] $Key) {
    foreach ($line in $trailers) {
        if ($line -match "^$([regex]::Escape($Key)):\s*(.*)$") { return $Matches[1].Trim() }
    }
    return ''
}

$usage = Get-Trailer 'AI-Usage'
if ($usage -ceq 'none') { exit 0 }
if ($usage -eq '') { Fail "trailer 'AI-Usage: none|assisted|generated' is missing." }
if ($usage -cnotin 'assisted', 'generated') { Fail "'AI-Usage: $usage' is not allowed. Use none, assisted or generated (lowercase)." }
if (-not (Get-Trailer 'AI-Tool'))  { Fail "trailer 'AI-Tool' is required with AI-Usage: $usage." }
if (-not (Get-Trailer 'AI-Model')) { Fail "trailer 'AI-Model' is required with AI-Usage: $usage (model ID, auto or unknown)." }
exit 0
