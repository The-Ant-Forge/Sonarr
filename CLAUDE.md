# Sonarr - Project Guide

## What is Sonarr?
TV series collection manager for Usenet/BitTorrent. Users select shows via web UI, Sonarr monitors RSS feeds for new episodes, searches indexers, sends to download clients, and organizes files for Plex/media servers. Supports automatic quality upgrades.

## Architecture
- **Backend**: C# .NET 10 (solution at `src/Sonarr.sln`)
- **Frontend**: React/TypeScript with Vite, react-query and zustand (`frontend/src/`) — tracks upstream `develop` as-is apart from a few re-ported fork UI features (see *Frontend policy*)
- **API**: REST API v3 (`src/Sonarr.Api.V3/`) and v5 (`src/Sonarr.Api.V5/`)
- **Database**: SQLite (migrations in `src/NzbDrone.Core/Datastore/`)

## Key Backend Projects
Core logic is in `NzbDrone.Core/`, APIs in `Sonarr.Api.V3/` (stable) and `Sonarr.Api.V5/` (next-gen), shared utilities in `NzbDrone.Common/`, hosting in `NzbDrone.Host/`. Entry points: `NzbDrone.Console/` (console) and `NzbDrone/` (Windows tray).

**Note**: Namespace is `NzbDrone.*` (legacy), project files are `Sonarr.*.csproj`.

## Code Style
- **C#**: 4-space indent, `var` everywhere, `_camelCase` for private fields, no `this.` qualifier
- **Frontend**: 2-space indent (JS/TS/CSS)
- .editorconfig enforced; tests use NUnit
- Test projects mirror source (`NzbDrone.Core.Test/` tests `NzbDrone.Core/`)

