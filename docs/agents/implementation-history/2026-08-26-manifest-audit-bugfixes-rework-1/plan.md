# Plan

## Plan Audit Cycles
- Audits: 3 — Plan Auditor v1.7.0
- Architectural Reviews: none — Plan Architect Reviewer v2.2.0

## Summary

This rework plan addresses four actionable items from the synthesis of the `2026-08-26-manifest-audit-bugfixes` plan. The items are: (1) preventing duplicate series name registration, (2) making alias stripping word-boundary-aware to match the detection fix from BUG-5/6, (3) improving the cleanup form's folder list to show relative paths instead of ambiguous leaf names, and (4) repairing pre-existing registry entries corrupted by `|` or `;` characters. All fixes are inline modifications to existing files, consistent with the fat-form architecture.

## Architectural Context

The application follows a fat-form pattern where forms contain both UI and business logic. Key files:

- `SeriesOrganizer/Series.cs` — Series management form; validates input and delegates to `SeriesRegistry`
- `SeriesOrganizer/Main.cs` — Main form; `Scan()` method handles alias detection and stripping
- `SeriesOrganizer/Cleanup.cs` — Cleanup form; enumerates empty folders and delegates to `EmptyFolder`
- `SeriesOrganizer/EmptyFolder.cs` — Model class wrapping a folder path with a `Delete()` method
- `SeriesOrganizer/SeriesRegistry.cs` — Singleton; loads/saves the series list from user settings using `|` and `;` as delimiters
- `SeriesOrganizer/KnownSeries.cs` — Data class storing a series name and pipe-delimited aliases

The prior bugfix plan (BUG-5/6) introduced word-boundary-aware alias *detection* in `Main.Scan()`, but the alias *stripping* loop immediately following detection still uses plain `String.Replace`, which removes all substring occurrences without boundary checks. The other items are new defensive improvements identified during synthesis.

## Approach / Architecture

All four fixes are inline modifications within existing classes. No new files, abstractions, or dependencies are introduced.

1. **Duplicate guard** — Add a case-insensitive name check in `Series.Add()` before calling `registry.Add()`, using the same `MessageBox` warning pattern as the existing delimiter validation.
2. **Word-boundary stripping** — Replace the plain `search.Replace(alias, "")` loop in `Main.Scan()` with a loop that finds each alias at word boundaries and removes only those occurrences, matching the detection logic.
3. **Relative path display** — Modify `EmptyFolder` to accept and store the root folder path, and add a `RelativePath` property that returns the path relative to the root. Update the `Cleanup` form to pass the root path when constructing `EmptyFolder` instances. The ObjectListView column binding should display `RelativePath` instead of `Name`.
4. **Registry repair** — In `SeriesRegistry`'s private constructor, after loading all entries through the normal split logic, re-serialize the in-memory registry and compare to the original stored string. If they differ (indicating the stored data contained embedded delimiters, missing separators, or other format drift), call `Save()` to persist the normalized data. Entries with empty names after parsing are silently dropped.

## Rationale

- **Duplicate guard:** Without this, a user can add two entries with the same name. The first-match-wins scan logic (BUG-5/6) silently ignores the second entry, creating confusion. The fix closes this gap at the input layer.
- **Word-boundary stripping:** The detection loop was fixed to be word-boundary-aware, but the stripping loop was not. A short alias like `"the"` would strip all occurrences of "the" from the remaining string (e.g., "the" inside "mother"), potentially corrupting the season/episode token matching that follows. Consistency between detection and stripping is essential.
- **Relative path display:** When a folder tree has identically named subfolders in different branches (e.g., `Season 1/Extras` and `Season 2/Extras`), the current leaf-name-only display makes them indistinguishable. Showing the relative path resolves this.
- **Registry repair:** The prior plan added input validation to prevent *new* corrupted entries, but did not address entries corrupted before the fix. Without repair, these entries will produce parsing errors or mismatched aliases indefinitely.

## Considered Alternatives

