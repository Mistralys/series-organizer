# Research Brief

## Scope Sketch

- **Series form input validation** — `SeriesOrganizer/Series.cs` — modification (add duplicate-name guard)
- **Scan alias stripping** — `SeriesOrganizer/Main.cs` — modification (word-boundary-aware replacement)
- **EmptyFolder display** — `SeriesOrganizer/EmptyFolder.cs`, `SeriesOrganizer/Cleanup.cs` — modification (relative path display)
- **Registry startup repair** — `SeriesOrganizer/SeriesRegistry.cs` — modification (sanitize corrupted entries on load)
- **Manifest docs** — `docs/agents/project-manifest/constraints.md`, `docs/agents/project-manifest/data-flows.md`, `docs/agents/project-manifest/api-surface.md` — documentation updates

## Area: Series Form Input Validation

### Verified References
- `SeriesOrganizer/Series.cs` (L37–L59): `Add()` method validates `|` and `;` delimiters (BUG-2 fix from prior plan), then calls `registry.Add(name, alias)` and `registry.Save()`. No duplicate-name check exists.
- `SeriesOrganizer/SeriesRegistry.cs` (L29–L34): `Add(string name, string alias)` unconditionally creates a new `KnownSeries` and adds it to the list. No uniqueness enforcement.
- `SeriesOrganizer/SeriesRegistry.cs` (L38–L40): `Series` property returns the full `List<KnownSeries>`.

### Patterns & Conventions
- Validation is performed in the form code (`Series.Add()`), not in the registry — `SeriesOrganizer/Series.cs` L47–L54
- User feedback for validation failures uses `MessageBox.Show` with `MessageBoxIcon.Warning` — `SeriesOrganizer/Series.cs` L49–L53
- After validation failure, the method returns early without adding — `SeriesOrganizer/Series.cs` L54

### Constraints
- Case sensitivity: `KnownSeries.Name` stores the name as-provided (cased). Duplicate check should be case-insensitive since alias matching operates on lowercased filenames.

## Area: Scan Alias Stripping

### Verified References
- `SeriesOrganizer/Main.cs` (L155–L171): Word-boundary-aware alias detection loop (BUG-5/6 fix). Uses `IndexOf` + boundary checks at `pos-1` and `pos+alias.Length`.
- `SeriesOrganizer/Main.cs` (L184–L188): Alias stripping loop after a match (plan cites L175–L178 — actual location is L184–L188): `search = search.Replace(alias, "")`. This uses plain `String.Replace`, which removes ALL substring occurrences without word-boundary checks. Inconsistent with the detection loop. [added by: Refiner]

### Patterns & Conventions
- The normalization pipeline: dots → spaces, lowercase. All alias matching and stripping happens in this normalized space — `SeriesOrganizer/Main.cs` L148–L149
- Word-boundary definition: space character or string boundary — `SeriesOrganizer/Main.cs` L160–L161

### Constraints
- The stripping loop iterates ALL aliases of the matched series (not just the matched alias). A series "Archer" with aliases `["archer", "the archer"]` would strip both. The word-boundary fix should apply to each replacement individually.

## Area: EmptyFolder Display

### Verified References
- `SeriesOrganizer/EmptyFolder.cs` (L17–L23): `Name` property returns `Path.GetFileName(path)` — the leaf folder name only.
- `SeriesOrganizer/EmptyFolder.cs` (L13–L15): Constructor stores the full `path` string privately.
- `SeriesOrganizer/Cleanup.cs` (L38): `CheckFolders(folder)` is called with `Settings.Default.last_root_folder` as the root.
- `SeriesOrganizer/Cleanup.cs` (L56–L70): `CheckFolders` recurses into subdirectories and creates `EmptyFolder(sub)` for each empty one. Actual `EmptyFolder(sub)` construction is at L69 (plan Step 3b cites L66). [added by: Refiner]
- `SeriesOrganizer/Cleanup.Designer.cs` (L79): `this.ColName.AspectName = "Name";` — the ObjectListView column binding to update. Plan Step 3c must change `"Name"` to `"RelativePath"` here. Not previously documented in brief. [added by: Refiner]

### Patterns & Conventions
- ObjectListView columns bind to public properties of the model object — established pattern across all forms.
- `EmptyFolder` is a simple model class with no behavior beyond `Delete()`.

### Constraints
- The root folder path is available in `Cleanup` as `folder` (field, set from settings). To compute relative paths, `EmptyFolder` needs to know the root. Options: pass root to constructor, or add a method to compute relative name given a root.

## Area: Registry Startup Repair

### Verified References
- `SeriesOrganizer/SeriesRegistry.cs` (L14–L27): Private constructor loads from `Settings.Default.series_names`, splits on `|` then `;`, and calls `Add(tokens[0], tokens[1])` for each entry.
- `SeriesOrganizer/SeriesRegistry.cs` (L55–L62): `Save()` serializes back using `|` and `;` as delimiters.
- `SeriesOrganizer/KnownSeries.cs` (L31–L37): `Aliases` getter returns raw `aliases` string (or `Name.ToLower()` if empty).
- `SeriesOrganizer/KnownSeries.cs` (L39–L43): `AliasList` splits `Aliases` on `|` — if aliases itself contains `|`, this produces spurious entries.

### Patterns & Conventions
- The registry is loaded once at startup (`GetInstance()` on first call from `Main` constructor) — `SeriesOrganizer/Main.cs` L17
- `Save()` is explicit; no auto-save on mutation — established constraint.

### Constraints
- Repair must happen during load, before the corrupted entries propagate into the in-memory list.
- The repair should strip `|` and `;` from name and alias strings, not reject the entire entry. Rejecting would silently lose user data.
- After repair, `Save()` should be called to persist the cleaned data, but only if any repairs were actually made (avoid unnecessary settings writes).
