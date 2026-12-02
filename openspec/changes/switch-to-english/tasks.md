# Tasks

## 1. Code

- [x] 1.1 Translate all user-facing strings in `src/AzdoMcp.Manager` (XAML, code-behind) and `src/AzdoMcp.Manager.Core`; verify by a scan for German words and umlauts in string literals (none left outside comments)
- [x] 1.2 Translate tool descriptions, errors, notes and server instructions in `src/AzdoMcp.Core` and the `discover` output and help text in `src/AzdoMcp.Server`; verify the same scan
- [x] 1.3 Culture `en-US`, dates `yyyy-MM-dd`, decimal point in the audit CSV; verify `LogViewModelTests`, `AuditLogTests`
- [x] 1.4 Update test expectations in `tests/AzdoMcp.Tests`; verify CI `Build and test (Windows)` is green

## 2. Manual and docs

- [x] 2.1 Translate `docs/manual` and rename the chapter files; verify `ManualCompletenessTests` and the CI artifact `manual-html`
- [x] 2.2 `build/ManualBuilder` texts and `lang="en"`, PDF name `AzdoMcp-Manual` in `Build-Manual.ps1`, `Build-Release.ps1`, `release.yml`; verify CI builds the manual HTML
- [x] 2.3 README, `docs/README.md`, `docs/development.md` (renamed), `CONTRIBUTING.md`, `SECURITY.md`, PR template, `docs/ui-proposal/README.md`, `docs/manual/images/README.md`, `CLAUDE.md`, `openspec/config.yaml`; verify every relative link resolves
- [x] 2.4 Translate quoted strings in `openspec/specs/` and the open changes; verify `openspec validate --all --strict`

## 3. Screenshots

- [x] 3.1 Add `tools/Screenshots` (fixture with placeholder data, render pages, tray menu and approval window); verify the workflow run renders all pictures
- [x] 3.2 Add workflow `screenshots.yml` (pull request on Manager paths, manual), artifact `screenshots`; verify the run is green and the artifact holds 13 PNG files
- [x] 3.3 Commit the rendered pictures under their new names, remove the old artboard renderings and `tools/render-images.mjs`; verify the manual HTML shows every picture (no placeholder) — check by looking at each picture
