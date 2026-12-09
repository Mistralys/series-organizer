# Changelog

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
