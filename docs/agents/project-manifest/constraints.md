# Constraints & Conventions

The rules below are binding. The sentences that introduce each section only explain why the section exists; the bullet points are the conventions.

## Platform and Project Layout

The application targets Windows, Linux and macOS from one code base. Core is where portability is enforced, because the App follows from it.

- Keep `SeriesOrganizer.Core` free of UI references: no Avalonia and no WinForms assembly, and no Windows-specific literals (backslash path literals, `cmd.exe`, external copy tools). Tests assert this.
- Build every path with `Path.Combine` and the other `System.IO.Path` members. Never hard-code a separator.
- Keep the solution to the three projects `SeriesOrganizer.Core`, `SeriesOrganizer.App` and `SeriesOrganizer.Tests`. Do not reintroduce a WinForms project; a hygiene test fails when a `SeriesOrganizer/` folder exists at the root.
- Declare NuGet versions only in `Directory.Packages.props`. Project files reference packages without versions.
- Keep the target framework and the product version in `Directory.Build.props`.
- Core builds with warnings as errors; fix warnings instead of suppressing them.
- Keep the root `README.md` free of wording that describes the retired WinForms-era application (a Windows-only claim, its external copy tool and its list-view library); a hygiene test checks the exact terms.

## Threading and I/O

Core services are synchronous and thread-agnostic; the App decides where they run.

- Run scan, organize, cleanup search, cleanup delete and copy through `Task.Run`, never on the UI thread.
- Set the busy or running flag before the first `await` of a command, so a second invocation cannot start while one is in flight.
- Report progress through `IProgress<T>` and honour `CancellationToken` in long-running Core operations. Cancellation is checked between files, so the current file always completes.
- Treat `IOException` and `UnauthorizedAccessException` as expected outcomes in Core: collect them per item in the result object and continue, rather than throwing.

## Core Results Carry No Text

- Return typed codes and data from Core (`ScanIssueCode`, `CopyIssueCode`, `SeriesValidationCode`, `SeriesListFileFailure`, `OrganizeStatus`). Do not put localized or display text in Core.
- Translate codes into messages in the view models, through `LocalizationService`.

## Persistence

Settings and series are JSON files in `{ApplicationData}/SeriesOrganizer/` (`settings.json`, `series.json`), located through `AppPaths`.

- Obtain `SeriesRegistry` and `SettingsStore` from `AppServices`; construct them directly only in tests, over an `AppPaths` pointing at a temporary directory. There is no singleton.
- Never call a save method after `SeriesRegistry.Add`, `AddRange` or `Remove`; they save by themselves and roll back the in-memory change when the save throws.
- Call `SettingsStore.Save()` after changing `Settings`; it does not save automatically.
- Write JSON only through `JsonFileStore<T>`, which writes to a temporary file and replaces the target atomically. Do not write these files with plain `File.WriteAllText`.
- Treat a corrupt file as recoverable: it is renamed to `{file}.corrupt-{UTC timestamp}` and defaults are used. Treat an unreadable file as untouchable: defaults are used and saving is disabled for that store for the session, so the file is never overwritten.
- Keep one instance per user: `Program.Main` takes an exclusive lock on `{ApplicationData}/SeriesOrganizer/instance.lock` through `SingleInstanceGuard` before anything else loads, because two instances would overwrite each other's `settings.json` and `series.json`. A later launch asks the first instance to come to the front over a named pipe and exits. Do not delete or write to the lock file; the OS drops the lock when the process ends. `SERIESORGANIZER_ALLOW_MULTIPLE=1` turns the guard off for developer runs. On Wayland the window manager may only flag the window as needing attention instead of focusing it.
- Use `JsonFileStore<T>.TryRead` when a file must be inspected without side effects (it never renames or creates anything).
- Keep unknown top-level keys intact across load and save (`ExtensionData` on both documents). Unknown keys inside individual series entries are not preserved.
- `series.json` has a `version` (currently 1; a file without the key is version 1). Import rejects any other version. Raise `SeriesFile.CurrentVersion` only together with a reader that handles the older format.
- `settings.json` is not versioned. New settings need a safe default for files that lack the key, and must be added to `AppSettings` so they survive a save.
- Do not add migration of the old WinForms user settings or its series list. They are deliberately not migrated; users re-create the list or import an exported one.
- The characters `|` and `;` are ordinary characters in names and aliases; the old delimiter-based format no longer exists.

