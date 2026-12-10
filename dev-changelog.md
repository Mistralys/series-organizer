# Changelog

## v2.0.0 - Cross-Platform Rebuild (Breaking-L)

**Series Organizer now runs on Windows, Linux and macOS (cross-platform rewrite).**
The application was rebuilt from the ground up with every existing feature carried over,
and it ships with a dark theme by default. Series lists can now be imported and exported,
and ready-to-run downloads are published for each platform.

- App: Rebuilt as a cross-platform desktop app with full feature parity.
- App: Retired the Windows-only WinForms app.
- App: Dark theme is now the default.
- App: Interface available in English, German and French, following the system language.
- App: Native menu bar on macOS.
- Settings: Added a Settings window for language, theme and cleanup protected extensions.
- Settings: Failed saves of language or theme are reported instead of silently ignored.
- Settings: Moved settings and series list into per-user JSON files.
- Series: Added import and export of the series list, including Series Manager lists.
- Series: Aliases are now matched case-insensitively.
- Series: The old series list is not migrated; see Breaking Changes.
- Release: Added single-file downloads for Windows, Linux and macOS (Intel and ARM).
- Release: Version tags now build all platforms and publish a GitHub release.
- Release: macOS builds are a bare executable, not an app bundle.
- Copy: Files are copied by a built-in copier with progress display.
- Cleanup: Added a safeguard that protects files with certain extensions from deletion.
- Cleanup: Symbolic links are never followed or removed as folders.
- Scan: Years in filenames are stripped token-aware, so only standalone years are removed.
- Scan: Out-of-range season and episode numbers are handled instead of overflowing.
- Organize: A result summary is shown after organizing.
- Localization: Fixed French plural forms (0 is singular).
- Docs: Added an "Unsigned binaries" note to the README.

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