| Decision | Chosen Shape | Alternatives Considered | Trade-Off Summary |
|----------|--------------|-------------------------|-------------------|
| Duplicate check location | Form-level check in `Series.Add()` | Registry-level check in `SeriesRegistry.Add()` | Form-level is consistent with existing delimiter validation pattern; registry-level would be more defensively correct but changes the established convention. |
| Word-boundary stripping method | Manual `IndexOf` + boundary check loop (same pattern as detection) | `Regex.Replace` with `\b` word boundaries | Manual approach mirrors the detection code exactly, avoiding regex complexity. The `\b` anchor doesn't match the same boundaries as the custom space-or-edge check used in detection. |
| EmptyFolder path display | Store root path in `EmptyFolder`, add `RelativePath` property | Compute relative path in `Cleanup` form, pass as constructor parameter | Storing the root lets `EmptyFolder` compute the relative path itself, keeping the model self-contained and avoiding extra string computation in the form. |
| Registry repair strategy | Strip invalid characters, preserve the entry | Reject/remove corrupted entries entirely | Stripping preserves user data; removing would silently lose series entries the user had configured. |

## Pattern Alignment

- Form-level input validation with `MessageBox` warning — follows `SeriesOrganizer/Series.cs` L47–L54 (delimiter check)
- Word-boundary check using space-or-edge — follows `SeriesOrganizer/Main.cs` L155–L171 (alias detection)
- Model class with public properties for ObjectListView binding — follows `SeriesOrganizer/EmptyFolder.cs`, `SeriesOrganizer/Episode.cs`
- Explicit `Save()` after mutation — follows `SeriesOrganizer/SeriesRegistry.cs` constraint

## Detailed Steps

### Step 1: Add duplicate series name guard in `Series.Add()`

In `SeriesOrganizer/Series.cs`, in the `Add()` method, after the existing delimiter validation block (L47–L54) and before the `registry.Add()` call (L56), add a case-insensitive check against `registry.Series` for an existing entry whose `Name` matches the new name. If a duplicate is found, show a `MessageBox` warning and return without adding.

```csharp
if (registry.Series.Any(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
{
    MessageBox.Show(
        string.Format("A series named \"{0}\" already exists.", name),
        "Duplicate Series",
        MessageBoxButtons.OK,
        MessageBoxIcon.Warning);
    return;
}
```

### Step 2: Make alias stripping word-boundary-aware in `Main.Scan()`

In `SeriesOrganizer/Main.cs`, replace the alias stripping loop (L175–L178):

```csharp
// Current code:
foreach (string alias in found.AliasList)
{
    search = search.Replace(alias, "");
}
```

With a word-boundary-aware replacement that mirrors the detection logic:

```csharp
foreach (string alias in found.AliasList)
{
    int pos = 0;
    while ((pos = search.IndexOf(alias, pos)) >= 0)
    {
        bool startOk = pos == 0 || search[pos - 1] == ' ';
        bool endOk = (pos + alias.Length) == search.Length || search[pos + alias.Length] == ' ';
        if (startOk && endOk)
        {
            search = search.Remove(pos, alias.Length);
        }
        else
        {
            pos += alias.Length;
        }
    }
}
```

### Step 3: Add relative path display to `EmptyFolder`

**3a.** In `SeriesOrganizer/EmptyFolder.cs`, modify the constructor to accept a second parameter `rootPath`, store it in a private field, and add a `RelativePath` property:

```csharp
private string rootPath;

public EmptyFolder(string path, string rootPath)
{
    this.path = path;
    this.rootPath = rootPath;
}

public string RelativePath
{
    get
    {
        if (path.StartsWith(rootPath, StringComparison.OrdinalIgnoreCase))
        {
            return path.Substring(rootPath.Length).TrimStart('\\');
        }
        return Name;
    }
}
```

**3b.** In `SeriesOrganizer/Cleanup.cs`, update the `EmptyFolder` construction in `CheckFolders` (L66) to pass the root folder:

```csharp
emptyFolders.Add(new EmptyFolder(sub, folder));
```

**3c.** In `SeriesOrganizer/Cleanup.Designer.cs`, update the ObjectListView column that displays `EmptyFolder.Name` to bind to `AspectName = "RelativePath"` instead of `"Name"`. Also update `ColName.Text` from `"Folder name"` to `"Folder path"` to match the new relative path display.

### Step 4: Add registry repair on startup

In `SeriesOrganizer/SeriesRegistry.cs`, modify the private constructor to detect and repair corrupted entries using a post-load re-serialization comparison. The approach:

1. Load all entries through the existing split logic (no changes to parsing).
2. After the full load, re-serialize the in-memory registry using the same format as `Save()` (entries joined as `name;aliases` separated by `|`).
3. Compare the rebuilt string to `stored`.
4. If they differ, call `Save()` to persist the normalized data.

