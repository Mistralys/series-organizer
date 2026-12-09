
# Research Brief

## Scope Sketch

- **Series form** — `SeriesOrganizer/Series.cs` — modification (BUG-1: missing Save, BUG-2: input validation)
- **Cleanup form** — `SeriesOrganizer/Cleanup.cs` — modification (BUG-3: recursive file check, BUG-4: delete ordering, BUG-7: dead code)
- **Main form scan** — `SeriesOrganizer/Main.cs` — modification (BUG-5: alias word-boundary matching, BUG-6: first-match-wins)
- **EmptyFolder** — `SeriesOrganizer/EmptyFolder.cs` — modification (BUG-4: exception handling)

## Area: Series Form

### Verified References
- `SeriesOrganizer/Series.cs` (L87–100): `Handle_ButtonDeleteSelected_Click` calls `registry.Remove(toDelete)` but never calls `registry.Save()`. Confirmed: only `Add()` (L35–50) calls `Save()`.
- `SeriesOrganizer/Series.cs` (L35–50): `Add()` reads `FieldName.Text` and `FieldAlias.Text`, trims them, and passes directly to `registry.Add(name, alias)` with no delimiter validation.
- `SeriesOrganizer/SeriesRegistry.cs` (L56–62): `Save()` serializes using `|` (entry separator) and `;` (name/alias separator). Format: `name;alias|name;alias|...`.
- `SeriesOrganizer/SeriesRegistry.cs` (L17–27): Constructor parses `Settings.Default.series_names` by splitting on `|` then `;`. Embedded delimiters in values will corrupt parsing.
- `SeriesOrganizer/KnownSeries.cs` (L36–38): `AliasList` splits `Aliases` on `|`. If aliases contain `|`, this also breaks.

### Patterns & Conventions
- Immediate persistence pattern: `Add()` calls `registry.Save()` inline — `SeriesOrganizer/Series.cs` L42.
- No input validation anywhere in the codebase; the forms accept raw text and pass it through.
- The codebase uses `MessageBox.Show` for user feedback (e.g., `Main.cs` after Organize).

### Constraints
- `|` is both the entry delimiter in `series_names` AND the alias sub-delimiter in `KnownSeries.AliasList`. A name or alias containing `|` corrupts both layers.
- `;` separates name from alias in the serialized format. A name containing `;` corrupts name/alias boundaries.

### Verified Line Numbers [added by: Refiner]
- `SeriesOrganizer/Series.cs` (L34): `private void Add()` — method signature. Body starts at L35.
- `SeriesOrganizer/Series.cs` (L39–41): empty-name guard (`if (name.Length < 1) { return; }`). Plan cites L40–42; actual is L39–41.
- `SeriesOrganizer/Series.cs` (L44): `registry.Save();` in `Add()`. Research brief cites L42; actual is L44.
- `SeriesOrganizer/Series.cs` (L89): `private void Handle_ButtonDeleteSelected_Click(object sender, EventArgs e)` — method signature. Plan cites L87; actual is L89.
- `SeriesOrganizer/Series.cs` (L101): `SeriesList.RemoveObjects(toDelete);` — plan cites this as the before-snippet location.
- `SeriesOrganizer/Series.cs` (L103): `registry.Remove(toDelete);` — last statement before closing `}` at L104. [verify]

## Area: Cleanup Form

### Verified References
- `SeriesOrganizer/Cleanup.cs` (L55–71): `CheckFolders` recurses depth-first. For each subdirectory, calls `GetFilesToKeep(sub)` and adds to `emptyFolders` if count is 0. `isRoot` parameter (L55) is declared but never used.
- `SeriesOrganizer/Cleanup.cs` (L73–89): `GetFilesToKeep` calls `Directory.GetFiles(folder, "*")` — no `SearchOption` argument, so it defaults to `TopDirectoryOnly`. Only files directly in the folder are checked.
- `SeriesOrganizer/Cleanup.cs` (L49–53): `BtnDelete_Click` iterates `emptyFolders` sequentially and calls `folder.Delete()` on each.
- `SeriesOrganizer/EmptyFolder.cs` (L28–31): `Delete()` calls `Directory.Delete(path, true)` — recursive delete with no exception handling.
- `SeriesOrganizer/Cleanup.cs` (L60–65): Child folders are checked before parent entries are added (depth-first recursion), so both parent and child can appear in `emptyFolders`. The list ordering is children-first, then parent.

