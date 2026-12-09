# File Tree

```
/
├── LICENSE
├── README.md
├── SeriesOrganizer.sln                        — Visual Studio solution
│
├── Design/
│   └── App-Icon.psd                           — Application icon source (Photoshop)
│
└── SeriesOrganizer/
    ├── SeriesOrganizer.csproj                 — Project file (.NET Framework 4.7.2, WinExe)
    ├── App.config                             — Application configuration
    ├── packages.config                        — NuGet package references
    │
    │   — Data models —
    ├── Episode.cs                             — Detected episode: name, season, episode #, file path
    ├── EmptyFolder.cs                         — Wraps a directory path; can delete itself
    ├── KnownSeries.cs                         — A registry entry: canonical name + pipe-delimited aliases
    ├── SeriesRegistry.cs                      — Singleton; loads/saves series list from user settings
    │
    │   — Entry point —
    ├── Program.cs                             — STAThread Main(); defines VideoExtensions list
    │
    │   — Forms —
    ├── Main.cs / Main.Designer.cs             — Main window: folder selection, scan, organize
    ├── Main.resx
    ├── Series.cs / Series.Designer.cs         — Series registry management (add/delete known series)
    ├── Series.resx
    ├── Cleanup.cs / Cleanup.Designer.cs       — Finds and deletes empty subfolders under root
    ├── Cleanup.resx
    ├── Copy.cs / Copy.Designer.cs             — Copies organized library via robocopy
    ├── Copy.resx
    ├── Unrecognized.cs / Unrecognized.Designer.cs — Displays filenames that could not be matched
    ├── Unrecognized.resx
    │
    └── Properties/
        ├── AssemblyInfo.cs
        ├── Resources.Designer.cs
        ├── Resources.resx
        ├── Settings.Designer.cs               — Auto-generated settings accessor
        └── Settings.settings                  — User-scoped settings definitions
```
