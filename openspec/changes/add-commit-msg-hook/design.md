# Design

## D1 Scripts, not the executable

The hook and its installer are plain scripts so they work for people without AzDO MCP (suppliers, build agents) and
can be reviewed before running. They ship as a separate release asset.

## D2 Rules

Same as the concept: `AI-Usage` required and one of `none`, `assisted`, `generated` (case-sensitive); with `assisted`
or `generated` also `AI-Tool` and `AI-Model`. Merge and `fixup!`/`squash!`/`amend!` commits are not checked. The
rejection text shows an example and points to the manual.

## D3 Installation

- Repository: `git rev-parse --git-path hooks` (respects worktrees and submodules). A hooks folder outside the
  repository (`core.hooksPath` shared by several repositories) is skipped – changing it would affect others.
- Scan: repositories up to four levels below the folder; skips `node_modules`, `bin`, `obj`, `packages` and hidden
  folders; nested repositories keep their own hooks.
- New clones: template folder `~/.git-templates/azdo-mcp`, `git config --global init.templateDir`. An existing
  different `init.templateDir` stops the script unless `-Force`.
- Hook files are written with LF and without BOM (the sh of Git needs LF).
- Exit codes: 0 done, 2 skipped, 1 error.

## D4 Default variant

The shell script is the default on every OS: it is tested and Git for Windows runs it with its own sh. The PowerShell
variant is optional for teams who maintain checks in PowerShell.