## Series Names, Aliases and Recognition

- Validate every new series with `SeriesValidator` before adding it to the registry; the registry does not validate. Import does so for each entry.
- A series name becomes a directory name on every OS: it must be non-empty, must not contain `\ / : * ? " < > |` or control characters, must not be `.` or `..`, and must not end in a dot or a space. Windows reserved device names (`CON`, `NUL`, `COM1`, ...) are not rejected; do not assume they are.
- Compare names and aliases case-insensitively when checking for duplicates and alias conflicts. An empty alias means the lower-cased series name is the effective alias.
- Match aliases case-insensitively and only on word boundaries (start or end of the text, or a space) in the normalised file name. Normalisation replaces dots with spaces and lower-cases; other separators such as `_` and `-` are not treated as spaces.
- Resolve ambiguity by order: the first series in registry order, then the first alias in alias order, wins.
- Import of a Series Manager list ignores `tvdbAlias`: it is a TVDB URL slug (hyphenated, sometimes a different title), and a configured alias replaces the lower-cased name fallback, so importing it would break recognition.
- The Series window's add form takes a single alias. Several aliases per series exist only through import or by editing `series.json`.
- Recognise an episode only from a whole token that matches `S<digits>E<digits>` (any case) or exactly three digits (first digit is the season, the last two the episode, so `101` is S1E01). Do not loosen the match to substrings.
- Parse season and episode into 16-bit numbers; a token whose numbers do not fit is not an episode token. The first matching token wins; further matches stay in the trailing parts.
- Drop a standalone year token (`2019`, `(2019)` or `[2019]`) from the file name when it lies within the 20 years up to the current year. Do not strip digits embedded in other tokens.
- A video file that matches a series but yields no episode token is neither an episode nor listed as unrecognised; it is silently left out of the scan. Do not rely on the Unrecognized list to be complete for such files.
- Keep the video, preserved and protected extension lists only in `MediaExtensions`. Changing the video list changes what scanning and cleanup consider media.

## Organize

- Never overwrite an existing target file; report it as skipped.
- Never abort an organize run on a single failure; record it and continue.
- Show the result summary (moved, skipped, failed, first failures) after every organize run, then rescan when a root folder is set.
- Moves are not undoable by the application. Agents running the app against real data confirm with the user first.

## Cleanup Safeguard

A folder counts as empty when no video file and no preserved file (`MediaExtensions`) exists below it at any depth. Protected files are the safeguard against deleting something that is not media.

- Flag folders that contain protected files; never delete them silently. Deleting while any flagged folder is listed requires one confirmation dialog whose default and focused button is Cancel.
- Read the protected extensions from `AppSettings.CleanupProtectedExtensions`. When the setting is null use `MediaExtensions.DefaultProtectedExtensions`. An empty list in the setting means no protection and is honoured. Extensions are stored lower case without a leading dot.
- Treat a directory named `*.app` (a macOS bundle) as a protected item and do not descend into it.
- Never follow, list or delete directory symbolic links and junctions as folders. A link is skipped during the search.
- Treat a folder that cannot be enumerated as non-empty, so it is never offered for deletion.
- Never list the root folder itself as an empty folder.
- Edit the protected extensions in the Settings window (File → Settings) or in `settings.json`. The window parses the text with `ExtensionListParser`: a token is valid only as 1-16 ASCII letters, digits, `-` or `_` after normalisation, and invalid tokens block saving and are reported by name.
- Normalise every extension through the single shared rule `MediaExtensions.NormalizeExtension` (trim, strip leading dots, lower-case invariant); do not add a second normaliser.
- Store a list equal to `MediaExtensions.DefaultProtectedExtensions` (as a set) as null, so later changes to the defaults reach users who never customised the list. Reset stores null.
- Saving an empty list removes all protection, so the Settings window asks for confirmation first (Cancel is the default).

