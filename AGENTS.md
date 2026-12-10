# AGENTS.md — Series Organizer

> Operating manual for AI agents entering this codebase.
> Read this file before touching any source code.

---

## 1. Project Manifest — Start Here!

The canonical source of truth lives at:

```
docs/agents/project-manifest/
```

| Document | Description |
|---|---|
| [README.md](docs/agents/project-manifest/README.md) | Project overview, purpose, and manifest index. |
| [tech-stack.md](docs/agents/project-manifest/tech-stack.md) | Runtime, framework, libraries, architectural patterns, and build tooling. |
| [file-tree.md](docs/agents/project-manifest/file-tree.md) | Annotated directory structure of the three projects, including the user-facing documents under `docs/`. |
| [api-surface.md](docs/agents/project-manifest/api-surface.md) | Type map: what each Core type, app service and view model is responsible for, and which file defines it. Signatures live in the code. |
| [data-flows.md](docs/agents/project-manifest/data-flows.md) | Key interaction paths through the system (scan, organize, cleanup, copy, series management, series import/export). |
| [constraints.md](docs/agents/project-manifest/constraints.md) | Established rules, conventions, and non-obvious gotchas. |
| [curation-log.md](docs/agents/project-manifest/curation-log.md) | Standing decisions about how the manifest is arranged, plus the dated trail of curation passes. Written by the Manifest Curator only. |

### Quick Start Workflow

1. **Read** `docs/agents/project-manifest/README.md` — understand the project's purpose and scope.
2. **Read** `docs/agents/project-manifest/tech-stack.md` — understand the architecture, patterns, and platform requirements.
3. **Read** `docs/agents/project-manifest/constraints.md` — internalize all hard constraints before writing any code.
4. **Reference** `docs/agents/project-manifest/api-surface.md` — look up class and method signatures on demand.
5. **Reference** `docs/agents/project-manifest/data-flows.md` — understand how the key workflows are sequenced.
6. **Reference** `docs/agents/project-manifest/file-tree.md` — locate files without scanning the filesystem.

User-facing documents (user guide, configuration reference, development guide) sit under `docs/`, beside the `agents/` directory that holds the manifest. They are not part of the manifest; `file-tree.md` lists them.

---

## 2. Manifest Maintenance Rules

When you make a code change, update these manifest documents to prevent drift:

| Change Made | Documents to Update |
|---|---|
| New class or public method added | `api-surface.md`, `file-tree.md` |
| Class or method removed or renamed | `api-surface.md`, `file-tree.md` |
| New file or directory added | `file-tree.md` |
| File or directory moved or deleted | `file-tree.md` |
| NuGet dependency added or removed | `tech-stack.md` |
| New view, view model or service added | `file-tree.md`, `api-surface.md`, `data-flows.md` |
| New persisted setting or JSON key added | `constraints.md` (persistence section) |
| Persistence file format or location changed | `constraints.md`, `data-flows.md` |
| Episode recognition regex changed | `constraints.md`, `data-flows.md` |
| `MediaExtensions` lists (video, preserved, protected) changed | `api-surface.md`, `constraints.md`, `data-flows.md`, `README.md` |
| New localized string or language added (`Strings*.resx`, `LanguageCatalog`) | `constraints.md` (localization section), `api-surface.md`, `tech-stack.md` |
| Scan / Organize / Cleanup / Copy / Import-Export logic changed | `data-flows.md` |
| Architecture pattern changed | `tech-stack.md` |
| Target OS, runtime identifier or CI change | `constraints.md`, `tech-stack.md`, `README.md` |

---

## 3. Efficiency Rules — Search Smart

Before touching the filesystem, consult the manifest:

- **Finding a file?** Check `file-tree.md` first.
- **Looking up what a type does?** Check `api-surface.md` first, then read the code for signatures.
- **Understanding a user workflow?** Check `data-flows.md` first.
- **Checking platform or persistence constraints?** Check `constraints.md` first.
- **Unsure about a pattern or dependency?** Check `tech-stack.md` first.
- **Only then** open source files to read implementation details or make edits.

---

## 4. Failure Protocol & Decision Matrix

| Scenario | Action | Priority |
|---|---|---|
| Ambiguous requirement | Use the most restrictive interpretation | MUST |
| Manifest / code conflict | Trust the manifest; flag the code for review | MUST |
| Missing documentation | Flag the gap; do not invent facts | MUST |
| Untested code path | Add a test in `SeriesOrganizer.Tests`; Core logic and view models must be covered | SHOULD |
| New feature requires tests | Add tests to `SeriesOrganizer.Tests`; run `dotnet test -c Release` | MUST |
| Delimiter or reserved characters in a series name | Reject via `SeriesValidator`; names must be valid portable directory names | MUST |
| `SeriesRegistry` needed | Use the injected instance (constructed over `AppPaths`); there is no singleton | MUST |
| After mutating `SeriesRegistry` | Nothing to call; `Add`/`Remove` save automatically and roll back on failure | MUST |
| File I/O in Core | Use `Path.Combine`/`Path.GetRelativePath`; no backslash literals, shell-outs or UI references in `SeriesOrganizer.Core` | MUST |
| Cross-platform portability requested | Supported: Windows, Linux and macOS; keep changes OS-neutral and CI green on all three | MUST |
| Cleanup operation | Respect the protected-extension safeguard; never delete files matching `CleanupProtectedExtensions` | MUST |
| New user-visible text | Add the key to `Strings.resx` and to the German and French catalogs (`Strings.de.resx`, `Strings.fr.resx`); do not hard-code UI strings | MUST |
| `xunit.v3` or `global.json` test runner | Keep the `xunit.v3` package version and the Microsoft.Testing.Platform runner setting as the manifest describes them | MUST |
| File organize operation | Confirm with user before running — moves are irreversible without manual undo | MUST |

---

## 5. Project Stats

| Property | Value |
|---|---|
| Language | C# |
| Runtime | .NET 10 (`net10.0`, SDK pinned in `global.json`) |
| Output type | WinExe (cross-platform desktop app; assembly `SeriesOrganizer`) |
| UI framework | Avalonia 12 with CommunityToolkit.Mvvm |
| Architecture | UI-free `SeriesOrganizer.Core` library; MVVM app; injected auto-saving registry; JSON persistence |
| Package manager | NuGet, central management (`Directory.Packages.props`) |
| Build system | `dotnet` CLI / MSBuild |
| Solution file | `SeriesOrganizer.sln` (Core, App, Tests) |
| Project files | `SeriesOrganizer.Core/`, `SeriesOrganizer.App/`, `SeriesOrganizer.Tests/` |
| Test framework | xUnit v3 with Avalonia.Headless.XUnit |
| CI/CD | GitHub Actions (`.github/workflows/ci.yml`): build and test on ubuntu, windows, macos; publish for win-x64, linux-x64, osx-arm64, osx-x64 |
| Platform | Windows, Linux, macOS |
