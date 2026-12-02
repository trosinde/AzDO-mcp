# Proposal

## Why

The owner wants the product in English: the Manager's user interface, the messages and tool descriptions the MCP
server sends to the AI assistant, the user manual and the README. The pictures in the manual and README were
renderings of the German HTML artboards (`docs/ui-proposal`) and showed an older state of the UI; they should be
real screenshots of the application.

## What changes

- **One language: English.** All user-facing strings in `AzdoMcp.Manager` (XAML) and `AzdoMcp.Manager.Core`
  (view models, dialogs, client setup prompts), all tool descriptions, errors, notes and server instructions in
  `AzdoMcp.Core` and `AzdoMcp.Server`, and the `discover` CLI output. No second language and no language switch.
- **Culture** `en-US` instead of `de-DE` in the Manager; dates shown as `yyyy-MM-dd`; the audit CSV uses a decimal
  point.
- **Terms**: Kurzname → short name, Schreibschalter → write switch, Erlaubt / Nachfragen / Gesperrt → Allowed / Ask /
  Blocked, Lesen / Schreiben → read / write, ja / nein → yes / no, Neu einlesen → Rescan, Projekte erkennen → Discover
  projects, Protokoll → Log, Tools & Rechte → Tools & permissions.
- **Manual** translated, chapter files renamed to English (`01-overview.md` …), PDF renamed from
  `AzdoMcp-Handbuch-<v>.pdf` to `AzdoMcp-Manual-<v>.pdf` (also inside setup and portable zip).
- **Screenshots of the real UI**: new dev tool `tools/Screenshots` renders the WPF views with placeholder data;
  workflow `screenshots.yml` runs it on a Windows runner and uploads the pictures. `tools/render-images.mjs` (artboard
  renderer) is removed.
- **README, developer docs** (`docs/development.md`, renamed from `docs/entwicklung.md`), `CONTRIBUTING.md`,
  `SECURITY.md`, PR template, `docs/README.md`, `CLAUDE.md` and `openspec/config.yaml` in English.
- **Specs**: quoted UI strings and German terms in `openspec/specs/` and in the open changes
  `add-code-and-test-analysis` and `add-release-and-manual` are replaced by the English texts. This is a
  translation of the quoted strings only; no requirement changes its behaviour. The language rule itself is added
  as a requirement of `manager-ui`.

## Out of scope

- A second language or a language switch.
- Translating historical documents: `docs/ui-proposal/*.dc.html` (original German design), `docs/konzept/`
  (planning document) and archived changes keep their German texts.
- Migrating German texts already written to existing log files; old entries keep their German result texts.

## Impact

- Specs: all capabilities (quoted strings), `manager-ui` (ADDED requirement “User interface language”).
- Code: `src/**` strings, `tests/**` expectations, `build/ManualBuilder`, `build/Build-Manual.ps1`,
  `build/Build-Release.ps1`, `.github/workflows/release.yml` (manual file name).
- New: `tools/Screenshots/`, `.github/workflows/screenshots.yml`.
- Users: prompts that used German words still work, because short names and tool names are unchanged; only the
  texts the assistant receives are English now.