## Copy

- Never delete anything in the copy destination.
- Reject a missing source, a missing destination, and a destination equal to or inside the source before writing anything.
- Never follow directory links in the source.
- Keep the copier's definition of up to date (equal size, timestamps within the tolerance) in `LibraryCopier`; do not duplicate it in view models.

## Localization

- Put every user-visible string in `Strings.resx` and bind it with `{loc:T Key}` in XAML or `LocalizationService.Format` and `FormatPlural` in view models. Do not write literal `Text` or `Content` values in `.axaml` files; a test scans for them.
- Lay out rows so longer German and French text fits: button rows are `WrapPanel`s, label/field rows use star columns, and long labels and status lines wrap or trim. Do not use fixed-width columns for text that grows.
- Define plural strings as a pair `{Key}_One` and `{Key}_Other` and format them with `FormatPlural`. Which suffix applies comes from `LanguageCatalog.PluralSuffix` (French treats 0 as singular), so do not add `_Zero` keys or per-language logic. Native language names are constants in `LanguageCatalog`, the one exception to the `Strings.resx` rule. Adding a language is one catalog entry plus one resx. Tests check that every key used in XAML and view models exists and that plural bases are complete.
- Keep resource keys unique; a test checks this.
- Supported language codes are `en`, `de` and `fr`; the language setting is `settings.json` `language` (absent means follow the system). Resolution order is the setting, then the operating system language, then English.
- Catalogs: `Strings.resx` (English, neutral fallback), `Strings.de.resx` and `Strings.fr.resx`, each with an entry for every key; they build as satellite resources. A key missing from a translation falls back to English; a key missing everywhere renders as `[key]`. Keep the catalogs in key parity with `Strings.resx`, keep placeholders and line structure, and leave "Series Organizer" untranslated. The German text avoids direct address. The French text uses a non-breaking space (U+00A0) before `:` `?` `;` and inside guillemets; editing tools may normalise it, so re-check after editing. Native-speaker review of the German and French text is still pending.
- Language and theme are chosen in the Settings window (File → Settings) and applied on selection through `LocalizationService.SetLanguage` and `ThemeService.SetTheme`; both are stored in `settings.json`. A failed save is shown as a localized status line in the window; the choice then lasts for the session only.
- The Settings window follows a language change live: option labels and the status line are re-evaluated in place without re-applying any choice. The language list shows native names from `LanguageCatalog`, preceded by "Automatic" (stored as null).
- Resolve the language at start-up and switch it only through `LocalizationService.SetLanguage`, which raises both the empty-name and the `Item[]` change notification. Avalonia refreshes indexer bindings only on `Item[]`.
- Menu headers, window titles, column headers and button texts follow a language change at run time; do not capture a translated string once and cache it. View models keep the status line as a function that is re-evaluated on a language change.

## UI, Theme and Menu

