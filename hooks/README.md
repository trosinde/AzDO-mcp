# AzDO MCP commit hook

Checks that every commit message ends with the AI marking that AzDO MCP reads when it creates or updates a pull request:

```text
Fix retry on timeout

AI-Usage: assisted
AI-Tool: GitHub Copilot
AI-Model: auto
```

- `AI-Usage` is required: `none`, `assisted` or `generated` (lowercase).
- With `assisted` or `generated`, `AI-Tool` and `AI-Model` (model ID, `auto` or `unknown`) are required too.
- Merge commits and `fixup!` / `squash!` / `amend!` commits are not checked.

A commit without a valid marking is rejected with a hint. The hook needs no AzDO MCP installation and no admin rights.

## Install – one command

Unpack this ZIP anywhere, then in PowerShell (Windows):

```powershell
.\Install-CommitHook.ps1 -NewClones          # every repository you clone from now on
.\Install-CommitHook.ps1 -Scan C:\src        # every repository you already have below C:\src
.\Install-CommitHook.ps1 C:\src\shop         # just one repository
.\Install-CommitHook.ps1 -NewClones -Scan C:\src   # both in one call
```

In a developer machine setup (no admin rights, no questions, can run again, exit code 0 = done, 2 = skipped, 1 = error):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Install-CommitHook.ps1 -NewClones -Scan "$env:USERPROFILE\source\repos"
```

On Linux, macOS or in Git Bash:

```sh
./install-commit-hook.sh --new-clones
./install-commit-hook.sh --scan ~/src
./install-commit-hook.sh ~/src/shop
```

If PowerShell refuses to run the script, start it with `powershell -ExecutionPolicy Bypass -File .\Install-CommitHook.ps1 …`.

- An existing, different `commit-msg` hook is not replaced; `-Force` / `--force` replaces it and keeps the old one as `commit-msg.bak`.
- Repositories that use a shared hooks folder (`core.hooksPath`) are skipped; put `linux/commit-msg` there yourself.
- `-Variant PowerShell` installs the PowerShell check (`windows/`) instead of the shell script. Both check the same rules; the shell script runs with the sh that comes with Git for Windows.

## Limits

- `git commit --no-verify` skips the hook. The hook is an early reminder, not a control – a build validation on the server is the binding check.
- Commits from VS Code run the hook; Visual Studio was not checked.

More: AzDO MCP manual, chapter “Tools”, section “Mark commits”.
