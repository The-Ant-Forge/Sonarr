# TODO

## Known Issues

_6,656 unit tests passing as of 2026-12-01 (after upstream v5 sync Stage 1). One environment-dependent failure: `MoveFolder_should_rename_caseinsensitive_folder` (Common) — also fails on the pre-sync baseline on this machine._

## Upstream v5 Sync (`docs/Spec-Upstream-Sync-2026-12.md`)

- [x] Stage 1 — backend: 365 upstream commits applied on `upstream-sync-2026-12` (ledger: `docs/Upstream-Sync-2026-12-Ledger.tsv`)
- [x] Deploy Stage 1 to `D:\Apps\Sonarr` (2026-12-01; pre-deploy DB backup taken, removed after verification, DB migrated 230→241, Seerr's v3 calls smoke-tested via API)
- [x] Confirm a real request end-to-end from the Seerr UI (2026-12-01)
- [x] Stage 2 — adopt upstream frontend wholesale (Vite, react-query, v5 redesign) and re-port fork UI features (2026-12-01; deployed UI-only)
- [x] Merge `upstream-sync-2026-12` into `v5-develop`, tagged `v5.0.0-antforge.172` (2026-12-01)

### Resolved Issues

- ~~NLog 6.x / Moq Proxy (154 tests)~~ — Fixed in `1b7667316`: direct `new NLogLoggerProvider()` bypasses AutoMoqer
- ~~Korean & Æ Diacritics (2 tests)~~ — Fixed in `1b7667316`: FormC recomposition + Æ/æ ligature mappings
- ~~DryIoc Circular Dependency (8 tests)~~ — Fixed in `1b7667316`: `Lazy<ISeriesService>` in EpisodeService

## Deferred Major Upgrades

These are the only remaining items from the dependency audit (`docs/Spec-Dependency-Update.md`).
Each is a Very High effort project warranting its own spec document.

| Item | Effort | Files | Blocker | Notes |
|---|---|---|---|---|
| **FluentValidation 9→12** | Very High | 253+ | None | Mechanical: `RuleFor` API changes, validator registration |
| ~~**react-router 5→7**~~ | ~~Very High~~ | ~~Many~~ | — | **In progress** — see `docs/Spec-React-v7-Migration.md` (PR 1 of 2) |
| **React 18→19** | Very High | Many | After router | `react-window` v2 requires React 19 |
| **redux 4→5 / react-redux 7→9** | Very High | Many | Independent | Also affects `redux-actions`, `redux-thunk`, `reselect`, `redux-batched-actions`. Peer-warns under React 18. |

## Code Review Deferred Items

From the 2026-03-10 code review (`docs/spec-code-review-260310.md`):

- [ ] **TypeScript migration** (13.1) — 25+ JS files / 4,700+ LOC, opportunistic alongside redux migration
- [ ] **V5 API contract tests** (16.1) — prioritize highest-risk endpoints first
- [ ] **Full test coverage sprint** (8.2) — 73% of source files untested
- [ ] **Migration/recovery test suite** (19.2) — DB migration tests, backup/restore compatibility
- [ ] **Generic resource mapper** (3.3) — only if it unlocks a concrete fix
- [ ] **HostConfigResource split** (4.1) — high compatibility cost, defer
- [ ] **Lodash removal** (14.2) — replace when editing those files
- [ ] **jQuery removal** (14.3) — replace with fetch when touching
- [x] **Drop legacy browser shims & polyfills** — Removed `polyfills.js` (console shims + Object.groupBy), `core-js`, `@juggle/resize-observer`, `Shims` resolve path. Tightened browserslist to drop Firefox ESR 115 and Opera Mini. Disabled Babel `useBuiltIns`.
- [x] **Dependency removal sprint** — Removed 8 more packages (`copy-to-clipboard`, `react-text-truncate`, `react-lazyload`, `jdu`, `qs`, `stacktrace-js`, `use-debounce`, `react-measure`) + 3 `@types` packages. All replaced with native browser APIs or custom hooks.

## Release Infrastructure

- [x] **GitHub Actions release workflow** — `.github/workflows/release.yml` (2026-12-05): tag push or
  dispatch builds the self-contained win-x64 zip (`Sonarr.<version>.windows-core-x64.zip` + `.sha256`) and
  the Inno Setup installer, stamps the assembly version from the tag, attaches to the release (draft if
  missing). Smoke-tested from a CI artifact. Follow-ups: first real release should be cut from a `v5.0.0-antforge.N`
  tag (the only existing release is the old v4 line); other platforms (linux/macOS) not built.
- [x] **Declare expected logs in tests** — all 42 undeclared Warn/Error logs reviewed (2026-12-05); every one is
  legitimate behaviour for its scenario and is now declared with `ExpectedWarns`/`ExpectedErrors`. CI is back on `-c Debug`.
  Design note (not a bug, worth a decision): the generated initial password, the password-reset token
  (`Auth-ResetRequested`) are written in plaintext to the Warn-level `Auth` log by design — the log is the
  out-of-band channel. Anyone with log/log-DB read access can use them while they are valid.
  **Decided 2026-12-05: keep upstream's behaviour.** Both log lines are upstream code (Sonarr/Sonarr `develop`),
  not ours, and the log is the *only* channel the reset token is delivered on, so removing it breaks password
  reset. Reading the logs already needs filesystem or admin access to the box, the token is single-use and lives
  15 minutes, and diverging would add a merge conflict on every upstream sync.

## Other Planned Work

- [x] Code review spec (see `docs/spec-code-review-260310.md`)
- [x] Code review implementation (Lanes A → B → C per spec) — All 3 lanes complete (8+14+11 = 33 items)
- [x] Unmonitor feature refinements — Renamed to `UnmonitorOnDownload` with new DB key, simplified to unconditional unmonitor, single DB write, spec updated. Extended to handle existing files on series add and auto-unmonitor completed ended series.
- [x] Deploy script testing with `bin/` directory layout — Deployed successfully, stale flat-layout cleanup verified
- [x] Media info import fixes — Fixed VideoFileInfoReader dropping audio/subtitle streams without language tags; added null guards in MediaInfoFormatter
- [x] WhereBuilder and ParsingService null ref fixes — SQLite bare boolean crash and null series dereference
- [ ] **Test fixtures for new features** — `HandleEpisodeFileAddedFixture`, `RefreshSeriesService` monitored-only tests, `DiskScanService.Execute` tests
- [ ] **Second code review items** — see `docs/Code-Review-260313.md` Lane D (deferred test coverage)
