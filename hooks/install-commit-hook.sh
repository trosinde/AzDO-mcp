#!/bin/sh
# Installs the AzDO MCP commit-msg hook that checks the AI marking trailers (Linux, macOS, Git Bash).
#   ./install-commit-hook.sh                 the repository in the current folder
#   ./install-commit-hook.sh <repo>          one repository
#   ./install-commit-hook.sh --scan <folder> every repository below a folder (4 levels)
#   ./install-commit-hook.sh --new-clones    every repository you clone or init from now on
#   ./install-commit-hook.sh --new-clones --scan ~/src   both in one call, e.g. in a developer machine setup
#   --force replaces a different existing commit-msg hook (kept as commit-msg.bak)
set -eu
src=$(cd "$(dirname "$0")" && pwd)
hook="$src/linux/commit-msg"
[ -f "$hook" ] || { echo "Hook file missing: linux/commit-msg. Unpack the whole ZIP." >&2; exit 1; }
command -v git >/dev/null 2>&1 || { echo "Git was not found." >&2; exit 1; }

force=0; new=0; scan=""; target=""
while [ $# -gt 0 ]; do
  case "$1" in
    --force) force=1 ;;
    --scan) scan="${2:?--scan needs a folder}"; shift ;;
    --new-clones) new=1 ;;
    -*) echo "Unknown option $1" >&2; exit 1 ;;
    *) target="$1" ;;
  esac
  shift
done
# Without --scan and --new-clones: the given repository or the current folder. Options can be combined.
if [ -z "$target" ] && [ -z "$scan" ] && [ "$new" -eq 0 ]; then target=.; fi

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

status=0
if [ "$new" -eq 1 ]; then
  template="$HOME/.git-templates/azdo-mcp"
  current=$(git config --global --get init.templateDir || true)
  if [ -n "$current" ] && [ "$current" != "$template" ] && [ "$force" -ne 1 ]; then
    echo "Git already uses the template folder '$current' (init.templateDir). Put the hook into its hooks folder yourself, or use --force." >&2
    exit 1
  fi
  keep=$force; force=1; copy_hook "$template/hooks" "$template"; force=$keep
  git config --global init.templateDir "$template"
  echo "Every repository you clone or init from now on gets the hook."
fi

if [ -n "$scan" ]; then
  [ -d "$scan" ] || { echo "Folder '$scan' does not exist." >&2; exit 1; }
  failed=0; n=0
  for gitentry in $(find "$scan" -maxdepth 5 \( -name node_modules -o -name bin -o -name obj \) -prune -o -name .git -print 2>/dev/null); do
    repo=$(dirname "$gitentry"); n=$((n + 1))
    install_repo "$repo" || [ $? -eq 2 ] || failed=$((failed + 1))
  done
  echo "$n repositories checked, $failed failed."
  [ "$failed" -eq 0 ] || status=1
fi

if [ -n "$target" ]; then
  rc=0; install_repo "$target" || rc=$?
  if [ "$rc" -ne 0 ] && [ "$status" -eq 0 ]; then status=$rc; fi
fi
exit $status
