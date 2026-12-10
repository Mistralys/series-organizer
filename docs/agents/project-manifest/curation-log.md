# Curation Log

Why this manifest looks the way it does, and when it was last verified.
Read freely — Standing Decisions explains the deliberate gaps and conventions.
Written by the Manifest Curator only; no other agent edits this file.

## Standing Decisions

| Date | Decision | Rationale |
|---|---|---|

## History

### 2026-12-09 · Update · Curator (version not stated in the persona)

**Scope:** `README.md`, `tech-stack.md`, `file-tree.md`, `api-surface.md`, `data-flows.md`, `constraints.md`, and this log. All six documents were rewritten against `SeriesOrganizer.Core`, `SeriesOrganizer.App` and `SeriesOrganizer.Tests`. The reverted-decision search, the changed-code intersection and the adjacent-document check were not run; the requester excluded `AGENTS.md` and the root `README.md`, and the manifest was re-derived from the source rather than diffed.
**Commit:** `7201607` (last commit; the working tree holds uncommitted changes: the three projects, CI workflow, build props and the deleted WinForms project are not committed yet).
**Changes:** Removed all WinForms-era content (forms, `GetInstance` singleton, `Settings.Default`, ObjectListView, robocopy, `packages.config`/net452, "Windows only", "no tests/no CI", legacy file-tree and API sections, legacy flows, "in progress"/"legacy" wording). Described the current solution: three projects, central package management, JSON persistence with the auto-saving injected registry, localization, theme, native menu, cleanup safeguard, copy, series import/export, tests and CI. Added this log and linked it from `README.md`. Corrected a Core fact the old text did not state: a matched series without a valid episode token is dropped from both lists.
**Notes:** `api-surface.md` was kept as a type map (roles and surprises, no signatures) because the caller asked for the six existing documents to be updated; the user has not ruled on retiring it, so no Standing Decision was recorded. Findings carried to the owners: `AGENTS.md` still lists the retired document layout and WinForms facts (Project Stats, failure protocol, maintenance rules) — AGENTS.md Curator; the root `README.md` was not read for drift this pass. Verified outcomes of earlier plan decisions: DataGrid theme is included in `App.axaml`; only `Strings.resx` (English) exists, so `de` and `fr` fall back to English; the menu is one `NativeMenu` plus a `NativeMenuBar`, with Exit hidden on macOS. Not verifiable from source: whether directory-link handling in `EpisodeScanner`'s recursive enumeration matches the cleanup and copy rule, and runtime behaviour on macOS and Linux.
