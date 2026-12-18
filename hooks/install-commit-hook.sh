#!/bin/sh
# Installs the AzDO MCP commit-msg hook that checks the AI marking trailers (Linux, macOS, Git Bash).
#   ./install-commit-hook.sh                 the repository in the current folder
#   ./install-commit-hook.sh <repo>          one repository
#   ./install-commit-hook.sh --scan <folder> every repository below a folder (4 levels)
#   ./install-commit-hook.sh --new-clones    every repository you clone or init from now on
#   --force replaces a different existing commit-msg hook (kept as commit-msg.bak)
set -eu
src=$(cd "$(dirname "$0")" && pwd)
hook="$src/linux/commit-msg"
[ -f "$hook" ] || { echo "Hook file missing: linux/commit-msg. Unpack the whole ZIP." >&2; exit 1; }
command -v git >/dev/null 2>&1 || { echo "Git was not found." >&2; exit 1; }

force=0; mode=repo; target=.
while [ $# -gt 0 ]; do
  case "$1" in
    --force) force=1 ;;
    --scan) mode=scan; target="${2:?--scan needs a folder}"; shift ;;
    --new-clones) mode=new ;;
    -*) echo "Unknown option $1" >&2; exit 1 ;;
    *) target="$1" ;;
  esac
  shift
done

# copy_hook <hooks dir> <label>: prints the result, returns 0 installed/unchanged, 2 skipped
copy_hook() {
  dest="$1/commit-msg"
  if [ -f "$dest" ]; then
    if cmp -s "$dest" "$hook"; then echo "  $2: already installed."; return 0; fi
    if [ "$force" -ne 1 ]; then
      echo "  $2: skipped - it already has a different commit-msg hook (--force replaces it, the old one is kept as commit-msg.bak)."
      return 2
    fi
    cp "$dest" "$dest.bak"
  fi
  mkdir -p "$1"
  cp "$hook" "$dest"
  chmod +x "$dest"
  echo "  $2: commit-msg hook installed."
}

install_repo() {
  top=$(git -C "$1" rev-parse --show-toplevel 2>/dev/null) || { echo "  $1: not a Git repository." >&2; return 1; }
  hooks=$(git -C "$top" rev-parse --git-path hooks)
  case "$hooks" in /*) ;; *) hooks="$top/$hooks" ;; esac
  gitdir=$(git -C "$top" rev-parse --absolute-git-dir)
  case "$hooks" in
    "$gitdir"*|"$top"*) ;;
    *) echo "  $top: skipped - it uses a shared hooks folder ($hooks, core.hooksPath). Put the hook there yourself."; return 2 ;;
  esac
  copy_hook "$hooks" "$top"
}

case "$mode" in
  repo) install_repo "$target" ;;
  scan)
    [ -d "$target" ] || { echo "Folder '$target' does not exist." >&2; exit 1; }
    failed=0; n=0
    for gitentry in $(find "$target" -maxdepth 5 \( -name node_modules -o -name bin -o -name obj \) -prune -o -name .git -print 2>/dev/null); do
      repo=$(dirname "$gitentry"); n=$((n + 1))
      install_repo "$repo" || [ $? -eq 2 ] || failed=$((failed + 1))
    done
    echo "$n repositories checked, $failed failed."
    [ "$failed" -eq 0 ] ;;
  new)
    template="$HOME/.git-templates/azdo-mcp"
    current=$(git config --global --get init.templateDir || true)
    if [ -n "$current" ] && [ "$current" != "$template" ] && [ "$force" -ne 1 ]; then
      echo "Git already uses the template folder '$current' (init.templateDir). Put the hook into its hooks folder yourself, or use --force." >&2
      exit 1
    fi
    force=1; copy_hook "$template/hooks" "$template"
    git config --global init.templateDir "$template"
    echo "Every repository you clone or init from now on gets the hook. For existing ones: ./install-commit-hook.sh --scan <folder>" ;;
esac
