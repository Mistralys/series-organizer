# Synthesis: Series Organizer Cross-Platform - MS01 Foundation

### Outcome Summary

Series Organizer was rebuilt from a Windows-only WinForms app into a cross-platform Avalonia 12 / .NET 10 solution (Core, App, Tests) with all 15 work packages complete and all stages passing, and the legacy project deleted. The logic now lives in a UI-free tested Core library, the robocopy shell-out is replaced by a managed copier, persistence moved to per-user JSON, and series import/export, localization, a dark default theme and a three-OS CI build/test/publish workflow were added. The final solution builds with 0 warnings and passes 263 tests on Linux; Windows and macOS CI legs, real macOS menu rendering and an actual visible-window start were never verified, and old WinForms settings are deliberately not migrated.

### Metrics

- Work packages: 15/15 COMPLETE; 15/15 with all active pipeline stages PASS; no failed pipelines, no rework.
- Tests (final, WP-015 QA): 263 passed, 0 failed (`dotnet test -c Release`); Release build 0 warnings, 0 errors. Growth: 3 (WP-001), 34, 123, 146, 170, 202, 218, 236, 250, 263.
- Security audits (WP-004, 005, 006, 007): 0 Critical/High/Medium findings; only Low/Info hardening observations.
- Code reviews: 0 blocking, 0 fix-forward in every WP.
- Coverage percentage: not measured. Exit gate baseline was empty (the base commit's legacy solution does not build on Linux).
- Verified only on Linux with SDK 10.0.405 from a session scratchpad install (no system dotnet on the host).

### Strategic Recommendations

- Package pin: xunit.v3 is pinned to 3.2.2 because 4.0.4 breaks `Avalonia.Headless.XUnit` 12.2.1 discovery (MissingMethodException). `global.json` opts into the Microsoft.Testing.Platform runner, which the .NET 10 SDK requires with xunit.v3. Revisit when the headless package supports xunit.v3 4.x.
- Localization: Avalonia indexer bindings only refresh on a `PropertyChanged` of `Item[]`, so `LocalizationService` raises both the empty name and `Item[]`. The single-NativeMenu approach with `{loc:T}` headers worked headless; no fallback was needed.
- Reusable destructive-path pattern: one `IsBusy` flag set before the first `await`, internal delegate seams (`FindFunc`/`DeleteFunc`), and a single two-option confirmation with Cancel as default (CleanupViewModel).
- Shared storage protocol: one generic `JsonFileStore<T>` (typed TryRead, corrupt-backup, never overwrite unreadable, atomic save, unknown-key preservation) serves settings, series and import/export.
- Fail-safe cleaner: unreadable folders count as non-empty, symlinks are not followed, and protected files flag a folder rather than hiding it.
- Release: v2.0.0 is a WIP entry in `dev-changelog.md`; no git tags exist. Tagging and releasing is a user action. The changelog curator could not run, so the Release Engineer edited the changelog directly.

### Code Insights

**Developer**
- WP-002: `Episode.TrailingParts` is a settable `List<string>`; consider init-only. `EmptyFolder.RelativePath` is case-sensitive on Linux and returns `Name` for the root itself (behaviour change).
- WP-005: `SeriesValidator` does not reject Windows reserved device names (CON, NUL, COM1...); unknown-key preservation is top-level only.
- WP-007: the destination-inside-source check is lexical only; a destination reaching the source via symlink is not detected.
- WP-008: `AppServices` exposes the concrete `AvaloniaWindowService`; consider a registry interface.
- WP-010: `MainWindow.OnOpened` is async void without try/catch; scan and organize delegate exceptions are not caught.
- WP-011/012: window registration is inline in `App.axaml.cs`; extract a `RegisterWindows` helper. DataGrids use `x:CompileBindings=False`.
- WP-013: `CopyButtonText` and the Cleanup status line do not refresh on live language switch.
- WP-014: Avalonia publishes Skia/HarfBuzz native libs beside the single-file exe; consider `IncludeNativeLibrariesForSelfExtract=true`.

**QA**
- Windows/macOS CI legs cannot be verified locally; the first push will confirm.
- Coverage gaps: real pickers and `AvaloniaWindowService` untested; no test for the Series save-failure path, the unreadable import reason or an unwritable export; `Copy_Issue_{code}` keys are built dynamically with no enum-to-resx test; `LiveSwitchTests` share static `LocalizationService.Current` with no `CollectionDefinition(DisableParallelization)`.
- WP-015 QA: the hygiene test checks README stale terms only; AGENTS.md and manifests are not covered.

**Security Auditor**
- No size cap on the series import file; Windows reserved device names accepted; path containment on series name, delete-time revalidation and a move race recorded as Low/Info.

**Reviewer**
- Gold nugget: the CleanupViewModel pattern above.
- `FormatPlural` uses `count == 1`, which is wrong for French zero.
- Duplicated `SeriesEntry` projection in `SeriesRegistry.CreateSnapshot` and `CommitOrRollback`; `MediaExtensions` backing arrays are castable.
- Many xUnit1051 warnings (missing `TestContext.Current.CancellationToken`) across older tests.

**Release Engineer / Documentation**
- Breaking change: settings and registry moved to per-user JSON with no migration from the old app.
- Gotchas recorded in constraints.md: matched-series files without a valid episode token vanish from both lists; the Series window takes one alias; settings saves in view models lack error handling.
- No UI to change language, theme or `CleanupProtectedExtensions`; only `settings.json` editing. Only English resources exist.

### Deferred & Follow-Up Items

| Type | Source / Agent | Item | Priority / rationale |
|---|---|---|---|
| Deferred | WP-004, WP-012 / Planner | "Delete the others" option (Held/Safe partition with a three-option question) | Rejected to avoid a destructive-path state machine |
| Deferred | WP-011 / Planner | Multi-alias editor in the Series window | Parity first; model and import/export already allow several aliases |
| Deferred | WP-005, WP-006 / QA, Security | Reject Windows reserved device names in `SeriesValidator` | Low |
| Deferred | WP-006 / Security | Size cap on series import file | Low |
| Deferred | WP-004 / Security | Path containment on series name, delete-time revalidation, move race | Low/Info |
| Deferred | WP-007 / Developer, Security | Symlink-aware destination-inside-source check; file-symlink handling | Low |
| Deferred | WP-010, WP-012 / QA, Reviewer | Catch and localize errors from scan, organize, delete and window openers; guard async void `OnOpened` | Low-medium |
| Deferred | WP-009 / Reviewer | French zero plural handling in `FormatPlural` | Low; needed before French translation |
| Deferred | WP-009, WP-013 / QA | `CollectionDefinition(DisableParallelization)` for "Localization"; test that every `CopyIssueCode` has a resx string; widen completeness scan beyond Views/ | Low |
| Deferred | WP-013, WP-012 / Developer | Live re-localization of `CopyButtonText` and Cleanup status line | Low |
| Deferred | WP-011, WP-012 / Reviewer | `RegisterWindows` helper; typed DataGrid column bindings | Low |
| Deferred | WP-015 / QA | Extend hygiene tests to AGENTS.md and manifest docs | Medium |
| Deferred | WP-001, WP-004, WP-008 / Developer | Fix xUnit1051 warnings; drop redundant Microsoft.NET.Test.Sdk / xunit.runner.visualstudio if desired | Low |
| Deferred | WP-014 / Developer, QA | Embed native libs in the single-file publish | Low |
| Deferred | WP-014, WP-015 / Documentation | Root README download/run instructions for publish artefacts after release | Low |
| Out-of-scope | WP-014 / Planner | Signing, `.app` bundling, packages and installers | Beyond this plan |
| Out-of-scope | WP-015 / Planner | Migration of old WinForms settings and series list | User decision: no migration |
| Out-of-scope | WP-014 / Release Engineer | Tagging and releasing v2.0.0; finalizing the WIP changelog | User action |
| Out-of-scope | WP-015 / Documentation | UI for language, theme and protected-extension settings; non-English translations | Planned for MS02 |
| Follow-up | WP-001 / QA | Confirm Windows/macOS CI legs on first push; human check of real macOS native menu and a visible-window start | Not verifiable by agents |

### Next Steps

- Push the branch and confirm the three-OS `build-test` and four-RID `publish` jobs pass on real runners; install the .NET 10 SDK system-wide on the dev host.
- Manually check on Windows and macOS: window start, icon, native macOS menu bar, dark theme, Gatekeeper and SmartScreen behaviour for unsigned binaries.
- Tag and release v2.0.0 and finalize the WIP changelog entry.
- Plan MS02: Settings UI (language, theme, protected extensions), real translations (de, fr) including plural rules, and the hardening items listed above.
- Re-run the Knowledge Archiver and Task Curator only if the dispatches below did not run (see project comments).
