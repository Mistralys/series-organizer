# Development Guide

How to build, run, test and release Series Organizer. For using the app, see the [user guide](user-guide.md); for settings files and environment variables, see the [configuration reference](configuration.md).

## Prerequisites

- The .NET 10 SDK. The exact SDK is pinned in `global.json` (10.0.x, rolling forward to the latest feature band), and `global.json` also selects the `Microsoft.Testing.Platform` test runner.
- Windows, Linux or macOS.

## Solution layout

| Project | Role |
|---------|------|
| `SeriesOrganizer.Core` | UI-free library: recognition, organizing, cleanup, copy, persistence. No Avalonia reference; builds with warnings as errors. |
| `SeriesOrganizer.App` | Avalonia desktop app (assembly `SeriesOrganizer`), MVVM with CommunityToolkit.Mvvm. |
| `SeriesOrganizer.Tests` | xUnit v3 tests, including headless Avalonia window tests. |

NuGet versions are declared only in `Directory.Packages.props`. The target framework and product version are set in `Directory.Build.props`. For the architecture and project conventions, start with the [project manifest](agents/project-manifest/README.md), in particular [tech-stack.md](agents/project-manifest/tech-stack.md) and [constraints.md](agents/project-manifest/constraints.md).

## Build, run and test

From the repository root:

```bash
dotnet build SeriesOrganizer.sln -c Release
dotnet run --project SeriesOrganizer.App -c Release
dotnet test -c Release
```

### Developer menu

`menu.sh` (Linux and macOS) and `menu.cmd` (Windows) offer the same numbered menu and stop with a message if the .NET SDK is missing:

| Choice | Action |
|--------|--------|
| 1 | Build, Debug |
| 2 | Build, Release |
| 3 | Run, Debug |
| 4 | Run, Release |
| 5 | Test, Release |
| 0 | Quit |

### Running a second copy

The app allows one instance per user. To run a debug build next to an open copy, set `SERIESORGANIZER_ALLOW_MULTIPLE=1`; both instances share the same settings files, so avoid editing data in both. See the [configuration reference](configuration.md#environment-variables).

## Tests

- Core logic is tested against real temporary directories; tests never write into the repository or the real user profile.
- View models are tested through their `internal` constructors with fake services.
- Window tests use `[AvaloniaFact]` with the headless Avalonia setup.
- Localization tests check that every string key used exists in all language catalogs, so adding a user-visible string or a language fails the build until the catalogs are complete.
- Repository hygiene tests check things such as the solution contents, the CI workflow and the terms allowed in the root README.

New user-visible behaviour in Core or a view model comes with tests. The conventions are in [constraints.md](agents/project-manifest/constraints.md#testing).

## Continuous integration

`.github/workflows/ci.yml` runs on every push and pull request:

1. **build-test** on Ubuntu, Windows and macOS: `dotnet build -c Release`, then `dotnet test -c Release --no-build`.
2. **publish**, after build-test succeeds: `dotnet publish SeriesOrganizer.App` self-contained as a single file, without trimming or AOT, for `win-x64`, `linux-x64`, `osx-arm64` and `osx-x64`. Each result is uploaded as a `SeriesOrganizer-{rid}` workflow artifact.

Keep the publish settings unless a change is verified on every runtime identifier.

## Release process

`.github/workflows/release.yml` publishes a GitHub release when a version tag is pushed. The tag matches `[0-9]*` or `v[0-9]*` (for example `2.0.0` or `v2.0.0`).

To release:

1. Make sure the version in `Directory.Build.props` and the topmost entry of `dev-changelog.md` agree with the tag you are about to push. The entry heading must read `## v{VERSION} - {TITLE}` and must not be marked WIP.
2. Push the tag.

What the workflow does:

1. **notes** reads the topmost `dev-changelog.md` entry. It fails if the heading version differs from the tag (a leading `v` is ignored), if the heading contains `WIP`, or if the entry has no body. The title after the ` - ` becomes the release title and the entry body becomes the release notes.
2. **build-test** runs the build and tests on all three operating systems.
3. **publish** builds the four runtime identifiers as in CI and packs each: a `.zip` for Windows and a `.tar.gz` elsewhere (to keep the executable bit). Archives are named `SeriesOrganizer-{tag}-{rid}`.
4. **release** creates the GitHub release with that title, those notes and all archives attached.

The binaries are not code-signed or notarised, and the macOS output is a bare executable, not an `.app` bundle. Do not describe the downloads as signed. End users find the downloads and first-launch steps in the [user guide](user-guide.md#install-and-first-launch).
