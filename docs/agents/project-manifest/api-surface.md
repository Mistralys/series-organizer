# API Surface — Type Map

A map of what each type is for and where it lives. Signatures, parameters and members are deliberately not listed: the defining file and its doc comments are authoritative. Behaviour that surprises callers is noted here because nothing else tells them.

## SeriesOrganizer.Core

### Models (`Models/`)

| Type | Role |
|---|---|
| `Episode` | A recognised episode file: series name, season, episode, source path and the trailing name parts. Computes the pretty file name and the target path `{target}/{Name}/S{nn}/{File}` using the platform path separator. |
| `KnownSeries` | A registered series: name plus the aliases the user configured. `Aliases` is the effective list (falls back to the lower-cased name when none are configured); `ConfiguredAliases` is the persisted list. |
| `EmptyFolder` | A cleanup candidate: path, root, relative path and the protected files found below it. A data holder; deletion is done by `FolderCleaner`. |

### Media (`Media/`)

| Type | Role |
|---|---|
| `MediaExtensions` | The single home of the extension lists: video extensions, preserved extensions (kept; they make a folder non-empty) and the default protected extensions for cleanup. Comparison is case-insensitive and tolerant of a leading dot. `NormalizeExtension(string?)` is the one public normalisation rule (trim, strip leading dots, lower-case invariant, null becomes empty); the lookups and `AppSettings.CleanupProtectedExtensions` both use it. |
| `ExtensionListParser` | Static parser for free-text extension lists. `Parse(string?)` splits on commas, semicolons and whitespace, normalises via `MediaExtensions.NormalizeExtension`, de-duplicates, and returns an `ExtensionListParseResult`. A token is valid only when the normalised form is 1-16 ASCII letters, digits, `-` or `_`. `Format(IEnumerable<string>)` gives comma-separated display text that round-trips through `Parse`. |
| `ExtensionListParseResult` | Record returned by `Parse`: `Extensions` (valid, normalised, distinct, input order) and `Invalid` (rejected tokens exactly as written, e.g. `a/b`, `a.b`, over 16 characters, dots only). |

### Scanning (`Scanning/`)

| Type | Role |
|---|---|
| `EpisodeScanner` | Static. Recursively enumerates video files below a root, recognises the series and parses season and episode. Returns a `ScanResult`; problems are `ScanIssue` codes, not exceptions. Honours a cancellation token. |
| `SeriesMatcher` | Static. Normalises a file name (dots become spaces, lower case), finds the first matching series and alias on word boundaries, and strips aliases from the text. |
| `ScanResult`, `ScanIssue`, `ScanIssueCode` | Episodes, unrecognised file paths and issues of one scan. The scan time is added by the caller. |

### Organizing (`Organizing/`)

| Type | Role |
|---|---|
| `LibraryOrganizer` | Static. Moves episodes into the target layout. Existing targets are never overwritten (reported as skipped); a failing file is reported and the run continues. Cancellation is checked between files. |
| `OrganizeResult`, `OrganizeEntry`, `OrganizeStatus`, `OrganizeProgress` | Per-file outcome (`Moved`, `Skipped`, `Failed`), aggregated views and counts, and the progress notification. |

### Cleanup (`Cleanup/`)

| Type | Role |
|---|---|
| `FolderCleaner` | Static. `FindEmptyFolders` lists folders without video or preserved files at any depth (bottom-up, root never listed) and records protected files per folder; `Delete` removes the given folders recursively and collects failures. |
| `CleanupResult`, `CleanupFailure` | Deleted folders and per-folder failures. A folder already gone with its parent counts as deleted. |

### Copying (`Copying/`)

| Type | Role |
|---|---|
| `LibraryCopier` | Static. Mirrors a folder tree into a destination: recursive, empty folders included, up-to-date files skipped, nothing deleted from the destination. Up to date means equal size and a timestamp within `TimestampTolerance`. Preserves the source's last-write time. |
| `CopyResult`, `CopyIssueCode`, `CopyError`, `CopyProgress` | Outcome, rejection reasons (raised before anything is written), per-file errors, and progress after each file. |

### Storage (`Storage/`)

