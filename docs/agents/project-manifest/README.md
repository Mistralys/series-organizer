# Project Manifest — Series Organizer

Canonical source of truth for AI agent sessions. Every section document is traceable to the live codebase.

## Contents

| Document | Description |
|---|---|
| [tech-stack.md](tech-stack.md) | Runtime, language, frameworks, libraries, architectural patterns, build, test and CI tooling. |
| [file-tree.md](file-tree.md) | Annotated directory structure of the three projects. |
| [api-surface.md](api-surface.md) | Type map: what each Core type and App view model or service is responsible for, and which file defines it. Signatures live in the code. |
| [data-flows.md](data-flows.md) | Key interaction paths: scan, organize, series management, series import/export, cleanup, copy, unrecognized. |
| [constraints.md](constraints.md) | Established rules, conventions, and non-obvious gotchas. The only document written in command voice. |
| [curation-log.md](curation-log.md) | Standing decisions about how this manifest is arranged, plus the dated trail of curation passes. |

## Project at a Glance

**Name:** Series Organizer  
**Type:** Cross-platform desktop application (Windows, Linux, macOS)  
**Language / runtime:** C# on .NET 10, UI on Avalonia 12  
**Purpose:** Scans a folder for TV series video files, identifies each episode by matching the file name against a user-maintained list of known series (name plus aliases), and moves the files into `Series Name/Sxx/` subfolders of a target library. It can also remove empty folders left behind, mirror the library to another location, and import or export the series list as JSON. The interface is available in English, German and French, and a Settings window (File → Settings) sets the language, the theme (Dark, Light, System) and the protected extensions for cleanup.  
**Solution:** `SeriesOrganizer.sln` with three projects:

- `SeriesOrganizer.Core` — UI-free logic: models, scanning, organizing, cleanup, copying, JSON storage.
- `SeriesOrganizer.App` — the Avalonia application: views, view models, services, localization.
- `SeriesOrganizer.Tests` — xUnit v3 tests for Core, view models, localization and headless UI.

**CI:** `.github/workflows/ci.yml` builds and tests on Ubuntu, Windows and macOS, then publishes self-contained single-file binaries for four runtime identifiers. `.github/workflows/release.yml` creates a GitHub release with binaries when a version tag is pushed. See [tech-stack.md](tech-stack.md).  
**Distribution:** Binaries are unsigned; see [constraints.md](constraints.md).
