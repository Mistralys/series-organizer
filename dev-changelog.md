# Changelog

## v2.0.0 - Cross-Platform Rebuild

**Series Organizer now runs on Windows, Linux and macOS (cross-platform rewrite).**
The application was rebuilt from the ground up with every existing feature carried over,
and it ships with a dark theme by default. Series lists can now be imported and exported,
and ready-to-run downloads are published for each platform.

- Series: Import now also reads the Series Manager's `series.json` (series names only).
- App: Rebuilt as a cross-platform desktop app with full feature parity.
- App: Dark theme is now the default.
- App: The interface is available in English, German and French; the language follows the system by default.
- Settings: Added a Settings window (File > Settings) for language, theme (Dark, Light, System) and the cleanup protected extensions; language and theme apply immediately.
- Settings: A failed save of language or theme is reported in the window instead of being ignored; the choice then lasts for the session only.
- Localization: Fixed French plural forms (0 is singular).
- Series: Added import and export of the series list.
- Core: Moved all scan, organize, cleanup and copy logic into a UI-free, tested library.
- CI: Added automated builds and tests on Windows, Linux and macOS.
- Release: Added single-file downloads for Windows, Linux and macOS (Intel and ARM).
- Release: macOS builds are a bare executable, not an app bundle.
- Release: Pushing a version tag (e.g. `2.0.0`) builds all platforms and publishes a GitHub release; its title and notes come from the topmost entry of this changelog.
- Settings: Moved settings and series registry into per-user JSON files.
- App: Retired the Windows-only WinForms app.
- App: Native menu bar on macOS.
- Copy: Files are copied by a built-in copier with progress display; `robocopy` is no longer needed.
- Cleanup: Added a safeguard that protects files with certain extensions from deletion. The
  list is the `CleanupProtectedExtensions` setting and can be changed in the Settings window
  or in `settings.json`.
- Docs: README gained an "Unsigned binaries" note (macOS Gatekeeper, Windows SmartScreen);
  the project manifest and `AGENTS.md` describe the new solution.
- Tests: Added repository hygiene tests (legacy project absent, CI runners and runtime identifiers).

### Behaviour Changes

- Series: Aliases are now matched case-insensitively.
- Scan: Years in filenames are stripped token-aware, so only standalone year tokens are removed.
- Scan: Out-of-range season and episode numbers are handled explicitly instead of overflowing.
- Organize: A result summary is shown after organizing.
- Cleanup: Symbolic links are never followed or removed as folders.
- Series: The old series list is not migrated; see Breaking Changes.

### Breaking Changes

The Windows-only WinForms app is replaced by a new cross-platform app. Settings and the
series registry are no longer kept in .NET user settings but in JSON files in the per-user
application data folder. Existing data is not migrated automatically; re-create the series
list and settings in the new version.

## v1.0.0 - Initial Release

**Series Organizer is a Windows desktop application for automatically sorting TV episode
files into season subfolders.**
The application scans a chosen root folder, identifies episode files by filename pattern,
and moves them into the correct `Season XX/` subfolder. A series registry with alias support
handles naming variations across sources, and a copy/mirror mode lets users stage files
without moving the originals.

- Scan: Detect episode video files in a root folder using regex filename pattern matching.
- Organize: Move detected episodes into `Season XX/` subfolders under the series root.
- SeriesRegistry: Maintain a persistent registry of known series names with alias support.
- Unrecognized: Review unrecognized files and assign them to a known or new series.
- Cleanup: Remove empty folders left behind after organize operations.
- Copy: Mirror source files to a destination folder without moving the originals.
- Settings: Persist the last-used folder path across sessions.
- Dependency: Integrated ObjectListView 2.9.1 for sortable list views.
