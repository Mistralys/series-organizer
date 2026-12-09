# Series Organizer

> Stop manually sorting TV downloads. Series Organizer scans a folder, recognizes every episode by filename, and moves each file into the right series and season subfolder — automatically.

## What It Does

Series Organizer is a Windows desktop app for anyone who maintains a local TV library. Point it at a folder full of downloaded episodes, click **Scan**, and it maps every recognized file to a series and season using filename pattern matching. Click **Organize** and the files are moved into a clean `Show Name\S01\` folder structure. A persistent series registry — with support for name aliases — means the app learns your library over time.

## Features

- **One-click episode detection** — scans any folder recursively and identifies TV episodes by matching filenames against a registry of known series aliases.
- **Automatic season folders** — moves recognized files into `TargetFolder\Series Name\Sxx\` without any manual input.
- **Series registry with aliases** — maintain a list of known series and alternate name spellings so even oddly-named files get recognized.
- **Unrecognized file review** — files that don't match any known series are listed separately so nothing is silently dropped.
- **Empty folder cleanup** — after organizing, scan the source folder for leftover empty directories and delete them in one pass.
- **Library mirroring** — copy your organized library to a second location (NAS, external drive) using a built-in `robocopy` launcher.
- **Remembers your folders** — source, target, and copy-to paths are saved per user and restored on next launch.

## Requirements

- **Windows Vista or later** (`robocopy` must be available in `PATH` — it ships with Windows Vista+)
- **.NET Framework 4.7.2 runtime** (included with Windows 10 1803+ and Windows 11; downloadable from Microsoft for older systems)
- **Visual Studio 2019 or later** with the **.NET desktop development** workload (to build from source)

## Quick Start

**1. Open the solution in Visual Studio**

```
SeriesOrganizer.sln
```

**2. Restore NuGet packages**

Right-click the solution in Solution Explorer → **Restore NuGet Packages**

**3. Build and run**

Press **Ctrl+Shift+B** to build, then **F5** to launch.

**4. Organize your first batch**

1. Click **Browse** and select the folder containing your downloaded episodes.
2. Click **Manage Series** to add the series you want to recognize (name + any aliases).
3. Click **Scan** — recognized episodes appear in the list with their detected series and season.
4. Set your target library folder, then click **Organize** to move the files.
5. Optionally click **Clean Up** to remove empty source folders, or **Copy Series** to mirror the library to another drive.

## Learn More

| Document | Description |
|----------|-------------|
| [Project Overview](docs/agents/project-manifest/README.md) | Purpose, scope, and manifest index. |
| [Tech Stack](docs/agents/project-manifest/tech-stack.md) | Runtime, libraries, architecture, and build tooling. |
| [Data Flows](docs/agents/project-manifest/data-flows.md) | Step-by-step walkthrough of every user workflow. |
| [API Surface](docs/agents/project-manifest/api-surface.md) | Public class and method signatures. |
| [Constraints](docs/agents/project-manifest/constraints.md) | Platform limits, naming rules, and known gotchas. |
