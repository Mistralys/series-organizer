# Key Data Flows

Paths through the system, from user action to disk. All long-running work runs off the UI thread; view models stay free of Avalonia types and reach dialogs and windows through the service interfaces.

## 1. Start-up

`Program.Main` takes the single-instance lock (`instance.lock` in the config directory); if another instance holds it, `SingleInstanceGuard.NotifyExisting` asks that instance to show its window over a named pipe and this process exits. Otherwise → `App.OnFrameworkInitializationCompleted` → `AppServices.Create` (loads `settings.json` through `SettingsStore` and `series.json` through `SeriesRegistry`, creates the `LocalizationService`, which resolves the language from the setting, then the OS language, then English, over the `Strings.resx`, `Strings.de.resx` and `Strings.fr.resx` catalogs listed in `LanguageCatalog`) → `ThemeService.ApplyFromSettings` → secondary windows registered with `AvaloniaWindowService` → `MainWindow` created with a `MainViewModel`, then the guard starts listening; each activation request posts `WindowHost.BringToFront` to the UI thread. When the main window opens, `MainViewModel.InitializeAsync` shows one warning dialog if either file loaded as corrupt or unreadable.

## 2. Scan

1. The user picks the root folder (`BrowseRootCommand` → `IFolderPicker`) or types it; each change is written to `LastRootFolder` in `settings.json` at once. A cancelled picker keeps the current value.
2. `ScanCommand` (enabled when not busy and a root is set) sets the busy state, clears the previous results and snapshots the registry's series and the current year.
3. `EpisodeScanner.Scan` runs on a worker thread. For every video file below the root (recursive, inaccessible entries skipped), `SeriesMatcher` normalises the base name and finds the series; aliases are stripped; the remaining space-separated tokens are examined. A year token within the 20 years up to the current year is dropped; the first token matching the season/episode pattern becomes the episode; the other tokens become the trailing name parts.
4. Files matching no series go to the unrecognised list. Issues (root missing or unspecified, enumeration failure) are reported as codes.
5. The view model stores episodes and unrecognised paths, updates the status line (scan time, episode count, unrecognised count) and shows one message per issue. If the root is missing or unspecified, the results stay empty and the status returns to "Ready".

The results list shows name, season, episode, file name and prettified name per episode.

## 3. Organize

1. `OrganizeCommand` is enabled when not busy, a scan has run, episodes exist and a target folder is set (`LastTargetFolder` is persisted like the root).
2. `LibraryOrganizer.Organize` runs on a worker thread and moves each episode to `{target}/{Name}/S{nn}/{File}`, creating folders as needed. An existing target is skipped, a failing file is recorded as failed, and the run continues. Progress updates the status line.
3. A result dialog shows the moved, skipped and failed counts and the first failures with their error text (the rest as "and N more").
4. If a root folder is set, a fresh scan follows automatically; otherwise the results are cleared.

There is no confirmation before moving.

## 4. Series management

1. `ManageSeriesCommand` (menu: Series → Manage Series) opens the non-modal Series window; the main window's command stays pending until it closes.
2. Add: name and optional alias are trimmed and checked by `SeriesValidator` (empty or invalid name, duplicate name, alias conflict); on success `SeriesRegistry.Add` saves `series.json` immediately and raises `Changed`. A save failure is reported and the entry is not added. An empty alias means the lower-cased name is used for matching.
3. Delete: removes the selected series, saved immediately.
4. The list reloads on every registry change, sorted by name.
5. When the window closes and the registry changed meanwhile, the main view model clears its results and rescans if a root folder is set.

## 5. Series import and export

- **Export:** the Export button asks `IFilePicker` for a target file (suggesting `series.json`) and `SeriesListFile.Export` writes the registry document atomically. A confirmation or an error message follows.
- **Import:** the Import button asks `IFilePicker` for a file; `SeriesListFile.Import` reads it without modifying it, validates each entry with `SeriesValidator` (and each alias), adds the valid ones with a single save, and returns an `ImportReport`. The dialog shows counts of added, duplicate, alias-conflicting and invalid entries and lists the first names of each group. The Series Manager's `series.json` (a bare JSON array) is accepted too: only each entry's `name` is imported, with no aliases. A missing, unreadable, malformed or wrong-version file is reported as one failure and nothing is added.

