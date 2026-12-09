# Constraints & Conventions

## Platform

- **Windows only.** The application depends on WinForms, Windows-style path separators (`\` hardcoded in `Episode.GetTargetPath`), and `robocopy` being available in `PATH` (present on Windows Vista and later).

## File I/O

- **All file I/O is synchronous.** `Directory.GetFiles`, `File.Move`, `Directory.CreateDirectory`, and `Directory.Delete` are all called on the UI thread. Large scan folders will block the UI.
- The `scanning` boolean in `Main` prevents re-entrant calls to `Scan()` but is not guarded by a lock — it is not thread-safe.

## Series Registry

- `SeriesRegistry` is a singleton. Always obtain it via `SeriesRegistry.GetInstance()`. Do not construct it directly (constructor is private).
- The registry is loaded once at startup from `Settings.Default.series_names` and kept in memory for the lifetime of the application.
- `Save()` must be called explicitly after every mutation (`Add`, `Remove`). There is no automatic dirty-tracking.
- On startup, the constructor re-serializes the loaded entries (via a private `Serialize()` helper shared with `Save()`) and compares the result to the stored string. If they differ — indicating corrupted data such as embedded delimiters, missing separators, or format drift — `Save()` is called immediately to persist the normalized data. Entries whose name is empty after parsing are silently dropped. A malformed entry with no `;` separator is tolerated (alias defaults to empty string) rather than throwing an index-out-of-range exception.
- The `Series` form rejects adding a series whose name matches an existing entry case-insensitively, showing a `MessageBox` warning. It also rejects entries whose effective alias (explicit alias or lowercased name) matches any alias of an existing entry case-insensitively, preventing ambiguous first-match-wins scan results. This prevents duplicate entries that would otherwise be silently shadowed by the first-match-wins scan logic.

## Settings Persistence Format

- `series_names` is a single string with the format: `name;alias|name;alias|...`
- **`|` and `;` are reserved delimiters** and must not appear in series names or alias strings. Violating this will corrupt the registry on next load.
- The `Series` form validates user input and rejects names or aliases containing `|` or `;`, showing a warning `MessageBox` and returning without adding.
- `last_root_folder`, `last_target_folder`, `last_copyto_folder` are plain directory paths. They are saved immediately on every change.
- Settings are user-scoped (`Scope="User"` in `Settings.settings`) and stored per-user in the Windows user profile.

## Episode Recognition

- A file is only recognized if its normalized filename contains at least one alias from the registry. Files with no alias match go to the unrecognized list.
- Normalization: dots replaced with spaces, lowercased.
- Year numbers in the range `(DateTime.Now.Year − 20)` through `DateTime.Now.Year` are stripped before token matching.
- The season/episode regex operates on whole tokens (anchored with `\A` and `\z`), so filenames must use dots or spaces as separators — embedded `SxxExx` substrings without separator boundaries will not match.
- Two token formats are recognized:
  - `SxxExx` — e.g., `S01E03`
  - `XYY` (3-digit) — e.g., `103` → season 1, episode 03
- Only the **first** matching token per file is used as the season/episode identifier. All other tokens (both before and after the match) are collected into `Episode.TrailingParts`.
- Alias matching uses `IndexOf` with **word-boundary enforcement** and **forward scanning**: if the first substring occurrence is not word-boundary-aligned, the search advances past it and continues looking for later occurrences. The character immediately before the match must be a space or the start of the string, and the character immediately after the match must be a space or the end of the string. This prevents short aliases (e.g., `"the"`) from matching as substrings of longer words (e.g., `"mother"`).
- Alias **stripping** (after a series is matched) is also word-boundary-aware, mirroring the detection logic: only alias occurrences bounded by spaces or string edges are removed from the search string. Plain substring removal (`String.Replace`) is not used, to avoid corrupting the remaining season/episode tokens.

## Organize Behavior

- Files are **moved**, not copied. The move is irreversible without a manual undo or the Copy/robocopy flow.
- If a target file already exists, the episode is silently skipped (no overwrite, no error).
- After organize completes, a full re-scan of the source folder is triggered automatically.

## Cleanup Behavior

- Cleanup considers a folder "empty" (deletable) if it contains no files with video extensions (`mkv, avi, mpg, mp4, wmv, mpeg, divx`) **and** no files with preserved extensions (`iso, zip, rar, 7z, msi`). Files with any other extension (`.txt`, `.srt`, `.nfo`, etc.) are not counted as content.
- After an Organize pass, source season folders will have their video files moved out, leaving them "empty" by this definition and eligible for cleanup.
- `GetFilesToKeep` uses `SearchOption.AllDirectories` to examine files at any depth below each folder. A folder is only listed as empty if it contains no keep-files at any depth.
- Both a parent and its child may appear in the deletion list. `EmptyFolder.Delete()` silently ignores `DirectoryNotFoundException`, so deleting a child that was already removed as part of a parent's recursive delete does not throw.
- Deletion is recursive (`Directory.Delete(path, true)`). Subdirectories of listed folders are also removed.
- `EmptyFolder` stores the scan root alongside the folder path and exposes a `RelativePath` property (path relative to the root, falling back to the leaf `Name` if the path is not rooted under it). The Cleanup form's folder list displays `RelativePath` instead of the leaf name so identically named subfolders in different branches (e.g., `Show1\Season 1\Extras` vs. `Show2\Season 1\Extras`) are distinguishable.

## No Tests

There are no unit tests, integration tests, or test projects in this solution.

## No CI/CD

There is no CI/CD pipeline configuration (no `.github/`, no `.gitlab-ci.yml`, no Azure Pipelines, etc.).

## NuGet Package Version Mismatch

`packages.config` declares `ObjectListView.Official 2.9.1` targeting `net452`, while the project targets `net472`. This works due to .NET Framework's backwards compatibility but may generate a build warning. Do not upgrade the target framework attribute in `packages.config` without testing the ObjectListView rendering.
