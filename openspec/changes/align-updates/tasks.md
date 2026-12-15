# Tasks

## 1. Updates

- [x] 1.1 GitHub releases as default feed (D2). Verify: `UpdaterStatusTests.Github_releases_are_the_default_feed`
- [x] 1.2 `UpdateSettings.CheckInterval` and `IncludePrereleases`. Verify: `UpdaterStatusTests`
- [x] 1.3 Check every six hours in the running Manager. Verify: CI build
- [x] 1.4 Manual chapter *Update and uninstall*. Verify: manual HTML in CI

## 2. Check

- [x] 2.1 `openspec validate --all --strict`
- [ ] 2.2 Owner check on Windows: install release N, publish N+1, the footer offers it, after confirming the Manager restarts in the tray as N+1
