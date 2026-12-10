# Tech Stack & Patterns

## Runtime & Language

| Item | Value |
|---|---|
| Language | C# (`LangVersion` latest, nullable reference types and implicit usings enabled) |
| Target framework | `net10.0` for all three projects, set once in `Directory.Build.props` |
| SDK | Pinned in `global.json` (10.0.x, roll-forward to the latest feature band); the `dotnet test` runner is `Microsoft.Testing.Platform` |
| Product / version | Set in `Directory.Build.props` (`Product`, `Version`) |
| Platforms | Windows, Linux, macOS |

## Projects

| Project | Output | Role |
|---|---|---|
| `SeriesOrganizer.Core` | Class library | UI-free logic. Builds with warnings as errors. References no Avalonia or WinForms assembly (guarded by a test). |
| `SeriesOrganizer.App` | `WinExe`, assembly name `SeriesOrganizer` | Avalonia desktop app. References Core. Compiled bindings are on by default. |
| `SeriesOrganizer.Tests` | `Exe` (xUnit v3) | References Core and App. Both product projects expose internals to it through `InternalsVisibleTo`. |

## Libraries

Versions are centrally managed in `Directory.Packages.props` (`ManagePackageVersionsCentrally`); the project files carry no versions.

| Package | Used by | Purpose |
|---|---|---|
| `Avalonia`, `Avalonia.Desktop`, `Avalonia.Themes.Fluent` | App | UI framework (Avalonia 12), platform backends, Fluent theme with Dark/Light variants |
| `Avalonia.Controls.DataGrid` | App | Tabular lists in all windows; its Fluent theme is included explicitly from `App.axaml` |
| `CommunityToolkit.Mvvm` | App | `ObservableObject`, `AsyncRelayCommand`, `RelayCommand` |
| `Avalonia.Headless.XUnit` | Tests | Headless window tests (`[AvaloniaFact]`) |
| `xunit.v3`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk` | Tests | Test framework and runner ; `xunit.v3` is deliberately held at 3.2.2 for compatibility with `Avalonia.Headless.XUnit` (see `constraints.md`, Testing) |

Core has no third-party dependencies; it uses `System.Text.Json` from the framework. The app has no dependency-injection container and no image or media libraries.

## Architectural Patterns

- **Core / App split.** All filesystem, recognition and persistence logic lives in Core as static services and small stateful classes with structured results. The App only orchestrates and renders. Core results carry typed reason codes and never localized text; the App turns them into messages.
- **MVVM with a hand-built composition root.** `AppServices` creates the long-lived services once (paths, settings store, series registry, theme, localization, window host, pickers, message and window services). View models take `AppServices` in their public constructor and delegate to an `internal` constructor that takes each collaborator separately, which is the seam the tests use.
- **View models free of Avalonia types.** Dialogs, pickers and window opening are reached through `IMessageService`, `IFolderPicker`, `IFilePicker`, `IWindowService` and `IPlatformInfo`; Avalonia implementations are registered in `AppServices`. Engines (scan, organize, copy, find/delete folders) are injectable delegates on the view models.
- **Injected, auto-saving registry.** `SeriesRegistry` is an ordinary instance over an `AppPaths`; every change is persisted immediately and raises `Changed`.
- **Background work with progress and cancellation.** Scan, organize, cleanup and copy run on a worker thread through `Task.Run`; progress travels through `IProgress<T>`, and cancellation through `CancellationToken` where the engine supports it.
- **Localization through an indexer binding.** `{loc:T Key}` binds to `LocalizationService`'s string indexer so text follows run-time language changes. Strings live in `Strings.resx` (English, neutral) plus the satellite catalogs `Strings.de.resx` and `Strings.fr.resx`; a missing translation falls back to English. Plurals use `{Key}_One` / `{Key}_Other` pairs, with the suffix chosen by `LanguageCatalog.PluralSuffix` (French treats 0 as singular). A modal Settings window changes language, theme and protected extensions.
- **Compiled bindings.** On by default; the `DataGrid` instances opt out locally (`x:CompileBindings="False"`) because their column bindings are untyped.

## Persistence

JSON files in `{ApplicationData}/SeriesOrganizer/`, resolved by `AppPaths` (the base directory is injectable): `settings.json` (`AppSettings`) and `series.json` (`SeriesRegistry.SeriesFile`). Both go through `JsonFileStore<T>`: camelCase, indented, comments and trailing commas tolerated on read, enums as camelCase strings, unknown top-level keys preserved, atomic write via temp file and replace. Format rules and failure handling are in [constraints.md](constraints.md).

## Build, Test and CI

- Build and test: `dotnet build -c Release` and `dotnet test -c Release` from the repository root (the solution is `SeriesOrganizer.sln`).
- Tests cover Core logic, view models (with fake services), localization, headless window smoke tests, native-menu wiring, and repository hygiene checks (solution contents, CI workflow, README terms).
- CI (`.github/workflows/ci.yml`, on every push and pull request):
  - `build-test` job on `ubuntu-latest`, `windows-latest` and `macos-latest`: Release build, then tests with `--no-build`.
  - `publish` job, after `build-test` succeeds: `dotnet publish SeriesOrganizer.App` self-contained, single file, no trimming, no AOT, for `win-x64`, `linux-x64`, `osx-arm64` and `osx-x64`, each uploaded as a `SeriesOrganizer-{rid}` artifact.
- Release (`.github/workflows/release.yml`, on a pushed version tag such as `2.0.0`, with or without a `v` prefix): `notes` job reads the topmost `dev-changelog.md` entry (heading `## v{VERSION} - {TITLE}`; fails if the version differs from the tag (ignoring a `v` prefix), the entry is marked WIP, or the body is empty); `build-test` (3 OSes); `publish` (same four runtime identifiers as CI, packed as `.zip` for Windows and `.tar.gz` otherwise); `release` creates the GitHub release with the changelog title and body and all four archives attached.
- macOS output is a bare executable, not an `.app` bundle. No code signing or notarisation is configured anywhere.