### Patterns & Conventions
- `emptyFolders` is a flat `List<EmptyFolder>` populated during recursion — `SeriesOrganizer/Cleanup.cs` L20.
- `CheckFolders` is the only method that calls `GetFilesToKeep`.

### Verified Line Numbers [added by: Refiner]
- `SeriesOrganizer/Cleanup.cs` (L35): `CheckFolders(folder, true);` — constructor call site. Plan cite L35; confirmed exact.
- `SeriesOrganizer/Cleanup.cs` (L47–53): `BtnDelete_Click` — method at L47 (plan cites L49–53; signature is at L47). [verify]
- `SeriesOrganizer/Cleanup.cs` (L55): `private void CheckFolders(string rootFolder, bool isRoot=false)` — confirmed exact match to plan's L55 cite.
- `SeriesOrganizer/Cleanup.cs` (L74): `private List<string> GetFilesToKeep(string folder)` — plan cites L73; actual is L74.
- `SeriesOrganizer/Cleanup.cs` (L78): `var files = Directory.GetFiles(folder, "*");` — the line to change. Plan cites within L73–89; actual is L78. [verify]
- `SeriesOrganizer/EmptyFolder.cs` (L27–30): `public void Delete()` starts at L27, `Directory.Delete(path, true);` at L29, closes at L30. Plan cites L28–31; actual is L27–30. [verify]

### Constraints
- `Directory.Delete(path, true)` throws `DirectoryNotFoundException` if path does not exist.
- The depth-first ordering means children appear before parents in `emptyFolders`, so iterating in list order actually deletes children first. However, both the child AND parent are still in the list, so when the parent is deleted (recursively), the already-deleted child directories are silently handled by the recursive delete. The real problem is if iteration order ever changes or if a parent somehow appears before its children. Actually, re-reading: the recursion adds children first (depth-first: recurse into sub, add sub), so children are listed before parents. But the parent's recursive `Directory.Delete` still succeeds because the children are already gone. Wait — let me re-check: `CheckFolders(sub)` recurses first, then checks `GetFilesToKeep(sub)` and adds `sub` to emptyFolders. So grandchild is added first, then child, then parent. When we iterate: grandchild deleted → child deleted (its subdirs already gone, fine) → parent deleted (its subdirs already gone, fine). So actually in the current ordering, the sequential delete works because children are deleted before parents. BUT: if a child was already deleted as part of parent's recursive delete, and the child appears AFTER the parent in the list, then it would fail. In the current depth-first ordering, children appear BEFORE parents, so it works. But this is fragile — the bug report says it can throw, and indeed if the recursion ordering ever produced parent-before-child, it would break. The safer fix is to just catch the exception.

## Area: Main Form Scan

### Verified References
- `SeriesOrganizer/Main.cs` (L156–162): Alias matching loop — nested `foreach` over `registry.Series` and each item's `AliasList`. Uses `search.IndexOf(alias)` with no word-boundary check. No `break` after match — `found` is overwritten on each match, so last match wins.
- `SeriesOrganizer/Main.cs` (L149): `search` is the normalized filename: `basename.Replace(".", " ").ToLower()`. Separators are spaces.
- `SeriesOrganizer/KnownSeries.cs` (L30–35): `Aliases` returns `Name.ToLower()` if the alias field is empty — so the name itself becomes the sole alias.

### Patterns & Conventions
- The scan loop operates on space-separated tokens after dot-to-space normalization — `SeriesOrganizer/Main.cs` L149.
- The codebase uses `IndexOf` for string matching, no regex or word-boundary helpers anywhere.

### Verified Line Numbers [added by: Refiner]
- `SeriesOrganizer/Main.cs` (L160): `foreach (KnownSeries item in registry.Series) {` — outer loop start. Plan cites L156; actual is L160. [verify]
- `SeriesOrganizer/Main.cs` (L161–166): inner alias loop with `search.IndexOf(alias)` check — the full block to be replaced by steps 5 and 6. [verify]

### Constraints
- Alias strings are lowercased during creation (`KnownSeries.Aliases` falls back to `Name.ToLower()`). The search string is also lowercased. Case is not an issue.
- The normalized `search` string uses spaces as word boundaries (dots replaced with spaces). This means word-boundary checking can test for space or string start/end.

## Strategic Context

No strategic vision or prior projects exist for this repository. No repository-scoped insights found. The global insight about input validation symmetry (validating all branches that accept external input) is relevant to BUG-2.
