# Project Manifest — Series Organizer

Canonical source of truth for AI agent sessions. Every section document is traceable to the live codebase.

## Contents

| Document | Description |
|---|---|
| [tech-stack.md](tech-stack.md) | Runtime, language, frameworks, libraries, architectural patterns, build tooling. |
| [file-tree.md](file-tree.md) | Annotated directory structure of the project. |
| [api-surface.md](api-surface.md) | Public constructors, properties, and method signatures for every class. |
| [data-flows.md](data-flows.md) | Key interaction paths through the system. |
| [constraints.md](constraints.md) | Established rules, conventions, and non-obvious gotchas. |

## Project at a Glance

**Name:** Series Organizer  
**Type:** Windows Desktop Application (WinForms / WinExe)  
**Language:** C# targeting .NET Framework 4.7.2  
**Purpose:** Scans a folder for TV series video files, identifies each episode by regex pattern matching on the filename, and moves them into per-series / per-season subdirectories (e.g., `Show Name\S01\episode.mkv`). Supports a persistent registry of known series with name aliases to drive recognition.  
**Solution:** `SeriesOrganizer.sln`  
**Primary project:** `SeriesOrganizer/SeriesOrganizer.csproj`  
**No tests. No CI/CD.**
