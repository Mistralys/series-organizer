# Key Data Flows

---

## 1. Scan — Detecting Episodes

1. User clicks **Browse** → `FolderBrowserDialog` → `Main.SelectedFolder` set and saved to `Settings.Default.last_root_folder`.
2. User clicks **Scan** → `Main.Scan()`.
3. `Directory.GetFiles(SelectedFolder, "*", SearchOption.AllDirectories)` enumerates all files recursively.
4. Each file's extension is checked against `Program.VideoExtensions`; non-video files are skipped.
5. The filename (without extension) is normalized: dots replaced with spaces, lowercased.
6. The normalized string is searched for each alias in `SeriesRegistry.Series[n].AliasList` using word-boundary-aware `IndexOf` with forward scanning — if the first substring match fails the boundary check, the search advances and tries the next occurrence. **First match wins** — the outer series loop and inner alias loop both `break` on the first hit.
   - **No match** → file path added to `Main.unrecognized`.
7. All matched aliases are stripped from the search string using the same word-boundary-aware scan as detection (only occurrences bounded by spaces or string edges are removed). Year numbers in the range `(currentYear − 20)` to `currentYear` are also stripped.
8. Remaining tokens are split on spaces. Each token is matched against the regex:
   ```
   \A[s]([0-9]+)[e]([0-9]+)\z  — SxxExx format
   |\A([0-9]{3})\z              — 3-digit XYY format (X=season, YY=episode)
   ```
9. First matching token → `new Episode(file, found.Name, season, episode)` added to `Main.episodes`. All other tokens (both before and after the match) are collected into `Episode.TrailingParts`.
10. `SeriesList.SetObjects(episodes)` renders the episode list via ObjectListView.
11. `RefreshButtons()` enables/disables **Organize** and **Unrecognized** buttons based on results.

---

## 2. Organize — Moving Files to Season Folders

1. User clicks **Organize** → `Main.Organize()`.
2. For each `Episode` in `Main.episodes`:
   - `episode.GetTargetPath(TargetFolder)` → `TargetFolder\Name\Sxx\File`
   - If the target file already exists, skip (no overwrite).
   - `Directory.CreateDirectory(Path.GetDirectoryName(target))` — creates series + season folders if absent.
   - `File.Move(episode.FilePath, target)` — moves the file.
3. `MessageBox.Show(...)` confirms success.
4. `ResetCollection()` + `Scan()` — refreshes the episode list.

---

## 3. Series Management — Adding / Deleting Known Series

1. User clicks **Manage Series** → `new Series(this)` shown as non-modal.
2. `Series` form loads `SeriesRegistry.GetInstance().Series` into its ObjectListView.
3. **Add:** User types a canonical name and optional alias string → clicks Add (or presses Enter) → input is validated for reserved delimiters (`|`, `;`) and checked case-insensitively against existing series names, and checked for alias conflicts against all existing entries' aliases; a duplicate name or alias conflict shows a `MessageBox` warning and aborts the add → `registry.Add(name, alias)` → `registry.Save()` → list refreshes.
4. **Delete:** User selects rows → clicks Delete Selected → `SeriesList.RemoveObjects(toDelete)` → `registry.Remove(toDelete)` → `registry.Save()` — deletions are persisted immediately.
5. On `Series` form close → `mainScreen.Handle_KnownSeriesChanged()` → `ResetCollection()` + `Scan()`.

---

## 4. Cleanup — Removing Empty Folders

1. User clicks **Clean Up** → `new Cleanup()` shown modally.
2. `Cleanup` constructor calls `CheckFolders(last_root_folder)` recursively.
3. For each subdirectory: `GetFilesToKeep(sub)` recursively enumerates all files at any depth (`SearchOption.AllDirectories`) and returns those whose extensions match either the video formats list or the preserve list (`iso, zip, rar, 7z, msi`).
4. If `GetFilesToKeep` returns an empty list (no keep-files at any depth), the folder is added to `emptyFolders` as an `EmptyFolder(sub, rootFolder)`, which stores both the folder path and the overall scan root.
5. `ListFolders.SetObjects(emptyFolders)` displays candidates using `EmptyFolder.RelativePath` (path relative to the scan root) rather than the leaf folder name, so identically named subfolders in different branches are distinguishable.
6. User clicks **Delete** → `EmptyFolder.Delete()` called for each → `Directory.Delete(path, recursive: true)`.

---

## 5. Copy — Mirroring the Organized Library

1. User clicks **Copy Series** → `new Copy()` shown modally.
2. User selects a destination folder via `FolderBrowserDialog` → stored in `Settings.Default.last_copyto_folder`.
3. User clicks **Copy** → launches:
   ```
   cmd.exe /C robocopy /S /E "{last_target_folder}" "{destination}"
   ```
   via `Process.Start`. The dialog closes immediately; robocopy runs in a separate console window.

---

## 6. Unrecognized — Reviewing Unmatched Files

1. User clicks **Unrecognized** (enabled only after a scan that produced unmatched files).
2. `new Unrecognized(this)` shown non-modally.
3. Constructor iterates `mainScreen.UnrecognizedSeries` and adds `Path.GetFileNameWithoutExtension(file)` to `FilesList` (a standard `ListBox`).