- The default theme is Dark. `AppSettings.Theme` defaults to Dark, `App.axaml` requests the Dark variant, and the stored value is applied at start-up. `Light` and `System` (follow the operating system) are the alternatives.
- Include the DataGrid Fluent theme explicitly in `App.axaml` (`avares://Avalonia.Controls.DataGrid/Themes/Fluent.xaml`). The DataGrid package ships its own theme file, and the application includes it itself.
- Set `x:CompileBindings="False"` on `DataGrid` instances; their column bindings are untyped. Everything else uses compiled bindings.
- Define the menu once, as the `NativeMenu` attached to `MainWindow`, with every item bound to a `MainViewModel` command and every header localized. Do not add a second, separate in-window menu.
- On macOS the menu appears in the system menu bar and Avalonia generates the application menu with Quit, so the File → Exit item is hidden there (`ShowExitMenuItem`, driven by `IPlatformInfo`). On other platforms a `NativeMenuBar` control renders the same definition inside the window.
- The Setup menu (add to or remove from the application menu) is Linux-only: keep the desktop-entry logic in the App project behind `IDesktopIntegration`, never in Core, and hide the menu through `ShowSetupMenu` wherever `IsSupported` is false (other OSes, Flatpak, Snap, `dotnet` host). Build `.desktop` text only through `DesktopEntry` (spec escaping; control characters rejected) and write only the two per-user files `applications/series-organizer.desktop` and `icons/hicolor/256x256/apps/series-organizer.png`; test over a temporary data home, never the real `~/.local/share`. `StartupWMClass` is `SeriesOrganizer`: verified on Fedora/GNOME (Wayland session, app running through XWayland), where `WM_CLASS` of the window is `SeriesOrganizer`. A native Wayland backend would report an `app_id` instead and is not covered.
- Keep view models free of Avalonia types. Reach dialogs, pickers and windows through `IMessageService`, `IFolderPicker`, `IFilePicker`, `IWindowService` and `IPlatformInfo`.
- Avalonia has no built-in message box; use `IMessageService` (backed by `MessageDialog`). Confirmations default to Cancel, and Escape and the window close button count as Cancel.
- Add a new window by creating the `.axaml` view, a view model with a public constructor taking `AppServices` and an `internal` constructor taking its collaborators, a `WindowKind` entry and a registration in `App.axaml.cs`.
- A cancelled folder picker keeps the current stored folder.

## Testing

- Test Core logic against real temporary directories using the `TempDirectory` helper; never write into the repository or the real user profile. Pass an `AppPaths` over a temporary base directory.
- Test view models through their `internal` constructors with fake services and injected engine delegates.
- Mark tests that touch the shared localization service with `[Collection("Localization")]`, since it is process-wide state (`LocalizationService.Current`); the collection disables parallelization.
- `TranslationCompletenessTests` checks every non-English `LanguageCatalog` language against the English catalog: key parity, empty values, placeholders, plural pairs, line counts and untranslated values (with a per-language allowlist), plus a `Copy_Issue_*` key for every `CopyIssueCode` and a satellite resx per language. Adding a language or key therefore fails the build until the catalog is complete. `StringsCompletenessTests` scans all `.cs` and `.axaml` under the App project (except `Localization/`) for used keys.
- `LayoutFitTests` measures every window except `MessageDialog` at its minimum width in en, de and fr. It is a weak guard (it catches only gross fixed-width overflow); real German and French rendering needs a human check.
- Use `[AvaloniaFact]` for tests that need a window; the headless application is configured in `TestAssembly.cs`.
- New user-visible behaviour in Core or a view model comes with tests; CI runs them on all three operating systems.
- Keep `xunit.v3` pinned to the version in `Directory.Packages.props` (currently 3.2.2) and keep `"test": { "runner": "Microsoft.Testing.Platform" }` in `global.json`. Do not raise the pin as routine dependency upkeep: the 4.x line breaks test discovery in `Avalonia.Headless.XUnit` 12.2.1 (`MissingMethodException`), and the runner setting is what the .NET 10 SDK requires for `xunit.v3`. Raise the pin only together with a headless package that supports xunit.v3 4.x, after a green `dotnet test -c Release`.

## Build, CI and Distribution

- CI builds and tests on Ubuntu, Windows and macOS, and publishes four self-contained single-file artefacts (`win-x64`, `linux-x64`, `osx-arm64`, `osx-x64`) without trimming or AOT. Keep these settings unless a change is verified on every runtime identifier.
- Never reference the deleted WinForms project in CI or scripts; a hygiene test checks the workflow.
- Release binaries are unsigned and not notarised. Do not describe them as signed. Users on macOS may need `xattr -d com.apple.quarantine` on the first launch because Gatekeeper blocks unsigned downloads, and Windows SmartScreen may warn.
- The macOS artefact is a bare executable, not an `.app` bundle.
- On Linux the app renders in software (`Program.cs`, `X11PlatformOptions`): GPU rendering via XWayland crashed in the NVIDIA GL driver while resizing and left content at the old size. `SERIESORGANIZER_RENDERING=gpu` opts out.