This is simpler and correct: any entry containing embedded delimiters would parse into multiple fragments or produce a different normalized form, and the comparison will catch it. The re-serialization must account for the round-trip behaviour of `KnownSeries.Aliases`, which returns `Name.ToLower()` for entries with no explicit aliases — this is already handled by `Save()`, so calling `Save()` directly is the correct normalization.

The repair logic also adds a `tokens.Length > 1` bounds guard (for the alias token) that the original code lacks. This is an intentional defensive improvement: a stored entry with no semicolon (e.g., a plain name only) would previously index `tokens[1]` out of range; the guard makes the constructor safe against that malformed input.

```csharp
private SeriesRegistry()
{
    var stored = Settings.Default.series_names;
    if (stored.Length == 0) {
        return;
    }

    var parts = stored.Split('|');
    foreach (string part in parts) {
        var tokens = part.Split(';');
        var name = tokens[0];
        var alias = tokens.Length > 1 ? tokens[1] : "";

        if (name.Length > 0)
        {
            Add(name, alias);
        }
    }

    // Re-serialize and compare to detect any corruption (embedded delimiters,
    // missing semicolons, or other format drift) and persist normalized data.
    var rebuilt = Save(returnOnly: true);
    if (rebuilt != stored)
    {
        Save();
    }
}
```

> **Implementation note:** The re-serialization comparison requires `Save()` to support a `returnOnly` parameter (or an equivalent helper that returns the serialized string without writing it). If `Save()` cannot be trivially extended, extract the serialization logic into a private `Serialize()` method called by both `Save()` and the repair check. The exact refactor shape is left to the implementer — the key invariant is that the comparison uses exactly the same serialization format as `Save()`.

Entries with names reduced to empty strings after parsing are silently dropped — these were fully corrupted and unrecoverable.

### Step 5: Update manifest documentation

**5a.** `docs/agents/project-manifest/constraints.md` — Add note about duplicate series name validation. Add note about registry startup repair.

**5b.** `docs/agents/project-manifest/data-flows.md` — Update § 1 step 7 (alias stripping) to document word-boundary-aware replacement. Update § 3 step 3 to document duplicate-name validation before add. Update § 4 (Cleanup) to document that the folder list now shows relative paths instead of leaf names.

**5c.** `docs/agents/project-manifest/api-surface.md` — Update `EmptyFolder` class: add `rootPath` constructor parameter and `RelativePath` property. If the implementer extracts a private `Serialize()` helper from `Save()`, update `docs/agents/project-manifest/api-surface.md` for `SeriesRegistry` to reflect the new private method.

## Dependencies

- Step 2 depends on no other step.
- Step 1 depends on no other step.
- Step 3a must complete before 3b and 3c.
- Step 4 depends on no other step.
- Step 5 depends on steps 1–4 (documents the changes made).

Steps 1, 2, 3, and 4 are independent of each other and can be implemented in any order.

## Required Components

- `SeriesOrganizer/Series.cs` — modified (duplicate guard)
- `SeriesOrganizer/Main.cs` — modified (word-boundary stripping)
- `SeriesOrganizer/EmptyFolder.cs` — modified (constructor, `RelativePath` property)
- `SeriesOrganizer/Cleanup.cs` — modified (pass root path)
- `SeriesOrganizer/Cleanup.Designer.cs` — modified (column binding)
- `SeriesOrganizer/SeriesRegistry.cs` — modified (startup repair)
- `docs/agents/project-manifest/constraints.md` — modified
- `docs/agents/project-manifest/data-flows.md` — modified
- `docs/agents/project-manifest/api-surface.md` — modified (EmptyFolder class; conditionally SeriesRegistry if Save() is refactored)

## Assumptions

- No series name in current use legitimately contains `|` or `;`. If a name is corrupted to the point of being empty after stripping, it is considered unrecoverable.
- The `Cleanup.Designer.cs` ObjectListView column binds `EmptyFolder.Name` via an `AspectName` property that can be changed to `"RelativePath"`.
- The word-boundary stripping in Step 2 uses `IndexOf(alias, pos)` with a start index and advances `pos` past the non-matching position (`pos += alias.Length`) rather than breaking, to defensively scan for all word-boundary-aligned occurrences in the string without infinite-looping on non-matching positions.
- The `tokens.Length > 1` guard added in Step 4 is an intentional defensive improvement over the original code; it is not a behaviour change for well-formed entries.

## Constraints

