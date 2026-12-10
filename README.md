# Series Organizer

Sort your downloaded TV episodes into a tidy `Series Name/S01/` library, on Windows, Linux or macOS.

## Series Organizer

Series Organizer is a desktop app for anyone who keeps a local TV library. Point it at a folder of downloads and it recognizes each episode by its file name, using a list of series and aliases that you maintain. Then it moves the files into series and season folders in your library.

## Features

- **Find episodes in messy folders** — scans a folder and its subfolders and matches video files to your known series.
- **Season folders built for you** — recognized episodes are moved to `Series Name/Sxx/` inside your target folder, and existing files are never overwritten.
- **Teach it your shows** — keep a series list with alternate names, so oddly named files still match.
- **See what was missed** — files that match no series are listed for review.
- **Clear out leftovers** — finds empty folders in the source folder and deletes them, while a configurable list of protected file types guards against removing non-media files.
- **Mirror your library** — copies the library to a second location, such as a NAS or external drive, with a progress bar.
- **Move your series list between machines** — export it to a file and import it elsewhere.
- **Your language and look** — the interface is available in English, German and French, with Dark, Light and System themes (File → Settings).
- **Picks up where you left off** — your source, target and copy folders are remembered.

## Requirements

- Windows, Linux or macOS (x64 on Windows and Linux; Apple silicon or Intel on macOS)
- Nothing else: the release binaries are self-contained, so no .NET installation is needed.

## Quick Start

1. Open the [Releases page](https://github.com/Mistralys/series-organizer/releases) and download the archive for your platform.
2. Unpack it and run the `SeriesOrganizer` executable (`SeriesOrganizer.exe` on Windows).
3. Open **Series → Manage Series** and add the shows you want recognized, each with a name and an optional alias.
4. Click **Browse...** next to **Root folder** and choose the folder holding your downloads, then click **1) Scan**. Recognized episodes are listed with their series, season and episode.
5. Choose a **Target folder** and click **2) Organize**. The app moves the files and shows a summary. It does not ask for confirmation first and cannot undo a move.
6. Optionally click **3) Copy...** to mirror the library, or **4) Clean up** to remove empty source folders.

Release binaries are not code-signed, so macOS Gatekeeper or Windows SmartScreen may warn on first launch. The [User Guide](docs/user-guide.md) covers the first-launch workarounds.

## Learn More

| Resource | Description |
|----------|-------------|
| [User Guide](docs/user-guide.md) | Downloading release binaries, first launch, and how to use each feature. |
| [Configuration](docs/configuration.md) | Settings and series files, defaults, and environment variables. |
| [Development Guide](docs/development.md) | Building from source, testing, CI and the release process. |
| [Project Overview](docs/agents/project-manifest/README.md) | Purpose, scope and an index of the project documentation. |
| [Tech Stack](docs/agents/project-manifest/tech-stack.md) | Runtime, libraries, build, test and CI tooling. |
| [Data Flows](docs/agents/project-manifest/data-flows.md) | Step-by-step walkthroughs of scan, organize, cleanup, copy and import/export. |
| [Constraints](docs/agents/project-manifest/constraints.md) | Recognition rules, settings files, cleanup safeguards and known gotchas. |
| [Changelog](dev-changelog.md) | What changed in each version. |
| [License](LICENSE) | MIT License. |