| Type | Role |
|---|---|
| `AppPaths` | Resolves the per-user config directory and the two file paths. The base directory is injectable. |
| `JsonFileStore<T>` | Tolerant load (absent, corrupt, unreadable each have a defined outcome) and atomic save of one JSON object. `TryRead` is side-effect free; `Load` renames a corrupt file aside; `Save` returns false and writes nothing when the file was unreadable at load. Also defines `LoadIssue`, `JsonReadStatus`, `JsonReadResult<T>`. |
| `AppSettings`, `ThemeMode` | The `settings.json` document: last root, target and copy-to folders, theme (default dark), language (null means system), cleanup protected extensions (null means built-in defaults). Unknown keys are retained. |
| `SettingsStore` | Loads `AppSettings` once and saves on request. Saving does nothing (returns false) after an unreadable load. Callers mutate `Settings` and call `Save()` themselves. |
| `SeriesRegistry` | The injected, auto-saving list of known series, backed by `series.json`. `Add`, `AddRange` and `Remove` save immediately, roll back the in-memory change when saving throws, and raise `Changed`. Does not validate; callers use `SeriesValidator`. Nested `SeriesFile` and `SeriesEntry` define the document format. |
| `SeriesValidator`, `SeriesValidationResult`, `SeriesValidationCode` | Validates a new name and alias against naming rules and the existing series. |
| `SeriesListFile` | Static. `Export` writes the registry as a `series.json`-format file; `Import` (also accepts the Series Manager's bare-array `series.json`, names only) validates every entry, adds the valid ones with a single save and returns an `ImportReport`. |
| `ImportReport`, `InvalidImportEntry` | Added names, skipped duplicates, skipped alias conflicts, invalid entries. |
| `SeriesListFileException`, `SeriesListFileFailure` | Why a whole import file was unusable: missing, unreadable, malformed, unsupported version. |

`CoreAssembly` (root) only exposes the assembly for tests.

## SeriesOrganizer.App

### Composition and entry (`Program.cs`, `App.axaml.cs`, `AppServices.cs`)

| Type | Role |
|---|---|
| `Program` | Entry point; takes the single-instance lock before Avalonia starts (a second launch notifies the first and exits; `SERIESORGANIZER_ALLOW_MULTIPLE=1` disables the guard). `BuildAvaloniaApp` configures the Avalonia app builder (platform detection, trace logging). |
| `App` | Loads the theme styles, applies the stored theme, registers the four secondary windows with the window service and creates the main window. Exposes the services statically as `App.Services`. |
| `AppServices` | The composition root; holds every long-lived service, including `DesktopIntegration`. `Create` accepts an optional `AppPaths` so tests can redirect storage, and an optional `osCulture` provider (passed to `LocalizationService`) so tests can pin the language without writing settings. Also assigns `LocalizationService.Current`. |

### Services (`Services/`)

| Type | Role |
|---|---|
| `IMessageService` / `AvaloniaMessageService` | Information and confirmation dialogs through `MessageDialog`. Confirmation defaults to Cancel. |
| `IFolderPicker` / `AvaloniaFolderPicker` | Folder selection; returns null when cancelled. |
| `IFilePicker` / `AvaloniaFilePicker` | Open and save file selection; returns null when cancelled. |
| `IWindowService` / `AvaloniaWindowService` | Opens the Series and Unrecognized windows non-modally and the Cleanup, Copy and Settings windows modally, closes the main window, and shows generic dialogs by view-model type. Factories are registered by `WindowKind` or view-model type. |
| `WindowHost`, `WindowKind` | Holds the main window (owner of dialogs and storage provider) and enumerates the openable windows. |
| `IPlatformInfo` / `PlatformInfo` | Platform facts for view models; currently only whether the OS is macOS. |
| `IDesktopIntegration` / `LinuxDesktopIntegration` / `UnsupportedDesktopIntegration` | Registers the running app as a per-user Linux launcher (Setup menu). `IsSupported`, `IsRegistered`, `Register()` and `Unregister()` return a `DesktopRegistrationResult` (success, entry path, error text) and never throw for I/O failures. `LinuxDesktopIntegration` takes the executable path, the XDG data home and an icon-stream factory, so tests use a temporary directory; it writes `applications/series-organizer.desktop` and `icons/hicolor/256x256/apps/series-organizer.png` atomically. `CreateForCurrentProcess` yields the unsupported variant off Linux, under Flatpak (`FLATPAK_ID`) or Snap (`SNAP`), and when started through the `dotnet` host; it prefers `APPIMAGE` over `Environment.ProcessPath`. |
| `SingleInstanceGuard` | One running instance per user. `TryAcquire` takes an exclusive lock on a file (released by the OS on exit or crash; fails open, returning true, when the file cannot be created). A refused instance calls `NotifyExisting`, which sends one byte over a per-user named pipe (name derived from the lock path); the first instance's `StartListening` callback runs once per request on a background thread. Avalonia-free. `WindowHost.BringToFront` restores and activates the topmost owned window or the main window. |
| `DesktopEntry` | Static, pure: builds the Desktop Entry text and applies the spec's escaping (`EscapeString`, `EscapeExec`: quoted `Exec`, `%` doubled). Rejects control characters. |
| `ThemeService` | Maps `ThemeMode` to an Avalonia theme variant, applies it at start-up, and `SetTheme` applies a new mode in memory then persists it, returning whether the settings were saved. Used by the Settings window. |

### Localization (`Localization/`)

| Type | Role |
|---|---|
| `LocalizationService` | Resolves the language (setting, then OS language, then English), serves strings and plural forms by key, raises change notifications on language switch. `SetLanguage(code)` (null means automatic) applies in memory, persists and returns whether saving succeeded. A missing key yields `[key]`. Supported codes and plural selection come from `LanguageCatalog`. |
| `LanguageCatalog` | The single registry of supported languages: `LanguageInfo` records (code, native name, `PluralRule`) for `en`, `de` and `fr`, `Find` by code (trimmed, case-insensitive), `Codes`, and `PluralSuffix(language, count)` returning `One` or `Other`. English and German use `One` only for 1; French uses it for 0 and 1; an unknown language uses the English rule. |
| `TExtension` | The `{loc:T Key}` XAML markup extension: a one-way binding to the service indexer. |
| `Strings.resx`, `Strings.de.resx`, `Strings.fr.resx` | The string catalogs: English (neutral fallback), German and French. The latter two build as satellite resources; a key missing from a translation falls back to English. |

### View models (`ViewModels/`)

| Type | Role |
|---|---|
| `ViewModelBase` | Base class over `ObservableObject`. |
| `MainViewModel` | Root and target folder (persisted on change), scan, organize, and the entry points for copy, cleanup, series and unrecognized. Command availability derives from busy state, scan state and folder values. Exposes `RegisterAppCommand` / `UnregisterAppCommand` and `ShowSetupMenu` for the Setup menu (flow 10). Reports load issues of the settings and series files once at start-up. Rescans after organize, and after the series list changed. |
| `SeriesViewModel`, `SeriesRow` | Series list sorted by name, add with validation, delete, import and export. Reloads whenever the registry changes. |
| `CleanupViewModel`, `CleanupRow` | Searches the last root folder for empty folders, flags those holding protected files, deletes all with one confirmation when any flagged folder exists. |
| `CopyViewModel` | Mirrors the target library to a chosen folder with progress. One command starts the copy and cancels a running one. Clears a stored destination that no longer exists. |
| `SettingsViewModel`, `LanguageOption`, `ThemeOption` | Logic of the modal Settings window (`SettingsWindow`, opened by `MainViewModel.SettingsCommand`). Language (Automatic, then each catalog language) and theme (Dark, Light, System) apply and persist on selection through `LocalizationService.SetLanguage` (Automatic passes null) and the theme service; a false result sets a localized not-saved status ("unreadable" when `SettingsStore.LoadIssue` is `Unreadable`, otherwise "could not be saved"). The option objects are built once and their `Label` raises `PropertyChanged` on a language change, with a re-entrancy guard so refreshes never re-apply a choice. Protected extensions are edited as comma-separated text and only saved through Apply or Reset. Disposable; unsubscribes from the localization service. |
| `UnrecognizedViewModel`, `UnrecognizedRow` | Read-only list of the unrecognised file paths. |

### Views (`Views/`)

`MainWindow`, `SeriesWindow`, `CleanupWindow`, `CopyWindow`, `SettingsWindow` (File → Settings, bound to `SettingsViewModel`), `UnrecognizedWindow` and `MessageDialog` are `.axaml` windows with thin code-behind (start-up hooks, close requests, disposing the view model). `MessageDialog` returns true only through its confirm or OK button; Escape and the window close button yield false.

## Surprises for Callers

- `EpisodeScanner.Scan` can recognise a series and still yield neither an episode nor an unrecognised entry, when no valid season/episode token is found. See [constraints.md](constraints.md).
- `SettingsStore.Settings` is a plain mutable object; nothing is persisted until `Save()` is called. `SeriesRegistry` is the opposite and persists on every change.
- `LocalizationService.SetLanguage` and `ThemeService.SetTheme` apply the choice in memory first, then persist it, and return `true` only when the settings were saved. A false result means the choice lasts for the session only; neither method throws for these failures or reverts the choice. `SetLanguage` raises no notifications when the resolved culture is unchanged.
- Settings saves for folder changes in the view models are not wrapped in error handling; a write failure surfaces as an `IOException` or `UnauthorizedAccessException`. Only series registry changes are caught and reported (the Settings window reports its own save failures in its status line).