- Windows-only platform (WinForms); all fixes use .NET Framework 4.7.2 APIs.
- No new dependencies.
- Maintain the existing fat-form architecture; no new classes or abstractions.
- `SeriesRegistry` singleton pattern must be preserved.

## Out of Scope

- Consolidating `excludeExtensions` (Cleanup) with `Program.VideoExtensions` — these serve different conceptual purposes and work correctly as-is.
- Adding progress indicators or async patterns to `BtnDelete_Click` — this is part of the broader sync-UI-thread pattern affecting the entire application. Fixing just one instance would be inconsistent.
- Adding a test project or test framework — no tests exist in this solution; the testing strategy remains manual verification.

## Acceptance Criteria

- AC-01: Adding a series with a name that already exists (case-insensitive) shows a warning dialog and does not create a duplicate entry.
- AC-02: Alias stripping after scan match removes only word-boundary-aligned occurrences, not arbitrary substring matches.
- AC-03: The cleanup form's empty folder list displays paths relative to the root folder, not just the leaf folder name.
- AC-04: On startup, if any stored series entries contain `|` or `;` characters in their name or alias fields, those characters are stripped and the cleaned data is saved back to settings.
- AC-05: Manifest documents (`constraints.md`, `data-flows.md`, `api-surface.md`) reflect all changes made in this plan.

## Testing Strategy

No automated test framework exists. All acceptance criteria are verified by code inspection and manual testing:

- **AC-01:** Open Series form, add a series "Test Show". Attempt to add "test show" (lowercase). Verify warning dialog appears and only one entry exists.
- **AC-02:** Register a series with alias "the". Scan a folder containing a file like `mother.s01e02.mkv`. Verify "the" inside "mother" is not stripped, and season/episode parsing succeeds correctly.
- **AC-03:** Set up a folder structure with `Root/Show1/Season 1/Extras/` and `Root/Show2/Season 1/Extras/` (both empty). Open Cleanup. Verify the list shows `Show1\Season 1\Extras` and `Show2\Season 1\Extras` instead of just `Extras` twice.
- **AC-04:** Manually edit user settings to include a corrupted series entry with `|` in the name. Launch the application. Verify the entry is loaded with `|` stripped and the setting is rewritten cleanly.

## Test Plan

- No automated test files. All verification is manual per the testing strategy above.

## Documentation Updates

- `docs/agents/project-manifest/constraints.md` — Add duplicate-name validation note; add registry startup repair note.
- `docs/agents/project-manifest/data-flows.md` — Update § 1 step 7 (word-boundary stripping); update § 3 step 3 (duplicate-name check before add); update § 4 (Cleanup) to document relative path display.
- `docs/agents/project-manifest/api-surface.md` — Update `EmptyFolder` class (new constructor parameter, new `RelativePath` property).

## Deferred Items

| # | Deferred Item | Origin | Reason Deferred | Notes |
|---|---------------|--------|-----------------|-------|
| 1 | Consolidate `excludeExtensions` with `Program.VideoExtensions` | Synthesis code insight [low] (improvement) | The two lists serve different conceptual purposes (video formats vs. preserve-during-cleanup formats). Consolidation adds no functional value and risks conflating distinct concerns. | Reconsider if a user-configurable extension list feature is ever added. |
| 2 | Disable delete button / show progress during cleanup deletion | Synthesis code insight [low] (debt) | Part of the broader synchronous UI-thread I/O pattern affecting Scan, Organize, and Cleanup. Fixing one instance in isolation would be inconsistent. | Reconsider when/if async I/O is adopted across the application. |

## Risks & Mitigations

| Risk | Mitigation |
|------|------------|
| **Registry repair splits corrupted entries incorrectly** | The repair operates on fragments after `|` split, which is the same split the loader already performs. Stripping residual delimiters from fragments is safe. Entries reduced to empty names are dropped with no data loss (they were already corrupted beyond recovery). |
| **Word-boundary stripping loop may infinite-loop** | The loop uses `IndexOf(alias, pos)` with a start index. On a non-matching position `pos` advances by `alias.Length`; on a match `search.Remove` shortens the string. Both branches guarantee the scan makes forward progress, preventing infinite loops. |
| **Designer.cs column binding change breaks layout** | Only the `AspectName` property is changed; column width, position, and other layout properties are preserved. The property type (`string`) is identical. |

## Recommended Workflow
- **Workflow:** standalone
- **Rationale:** All four fixes are small, inline modifications within well-understood files, with no cross-cutting concerns or need for formal QA/security stages.
