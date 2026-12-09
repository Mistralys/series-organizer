# Tech Stack & Patterns

## Runtime & Language

| Item | Value |
|---|---|
| Language | C# |
| Target Framework | .NET Framework 4.7.2 |
| Output Type | WinExe (Windows GUI application) |
| Assembly Name | `Series Organizer` |

## UI Framework

**Windows Forms (WinForms)** — standard .NET Framework desktop UI toolkit.

Each secondary feature is a separate `Form` subclass opened modally or non-modally from `Main`. The main window hosts an `ObjectListView` control for tabular episode display.

## Third-Party Libraries

| Package | Version | Purpose |
|---|---|---|
| ObjectListView.Official | 2.9.1 | Enhanced, feature-rich list view control used in `Main` (episode list) and `Series` (series registry list). |

The package reference in `packages.config` targets `net452`; compatibility with `net472` is preserved by .NET Framework's backwards compatibility guarantee.

## Architectural Patterns

- **Single-instance singleton** — `SeriesRegistry` holds all known series and is accessed via `SeriesRegistry.GetInstance()` throughout the application.
- **Thin form / fat form** — scan and organize logic lives directly in `Main.cs` rather than in a separate service or controller layer.
- **Immediate settings persistence** — `Settings.Default.Save()` is called synchronously on every user input change (folder selection, series add/delete).
- **Shell-out for copy** — the `Copy` form launches `robocopy` via `Process.Start("cmd.exe", ...)` rather than implementing file copying in managed code.

## Build & Packaging

- **Package manager:** NuGet (classic `packages.config` format, not SDK-style PackageReference)
- **Build system:** MSBuild (invoked via Visual Studio or `msbuild` CLI)
- **IDE target:** Visual Studio (`.sln` / `.csproj` format)

## Platform

Windows only. The application depends on WinForms, Windows-style path separators (`\`), and `robocopy` being available in `PATH`.
