# File Tree

Annotated structure of the repository. `bin/` and `obj/` build output and `.git/` are collapsed.

```
series-organizer/
├── SeriesOrganizer.sln              # Solution: Core, App, Tests
├── Directory.Build.props            # Shared target framework, language settings, product and version
├── Directory.Packages.props         # Central NuGet package versions
├── global.json                      # SDK pin and test runner selection
├── .github/workflows/ci.yml         # build-test (3 OSes) and publish (4 runtime identifiers)
├── .github/workflows/release.yml    # On version tag: build, package and create the GitHub release from the changelog
├── README.md / AGENTS.md / CLAUDE.md
├── menu.cmd / menu.sh               # Developer menu: build, run and test (Debug/Release)
├── dev-changelog.md                 # Developer changelog
├── Design/                          # Icon source artwork
├── docs/
│   ├── user-guide.md                # User guide: install, first launch and usage of each window
│   ├── configuration.md             # Reference for settings.json, series.json and environment variables
│   ├── development.md               # Developer guide: build, test, CI and release
│   └── agents/
│       ├── project-manifest/            # This manifest
│       ├── plans/                       # Plan documents (working material)
│       └── implementation-history/      # Archived plans and syntheses
│
├── SeriesOrganizer.Core/            # UI-free library
│   ├── CoreAssembly.cs              # Marker type to reference the assembly (tests)
│   ├── Models/                      # Episode, KnownSeries, EmptyFolder
│   ├── Media/                       # MediaExtensions: the only home of the extension lists and their normalisation; ExtensionListParser (+ ExtensionListParseResult)
│   ├── Scanning/                    # EpisodeScanner, SeriesMatcher, ScanResult (+ ScanIssue)
│   ├── Organizing/                  # LibraryOrganizer, OrganizeResult (+ entries, progress)
│   ├── Cleanup/                     # FolderCleaner, CleanupResult
│   ├── Copying/                     # LibraryCopier, CopyResult, CopyProgress
│   └── Storage/                     # Paths, JSON store, settings, series registry, import/export, validation
│
├── SeriesOrganizer.App/             # Avalonia application (assembly SeriesOrganizer)
│   ├── Program.cs                   # Entry point, BuildAvaloniaApp
│   ├── App.axaml / App.axaml.cs     # Theme styles, window registrations, main window creation
│   ├── AppServices.cs               # Composition root
│   ├── app.manifest                 # Windows application manifest
│   ├── Assets/                      # Window icon (png) and executable icon (ico), embedded as Avalonia resources
│   ├── Localization/                # LocalizationService, LanguageCatalog (languages and plural rules), {loc:T} markup extension, Strings.resx (English), Strings.de.resx, Strings.fr.resx
│   ├── Services/                    # Service interfaces and their Avalonia implementations, ThemeService, WindowHost, desktop integration (IDesktopIntegration, LinuxDesktopIntegration, DesktopEntry), SingleInstanceGuard
│   ├── ViewModels/                  # One view model per window (including SettingsViewModel) plus ViewModelBase
│   └── Views/                       # .axaml windows with code-behind (including SettingsWindow); MessageDialog
│
└── SeriesOrganizer.Tests/           # xUnit v3 tests
    ├── Core/                        # Core logic and storage tests
    ├── ViewModels/                  # View model tests against fake services (including SettingsViewModelTests)
    ├── Localization/                # Service behaviour, live switching, resource completeness, de/fr translation completeness, real-catalog de/fr strings and live switching (`RealCatalogTests`), `Localization` collection
    ├── Services/                    # Desktop entry builder, Linux desktop integration and single-instance guard tests (temporary data home)
    ├── Ui/                          # Headless window, dialog, theme, native-menu, settings window and layout-fit tests
    ├── Build/                       # Repository hygiene tests (solution, CI, README terms)
    ├── TestSupport/                 # Temp directory helper, fakes, per-window harnesses, `SettingsHarness` (provokes real settings save and load failures)
    ├── SkeletonTests.cs
    └── TestAssembly.cs              # Headless Avalonia test application setup
```

## Notes

- The data files `settings.json` and `series.json` are not in the repository; they live in the per-user application data folder (see [tech-stack.md](tech-stack.md)).
- `Strings.resx` holds the English strings and is the neutral fallback; `Strings.de.resx` and `Strings.fr.resx` hold the German and French catalogs.
- Each window has a `.axaml` view, a code-behind file and a view model of the same stem, except `MessageDialog` (no view model) and `MainWindow`, which is paired with `MainViewModel`.
