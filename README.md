# Series Organizer

> Stop manually sorting TV downloads. Series Organizer scans a folder, recognizes every episode by filename, and moves each file into the right series and season subfolder — automatically.

## What It Does

Series Organizer is a cross-platform (Windows, Linux, macOS) desktop app for anyone who maintains a local TV library. Point it at a folder full of downloaded episodes, click **Scan**, and it maps every recognized file to a series and season using filename pattern matching. Click **Organize** and the files are moved into a clean `Show Name/S01/` folder structure. A persistent series registry — with support for name aliases — means the app learns your library over time.

## Features

- **One-click episode detection** — scans any folder recursively and identifies TV episodes by matching filenames against a registry of known series aliases.
- **Automatic season folders** — moves recognized files into `TargetFolder/Series Name/Sxx/` without any manual input.
- **Series registry with aliases** — maintain a list of known series and alternate name spellings so even oddly-named files get recognized.
- **Unrecognized file review** — files that don't match any known series are listed separately so nothing is silently dropped.
- **Empty folder cleanup** — after organizing, scan the source folder for leftover empty directories and delete them in one pass.
- **Library mirroring** — copy your organized library to a second location (NAS, external drive) using a built-in progress-reporting copier.
- **Series import/export** — share your series registry (names and aliases) as a file and import it on another machine.
- **Dark mode by default** — the app starts in a dark theme; choose Dark, Light or System in the Settings window (File → Settings).
- **English, German and French** — the interface language follows your system and can be changed in Settings; the change applies immediately.
- **Progress copy** — the library copy shows progress and runs without blocking the window.
- **Native macOS menu bar** — on macOS the app uses the system menu bar.
- **Cleanup safeguard** — empty-folder cleanup never deletes executable-like files. The protected extensions default to `exe`, `dll`, `bat`, `cmd`, `com`, `ps1`, `sh`, `jar`, `appimage`, `dmg`, `pkg`, `deb`, `rpm` and `apk`; edit the list in the Settings window, or as `CleanupProtectedExtensions` (an array of extensions without dot) in `settings.json`, located in a `SeriesOrganizer` folder inside your user application-data directory.
- **Remembers your folders** — source, target, and copy-to paths are saved per user and restored on next launch.

## Requirements

- **Windows, Linux or macOS** (published as self-contained binaries for `win-x64`, `linux-x64`, `osx-arm64` and `osx-x64`)
- **.NET 10 SDK** (to build from source; see `global.json`)

## Quick Start

**1. Build and run**

```
dotnet run --project SeriesOrganizer.App -c Release
```

**Or use the developer menu** (`menu.sh` on Linux/macOS, `menu.cmd` on Windows) to build, run or test in Debug or Release from a numbered list.

**2. Run the tests**

```
dotnet test -c Release
```

**3. Organize your first batch** (in the running app)

1. Click **Browse** and select the folder containing your downloaded episodes.
2. Click **Manage Series** to add the series you want to recognize (name + any aliases).
3. Click **Scan** — recognized episodes appear in the list with their detected series and season.
4. Set your target library folder, then click **Organize** to move the files.
5. Optionally click **Clean Up** to remove empty source folders, or **Copy Series** to mirror the library to another drive.

## Unsigned binaries

Release binaries are not code-signed. On macOS, Gatekeeper may block the first launch: run `xattr -d com.apple.quarantine <path-to-app>`. On Windows, SmartScreen may warn: choose **More info** -> **Run anyway**.

## Learn More

| Document | Description |
|----------|-------------|
| [Project Overview](docs/agents/project-manifest/README.md) | Purpose, scope, and manifest index. |
| [Tech Stack](docs/agents/project-manifest/tech-stack.md) | Runtime, libraries, architecture, and build tooling. |
| [Data Flows](docs/agents/project-manifest/data-flows.md) | Step-by-step walkthrough of every user workflow. |
| [API Surface](docs/agents/project-manifest/api-surface.md) | Public class and method signatures. |
| [File Tree](docs/agents/project-manifest/file-tree.md) | Annotated project structure. |
| [Constraints](docs/agents/project-manifest/constraints.md) | Platform limits, naming rules, and known gotchas. |