The exported file has the same format as `series.json`, so an export can also be copied into the config directory.

## 6. Cleanup

1. `CleanupCommand` (enabled when not busy and a root is set) opens the modal Cleanup window.
2. On open, `FolderCleaner.FindEmptyFolders` runs on a worker thread over `LastRootFolder`, using `CleanupProtectedExtensions` from the settings or, when unset, the default list in `MediaExtensions`. It returns every folder below which no video or preserved file exists at any depth, children before parents. Directory links are not followed or listed. Folders holding protected files (matching extension, or a directory named `*.app`) carry a note with the first few names.
3. Delete all: if any listed folder has protected files, one confirmation dialog lists the first of them; Cancel is the default. Then `FolderCleaner.Delete` removes the folders recursively on a worker thread, collecting failures.
4. The list is searched again and the status line shows how many folders were deleted plus the first failures.

## 7. Copy

1. `CopyCommand` on the main window (enabled when not busy and a target folder is set) opens the modal Copy window.
2. The source is the main window's target folder (read-only); the destination is `LastCopyToFolder`, chosen through the folder picker and persisted at once. A stored destination that no longer exists is cleared when the window opens.
3. The Copy button starts `LibraryCopier.Copy` on a worker thread. It rejects a missing source, a missing destination, or a destination inside the source before writing anything. Otherwise it creates the directory tree, then copies each file whose destination is missing or differs in size or timestamp, and keeps the source timestamp. Progress (file and byte counts, current file) updates a progress bar.
4. While running, the same button reads Cancel and stops the copy between files; folders and inputs are locked. The final status shows copied, skipped and failed counts and the first errors. Closing the window cancels a running copy.

## 8. Unrecognized

`ShowUnrecognizedCommand` is enabled when a scan has run and left unrecognised files. It opens the non-modal Unrecognized window with the files' names and full paths from that scan. The list is read-only: no assignment of a file to a series is possible from it. To recognise such files, the user adds a series or alias in the Series window, which triggers a rescan on close.

## 9. Settings

`SettingsViewModel` backs the modal Settings window (language, theme, protected extensions). `SettingsCommand` (enabled when not busy) is the File → Settings menu item above Exit in the native menu; the item reads "Settings..." because its header comes from the `Menu_File_Settings` key. It opens the window through `IWindowService.ShowSettingsAsync`, centred on the main window. The window disposes its view model when it closes.

1. Language and theme apply on selection: `SetLanguage` (Automatic passes null, meaning follow the system) or `SetTheme` switches in memory and persists. If saving fails the status line shows a localized not-saved message, and the choice lasts for the session only.
2. On a language change the option labels and the status line are re-evaluated in place; the option instances and the selection are kept and no language, theme or save call is repeated.
3. The protected-extension text starts as the stored list, or the defaults when none is stored. Apply parses it with `ExtensionListParser`: invalid tokens are reported by name and nothing is saved; an empty list needs a confirmation (Cancel is the default); a list equal to `MediaExtensions.DefaultProtectedExtensions` as a set is stored as null; otherwise the normalised list is stored. A failed save keeps the new list in memory for the session.
4. Reset stores null and restores the defaults text. The next Cleanup search (flow 6) uses the stored list.

## 10. Desktop registration (Setup menu, Linux only)

The Setup menu (`Menu_Setup`) is part of the single `NativeMenu` and is visible only when `IDesktopIntegration.IsSupported` (`MainViewModel.ShowSetupMenu`): Linux, not Flatpak or Snap, not started through the `dotnet` host.

1. "Add to Application Menu" (`RegisterAppCommand`, enabled when not busy and supported) calls `Register()`: the embedded 256 px icon is copied to `{XDG data home}/icons/hicolor/256x256/apps/series-organizer.png`, then `{XDG data home}/applications/series-organizer.desktop` is written with `Exec` and `Path` pointing at the current executable (the `APPIMAGE` file when running as an AppImage) and an absolute `Icon`. Both files are written atomically; nothing needs elevated rights.
2. A dialog reports the launcher path and tells the user to find the app in the application menu and pin it, or reports the error text. Running the item again rewrites the entry, which is how a moved application is repaired.
3. "Remove from Application Menu" (`UnregisterAppCommand`, enabled only while the entry exists) deletes both files and reports the outcome.
