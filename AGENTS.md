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
| [file-tree.md](docs/agents/project-manifest/file-tree.md) | Annotated directory structure of the entire project. |
| [api-surface.md](docs/agents/project-manifest/api-surface.md) | Public constructors, properties, and method signatures for every class. |
| [data-flows.md](docs/agents/project-manifest/data-flows.md) | Key interaction paths through the system (scan, organize, cleanup, copy, series management). |
| [constraints.md](docs/agents/project-manifest/constraints.md) | Established rules, conventions, and non-obvious gotchas. |

### Quick Start Workflow

1. **Read** `docs/agents/project-manifest/README.md` — understand the project's purpose and scope.
2. **Read** `docs/agents/project-manifest/tech-stack.md` — understand the architecture, patterns, and platform requirements.
3. **Read** `docs/agents/project-manifest/constraints.md` — internalize all hard constraints before writing any code.
4. **Reference** `docs/agents/project-manifest/api-surface.md` — look up class and method signatures on demand.
5. **Reference** `docs/agents/project-manifest/data-flows.md` — understand how the key workflows are sequenced.
6. **Reference** `docs/agents/project-manifest/file-tree.md` — locate files without scanning the filesystem.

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
| New form added | `file-tree.md`, `api-surface.md`, `data-flows.md` |
| New user-scoped setting added | `constraints.md` (settings persistence format section) |
| Settings delimiter characters changed | `constraints.md` |
| Episode recognition regex changed | `constraints.md`, `data-flows.md` |
| VideoExtensions list changed | `api-surface.md` (`Program` class), `data-flows.md` |
| Scan / Organize / Cleanup logic changed | `data-flows.md` |
| Architecture pattern changed | `tech-stack.md` |
| Platform requirement changed | `constraints.md`, `tech-stack.md` |

---

## 3. Efficiency Rules — Search Smart

Before touching the filesystem, consult the manifest:

- **Finding a file?** Check `file-tree.md` first. Every source file is listed and annotated.
- **Looking up a method signature?** Check `api-surface.md` first. All public APIs are documented.
- **Understanding a user workflow?** Check `data-flows.md` first. All six key flows are fully sequenced.
- **Checking platform or delimiter constraints?** Check `constraints.md` first. All gotchas are catalogued.
- **Unsure about a pattern or dependency?** Check `tech-stack.md` first.
- **Only then** open source files to read implementation details or make edits.

---

## 4. Failure Protocol & Decision Matrix

| Scenario | Action | Priority |
|---|---|---|
| Ambiguous requirement | Use the most restrictive interpretation | MUST |
| Manifest / code conflict | Trust the manifest; flag the code for review | MUST |
| Missing documentation | Flag the gap; do not invent facts | MUST |
| Untested code path | Note the absence of tests; recommend adding one if risk is high | SHOULD |
| New feature requires tests | Note that there is no test project; recommend creating one | SHOULD |
| Delimiter characters (`\|` or `;`) found in a series name or alias | Reject the input; these characters corrupt `Settings.Default.series_names` | MUST |
| `SeriesRegistry` needed | Always use `SeriesRegistry.GetInstance()`; never construct it directly | MUST |
| After mutating `SeriesRegistry` | Call `Save()` explicitly; there is no automatic dirty-tracking | MUST |
| File I/O on large directories | Warn that all I/O is synchronous on the UI thread; blocking will freeze the UI | SHOULD |
| Cross-platform portability requested | Reject or flag: the application is Windows-only (WinForms + `robocopy` dependency) | MUST |
| `packages.config` target framework | Do not change the `net452` target attribute without testing ObjectListView rendering | MUST |
| File organize operation | Confirm with user before running — moves are irreversible without manual undo | MUST |

---

## 5. Project Stats

| Property | Value |
|---|---|
| Language | C# |
| Runtime | .NET Framework 4.7.2 |
| Output type | WinExe (Windows GUI) |
| UI framework | Windows Forms (WinForms) |
| Architecture | Thin/fat form; singleton registry; synchronous UI-thread I/O |
| Package manager | NuGet (classic `packages.config`) |
| Key dependency | ObjectListView.Official 2.9.1 |
| Build system | MSBuild / Visual Studio |
| Solution file | `SeriesOrganizer.sln` |
| Project file | `SeriesOrganizer/SeriesOrganizer.csproj` |
| Test framework | None |
| CI/CD | None |
| Platform | Windows only |