## Prerequisites
- **.NET 10 SDK** v10.0.404 (pinned in `global.json`; project targets `net10.0`). Upstream pins 10.0.300, which isn't installed here — keep our pin when cherry-picking SDK bumps
- **Visual Studio 2022** v17.8+ or Rider (or VS Code with C# Dev Kit)
- **Node.js 24.x** (upstream pins 20.x but we use 24 — works fine)
- **Yarn 1.22.x** (Classic): `npm install -g yarn`

## Build & Run
```bash
# Frontend (Yarn 1 is pinned by upstream's packageManager field — staying on it keeps
# yarn.lock syncable; frozen lockfile = no new resolution, so the cooldown isn't bypassed)
yarn install --frozen-lockfile --ignore-scripts
yarn start        # Vite dev server with hot reload
yarn build        # production build → _output/UI/

# Backend (console + libraries)
dotnet build src/Sonarr.sln -c Release

# Windows tray app (separate — targets net10.0-windows)
dotnet build src/NzbDrone/Sonarr.csproj -c Release -p:EnableAnalyzers=false

# Quick dev run (console mode, uses C:\ProgramData\Sonarr by default)
dotnet run --project src/NzbDrone.Console/Sonarr.Console.csproj
```

## Local Testing Deployment

**Installation directory:** `D:\Apps\Sonarr` — matches the official Inno Setup installer layout (`{commonappdata}\Sonarr\bin`).

| Path | Contents |
|---|---|
| `D:\Apps\Sonarr/` | Data directory: `config.xml`, `sonarr.db`, `logs.db`, `Backups/`, `logs/` |
| `D:\Apps\Sonarr/bin/` | Application binaries, UI assets, localization (everything from build output) |
| `_output/net10.0-windows/` | Build output: backend DLLs + tray app (use this for Windows, not `net10.0/`) |
| `_output/UI/` | Build output: frontend assets |
| `_tests/net10.0/` | Test assemblies |

### Deploying

Both modes use `deploy.sh` which copies `_output/net10.0-windows/*` → `bin/` and `_output/UI/*` → `bin/UI/`.

**⚠️ Tray app build gotcha:** `dotnet build src/Sonarr.sln -c Release` does **not** refresh `_output/net10.0-windows/`. The libraries get rebuilt to `_output/net10.0/`, but the tray-app project (`net10.0-windows` target) cached older copies of `Sonarr.Api.V5.dll` etc. into its own output directory. **Before every deploy that includes backend changes, run:**

```bash
dotnet build src/Sonarr.sln -c Release
dotnet build src/NzbDrone/Sonarr.csproj -c Release -p:EnableAnalyzers=false  # refreshes net10.0-windows
bash deploy.sh
```

Symptom of skipping the tray build: API endpoints added recently return `404 Not Found` while existing ones work, and `_output/net10.0-windows/Sonarr.Api.V5.dll` has an older timestamp than `_output/net10.0/Sonarr.Api.V5.dll`.

```bash
# Standard deploy — wipes bin/, copies fresh build. Preserves config, database, logs, backups.
bash deploy.sh

# Clean deploy — wipes ENTIRE install directory (config, db, logs — everything gone).
# Back up first if needed. Use for a completely fresh start.
bash deploy.sh --clean
```

Standard deploy is the normal workflow — it also cleans up stale flat-layout files from previous installs. Use `--clean` only when you want a factory-reset install.

### Running

```bash
"D:\Apps\Sonarr\bin\Sonarr.exe" -data="D:\Apps\Sonarr"        # tray mode (port 9103)
"D:\Apps\Sonarr\bin\Sonarr.Console.exe" -data="D:\Apps\Sonarr" # console mode (port 9103)
```
Web UI: http://localhost:9103 | API key: see `D:\Apps\Sonarr\config.xml`

**Important:** The `-data` flag MUST use Windows backslash paths (`D:\Apps\Sonarr`), not forward slashes. Without `-data`, Sonarr defaults to `C:\ProgramData\Sonarr`.

## Linting (required before committing frontend changes)
```bash
yarn typecheck    # regenerates *.module.css.d.ts, then tsc
yarn lint --fix
yarn stylelint "frontend/**/*.css" --config frontend/.stylelintrc --fix
```
CSS modules are `*.module.css`; `composes:` paths are bare (`'Components/Link/Button.module.css'`), no webpack `~` prefix.

## Frontend policy
The frontend follows upstream wholesale (adopted in the 2026-12 sync). Fork UI changes are kept to a minimum so future syncs stay cheap. Current fork-only UI features:
- Media Management → *Unmonitor on Download*, advanced *Refresh Monitored Series Only*
- Quality profile Edit Sizes → *Copy sizes to all qualities below*; size slider spans 0–100 MiB/min on a 1.5 curve with a 0.1 ordering gap (upstream: 0–1000, 1.1 curve, 5 MiB gap)

When the backend renames/removes a v5 field or query parameter, the UI must change in the same sync — check `git diff <base>..HEAD -- 'src/Sonarr.Api.V5/**/*Resource.cs' 'src/Sonarr.Api.V5/**/*Controller.cs'` for removed members.

## Testing
- NUnit for unit/integration/automation tests
- Test projects mirror source: `NzbDrone.Core.Test/` → `NzbDrone.Core/`
- Run via VS Test Explorer or command line: `dotnet test src/Sonarr.sln`
- CI: `.github/workflows/ci.yml` runs on every push to `v5-develop` (public repo: standard runners are free) and by hand (`gh workflow run ci.yml`) — backend build + unit tests (excluding Manual/Integration/Automation/Windows categories) and frontend lint + build. Gates still run locally first. Actions is enabled on the repo. It builds Debug, so the undeclared Warn/Error log check in `LoggingTest` runs there too — a new test that logs a Warn/Error must declare it (`ExceptionVerification.ExpectedWarns(n)` / `ExpectedErrors(n)`).
- Releases: `.github/workflows/release.yml` builds the self-contained win-x64 package (console + tray app + UI, upstream `windows-core-x64` zip layout) and the Inno Setup installer on `windows-latest`. Push a `v{upstream}-antforge.{n}` tag (assembly version becomes `{upstream}.{n}`, e.g. `v5.0.0-antforge.180` -> `5.0.0.180`) or dispatch with `tag=<existing tag>`: files are attached to that tag's release, created as a **draft** if missing. Dispatch with no tag = test build, workflow artifact only. Smoke-test a build with `Sonarr.Console.exe -nobrowser -data=<scratch dir>` and a pre-made `config.xml` on a spare port.

## Localization
- Source strings: `src/NzbDrone.Core/Localization/en.json`
- Backend: `_localizationService.GetLocalizedString("KeyName")`
- Frontend: `import translate from 'Utilities/String/translate'` → `translate('KeyName')`

## Working Style

### Keep diffs focused
- One logical change per commit
- Avoid unrelated reformatting

### Planning sessions → write a spec
Whenever we do a planning session (plan mode), always write the finalised specification into `docs/` as a named document. This ensures we have a durable reference if context is lost or the session is interrupted.

### Update docs before committing
Before committing, check if `docs/`, `README.md` and `CLAUDE.md` need updating to reflect the changes (new features, architectural changes, etc.) and check whether a `docs/TODO.md` can be checked. If an entire TODO section is completed then move the section to Completed.md in the same folder.

### Compile/test locally after changes
1. Make a small, targeted change
2. Run tests/linting after each change
3. Only then commit/push

### Versioning convention

Tags follow the pattern `v{upstream}-antforge.{commit-count}`:

| Tag | Meaning |
|---|---|
| `v4.0.17-antforge.80` | 80 of our own commits, rooted in upstream v4.0.17 |
| `v4.0.18-antforge.95` | After cherry-picking from upstream v4.0.18 |

The upstream version part reflects which stable release we're aligned with. The `antforge.N` counter is the previous tag's N plus the commits since it: `git describe --tags --match 'v*-antforge.*' --abbrev=0` gives the last tag, `git rev-list --count <last-tag>..v5-develop` the increment. (The old `--not --remotes=upstream | wc -l` formula stopped working after the 2026-12 upstream sync — it returns ~5000.) Pushing the tag runs `release.yml`. When cherry-picking from a new upstream release, bump the upstream part.

### Documentation or commentary
Never use real TV show names. Always make up example ones.

## Code Review
See `docs/Spec-CodeReview.md` for the full review checklist and process.

## Planned Work
- **Code review**: Thorough review covering performance, security, best practices, reliability, robustness, and unit tests

## Git & Upstream

### Repository status
This is a **standalone repository** (detached from the GitHub fork of Sonarr/Sonarr). The `upstream` git remote is retained for cherry-picking useful commits. PRs are not sent upstream.

### Remotes
- `origin` → `The-Ant-Forge/Sonarr` (standalone)
- `upstream` → `Sonarr/Sonarr` (reference for cherry-picks)

### Incorporating upstream changes
Cherry-pick individual commits rather than merging/rebasing, as the histories have diverged.

```bash
git fetch upstream
git log HEAD..upstream/develop --oneline     # review new commits (upstream develop = v5)
git cherry-pick <sha>                         # pick what we need
```

Upstream's `.github/` (workflows, issue/PR templates, funding, labeler config) was removed on 2026-12-05: issues are disabled here and none of those workflows ran on this fork. When picking up upstream changes, resolve modify/delete conflicts under `.github/` with `git rm -r --ignore-unmatch .github`.

## Relationship to Radarr
Sonarr is the original *arr project (formerly NzbDrone). Radarr was forked from Sonarr for movies. Both share similar architecture, patterns, and the `NzbDrone.*` namespace. Radarr is at `D:\Dev\Radarr` on .NET 8; Sonarr is ahead on .NET 10.

## Releases
Before doing a release check that all primary documents are updated and current with respect to what you know of the changes made. This includes TODO.md, completed.md and readme.md (in the root). Then do a commit and push to capture those changes in the remote before starting the normal release procedure.

All releases should have a thorough description in markdown format. Descriptions should start with an intro paragraph giving a broad summary of changes, improvements and fixes then list in order:
1. New Features: What they are, how they work and what benefit they bring
2. Code improvements: What changes to existing feature or code was made and why
3. Bug fixes: What bugs were fixed and how
4. Anything else we want to say about this release
