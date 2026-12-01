# Spec: Upstream Sync to Sonarr v5 (December 2026)

## Goal

Reach parity with `upstream/develop` (Sonarr v5 beta, `v5.0.0.3041`, 2026-11-22) while keeping all
Ant Forge fork features. Work happens on branch `upstream-sync-2026-12`, cut from `v5-develop` @ `fcf14cbbd`.

## Background

- Upstream reorganised its branches: `develop` is now the v5 line, `v4-develop`/`main` is v4 stable
  (`v4.0.20`). `upstream/v5-develop` (what we tracked previously) is frozen since 2026-05.
- Merge base with `upstream/develop`: `01c7d06da` (2026-03-08). Last sweep: 2026-05-27.
- 599 upstream commits are not patch-equivalent to anything on our branch. 21 of those were applied in the May
  sweep with modifications (matching subject) and are treated as already applied.

| Class | Meaning | Count |
|---|---|---|
| B  | touches `src/` only (plus root build files) | 277 |
| M  | touches `src/` and `frontend/` | 95 |
| F  | frontend only | 196 |
| CI | `.github/`, devcontainer, docs only | 28 |
| O  | other root files | 3 |

## Strategy

### Stage 1 — Backend (B + M + O commits, chronological)

Each commit is cherry-picked with `-x` (so future sweeps can trace provenance), then the frontend paths
(`frontend/`, `package.json`, `yarn.lock`, root JS/TS configs) and `.github/` are reverted before committing.
The commit keeps its original author and message, with a trailer noting that the frontend part was deferred.

- `src/NzbDrone.Core/Localization/Core/*.json` (non-`en`) conflicts: take upstream.
- Empty result (already applied): skipped and recorded.
- Any other conflict: resolved by hand, preserving fork behaviour, and noted in the ledger.
- Checkpoint builds use `-p:NuGetAudit=false` until upstream's ImageSharp/Pkcs advisory fixes land
  (our baseline currently fails `NU1902/NU1903` as warnings-as-errors). The final Stage 1 build runs with audit on.
- Unit tests run at checkpoints (~every 50 commits) and at the end of the stage.

**Interim risk:** after Stage 1 the old frontend runs against a newer backend. Known API-shape changes
(settings no longer return secrets, series URLs by ID, legacy `SeasonNumber` removed, audio codec id dropped)
may break pieces of the old UI. Stage 1 ends with a UI smoke test; breakages are either patched minimally
or accepted and listed, since Stage 2 replaces the frontend.

### Stage 2 — Frontend (wholesale adoption)

Cherry-picking ~290 frontend commits through the Redux removal, Vite migration and v5 redesign is not
tractable. Instead:

1. Replace `frontend/`, `package.json`, `yarn.lock` and root frontend configs with upstream's at the synced commit.
2. Re-port each fork frontend feature onto the new UI (react-query, Vite, `.module.css`, dnd-kit), one commit per
   feature. Fork features are inventoried from `git log v5-develop --not --remotes=upstream -- frontend/`.
3. Drop fork features that upstream now covers natively (e.g. Wanted Missing custom filters vs our
   Special Seasons filter) — decided per feature.
4. Toolchain: re-apply pnpm/cooldown policy decisions as needed (upstream uses Yarn 1).

#### Stage 2 outcome (2026-12-01)

- `92a2e57328` — `frontend/`, `package.json`, `yarn.lock`, `vite.config.ts`, `index.html` replaced with
  `upstream/develop`; our ESLint 9 flat config dropped for upstream's `frontend/.eslintrc.cjs`. Installed with
  `yarn install --frozen-lockfile --ignore-scripts` (upstream lockfile last changed 2026-10-11, outside the
  7-day cooldown). All 185 `stage2` ledger rows are covered by this replacement.
- Toolchain decision: **stay on Yarn 1** (upstream's `packageManager` pin). Switching to pnpm would make
  `package.json`/lockfile diverge on every future sync; the frozen lockfile already prevents new resolution.
- Fork frontend commits: 33 were earlier upstream cherry-picks (already in the new UI, incl. Special Seasons
  filter). Re-ported:
  - `bcbcb4fb13` Media Management: *Unmonitor on Download*, *Refresh Monitored Series Only*
  - `06fb26d952` Quality profile *Copy sizes to all qualities below*
  - Quality profile size slider: 0–100 MiB/min range, 1.5 curve, 0.1 MiB ordering gap (re-added at user request — 1080p x265 sits at 7–14 MiB/min)
- Dropped (upstream equivalent or not worth the divergence): dependency removals (jQuery, polyfills,
  react-custom-scrollbars-2, redux-localstorage, mobile-detect …), ESLint 9/Prettier 3/Stylelint 17,
  `@sentry/browser` 10, size-editor input debounce (upstream now clamps on blur), grouped-quality size fix and
  `SeriesSearchInput` fix (fixed upstream), SignalR debug-log redaction, init-failure guard, Twitter link removal.
- Interim (pre-Stage-2) fixes `e046cbbfef`, `c9dbdf7768` brought forward upstream frontend for v5 contract
  changes (queue `seasons`, parse `seasonNumbers`, queue `removalMethod`/`blocklistMethod`); superseded by the
  wholesale replacement.

### Out of scope

- CI-only commits (`.github/` workflows, issue/PR automation): this is a standalone repo and upstream's
  automation (auto-closing PRs, deploy jobs) must not run here.

## Verification

- `git diff upstream/develop -- src/` at the end of Stage 1 shows only fork changes.
- Unit test totals vs baseline: Core 5035 passed, Common 570 passed + 1 environment-dependent failure
  (`MoveFolder_should_rename_caseinsensitive_folder`, pre-existing).
- Deploy to `D:\Apps\Sonarr` and smoke-test after each stage.

## Ledger

See `docs/Upstream-Sync-2026-12-Ledger.tsv` — one row per upstream commit with class and outcome.
