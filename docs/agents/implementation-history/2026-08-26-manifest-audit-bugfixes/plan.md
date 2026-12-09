
# Plan

## Plan Audit Cycles
- Audits: 2 — Plan Auditor v1.7.0
- Architectural Reviews: none — Plan Architect Reviewer v2.2.0

## Summary

Fix seven bugs discovered during the manifest audit of the Series Organizer codebase. Three are high severity (data loss / corruption), two are medium (exceptions / incorrect matching), and two are low (dead code / unintuitive behavior). All fixes are localized to three source files (`Series.cs`, `Cleanup.cs`, `Main.cs`) plus `EmptyFolder.cs`, with no architectural changes required.

## Architectural Context

The application follows a thin/fat form pattern where all logic lives directly in form classes. `SeriesRegistry` is a singleton holding all known series, persisted via `Settings.Default.series_names` using `|` and `;` as delimiters. The `Cleanup` form builds a flat list of empty folders via depth-first recursion and deletes them sequentially. The `Main` form's `Scan()` method matches filenames against aliases using substring `IndexOf`.

## Approach / Architecture

Each bug is a self-contained fix within the existing architecture. No new classes, abstractions, or patterns are introduced. The fixes are:

1. Add a missing `Save()` call after delete operations.
2. Add delimiter validation before series add.
3. Switch to recursive file enumeration in cleanup.
4. Guard folder deletion against already-deleted paths.
5. Add word-boundary enforcement to alias matching.
6. Add early exit after first alias match.
7. Remove dead `isRoot` parameter.

## Rationale

These are minimal, targeted fixes. Each addresses the root cause directly without refactoring surrounding code. The fixes follow existing patterns (e.g., `MessageBox.Show` for validation messages, immediate `Save()` after mutation).

## Considered Alternatives

| Decision | Chosen Shape | Alternatives Considered | Trade-Off Summary |
|----------|--------------|-------------------------|-------------------|
| BUG-2: Validation location | Validate in `Series.Add()` before calling `registry.Add()` | Validate in `SeriesRegistry.Add()` | Form-level validation allows a user-facing message; registry-level would need to throw and the caller would need to catch. Validation at the input boundary is the right place. |
| BUG-3: Recursive check | `SearchOption.AllDirectories` in `GetFilesToKeep` | Skip folders whose subfolders are not all in `emptyFolders` | Recursive search is simpler, avoids cross-referencing the `emptyFolders` list, and matches the intended semantics (a folder is only empty if it has no keep-files anywhere below it). |
| BUG-4: Double-delete guard | Catch `DirectoryNotFoundException` in `EmptyFolder.Delete()` | Sort deepest-first or filter parent/child overlaps | Exception handling is the simplest and most robust approach — it handles any edge case regardless of list ordering, and `DirectoryNotFoundException` is expected behavior, not an error. |
| BUG-5: Word-boundary check | Check character before/after `IndexOf` match for space or string boundary | Use regex `\b` word boundaries | Manual boundary check avoids regex overhead per alias per file, and the search string already uses spaces as the only separator (dots were replaced). Simple character checks are sufficient. |
| BUG-7: Dead code removal | Remove parameter entirely | Implement root-exclusion logic | There is no documented requirement for root-exclusion. The parameter has never been used. Removing it is the correct action. |

## Pattern Alignment

- **Immediate Save after mutation** — follows the existing pattern in `Series.Add()` (`SeriesOrganizer/Series.cs` L42). BUG-1 fix aligns with this pattern.
- **MessageBox for user feedback** — follows the existing pattern in `Main.Organize()` (`SeriesOrganizer/Main.cs` L308). BUG-2 validation message uses the same approach.
- **No new abstractions** — all fixes are inline changes consistent with the fat-form architecture.

## Detailed Steps

### Step 1: Persist series deletions (BUG-1)

In `SeriesOrganizer/Series.cs`, method `Handle_ButtonDeleteSelected_Click` (L87–100), add `registry.Save()` after `registry.Remove(toDelete)`.

**Before:**
```csharp
SeriesList.RemoveObjects(toDelete);
registry.Remove(toDelete);
```

**After:**
```csharp
SeriesList.RemoveObjects(toDelete);
registry.Remove(toDelete);
registry.Save();
```

### Step 2: Validate delimiter characters on series input (BUG-2)

In `SeriesOrganizer/Series.cs`, method `Add()` (L35–50), after trimming `name` and `alias`, check both values for the `|` and `;` characters. If either is found, show a `MessageBox` warning and return without adding.

**Insert after the empty-name guard (L40–42):**
```csharp
if (name.Contains("|") || name.Contains(";") || alias.Contains("|") || alias.Contains(";"))
{
    MessageBox.Show(
        "Series names and aliases cannot contain the characters | or ; as these are used internally as delimiters.",
        "Invalid Input",
        MessageBoxButtons.OK,
        MessageBoxIcon.Warning);
    return;
}
```

### Step 3: Use recursive file search in cleanup (BUG-3)

In `SeriesOrganizer/Cleanup.cs`, method `GetFilesToKeep` (L73–89), change `Directory.GetFiles(folder, "*")` to `Directory.GetFiles(folder, "*", SearchOption.AllDirectories)`.

**Before:**
```csharp
var files = Directory.GetFiles(folder, "*");
```

**After:**
```csharp
var files = Directory.GetFiles(folder, "*", SearchOption.AllDirectories);
```

### Step 4: Guard folder deletion against DirectoryNotFoundException (BUG-4)

In `SeriesOrganizer/EmptyFolder.cs`, method `Delete()` (L28–31), wrap `Directory.Delete` in a try/catch that silently ignores `DirectoryNotFoundException` (the folder was already deleted as part of a parent's recursive delete).

**Before:**
```csharp
public void Delete()
{
    Directory.Delete(path, true);
}
```

**After:**
```csharp
public void Delete()
{
    try
    {
        Directory.Delete(path, true);
    }
    catch (DirectoryNotFoundException)
    {
        // Already deleted as part of a parent folder's recursive delete.
    }
}
```

### Step 5: Enforce word-boundary matching for aliases (BUG-5)

In `SeriesOrganizer/Main.cs`, method `Scan()` (L156–162), replace the plain `IndexOf` check with a word-boundary-aware match. After finding a match position via `IndexOf`, verify that the character immediately before the match is either the start of the string or a space, and the character immediately after the match is either the end of the string or a space.

**Before:**
```csharp
foreach (string alias in item.AliasList) {
    if (search.IndexOf(alias) >= 0) {
        found = item;
    }
}
```

**After:**
```csharp
foreach (string alias in item.AliasList) {
    int pos = search.IndexOf(alias);
    if (pos >= 0)
    {
        bool startOk = pos == 0 || search[pos - 1] == ' ';
        bool endOk = (pos + alias.Length) == search.Length || search[pos + alias.Length] == ' ';
        if (startOk && endOk)
        {
            found = item;
            break;
        }
    }
}
```

Note: the `break` in step 5 also addresses BUG-6 for the inner loop. Step 6 adds the outer loop break.

### Step 6: Break on first alias match (BUG-6)

In `SeriesOrganizer/Main.cs`, method `Scan()`, add a `break` to the outer `foreach` loop (over `registry.Series`) after a match is found. Combined with the inner `break` from step 5, this ensures first-match-wins semantics.

**Before:**
```csharp
foreach (KnownSeries item in registry.Series) {
    foreach (string alias in item.AliasList) {
        ...
    }
}
```

**After:**
```csharp
foreach (KnownSeries item in registry.Series) {
    foreach (string alias in item.AliasList) {
        int pos = search.IndexOf(alias);
        if (pos >= 0)
        {
            bool startOk = pos == 0 || search[pos - 1] == ' ';
            bool endOk = (pos + alias.Length) == search.Length || search[pos + alias.Length] == ' ';
            if (startOk && endOk)
            {
                found = item;
                break;
            }
        }
    }
    if (found != null) break;
}
```

### Step 7: Remove dead `isRoot` parameter (BUG-7)

In `SeriesOrganizer/Cleanup.cs`:

1. Change the signature of `CheckFolders` (L55) from `CheckFolders(string rootFolder, bool isRoot=false)` to `CheckFolders(string rootFolder)`.
2. Update the call site in the constructor (L35) from `CheckFolders(folder, true)` to `CheckFolders(folder)`.

### Step 8: Update manifest documents

Update `docs/agents/project-manifest/constraints.md` to remove the documented bugs that have been fixed:
- Remove the `Bug:` note in the Series Registry section about missing `Save()`.
- Remove the `No validation:` note in the Settings Persistence Format section.
- Update the alias matching note in Episode Recognition to state word-boundary matching is enforced.
- Update the Cleanup Behavior section to remove the non-recursive, parent/child, and isRoot notes.

Update `docs/agents/project-manifest/data-flows.md`:
- Update § 1 step 6 to state first-match-wins (not last-match-wins).
- Update § 3 step 4 to confirm `Save()` is now called after delete.
- Update § 4 step 2 to document the call as `CheckFolders(last_root_folder)` (removing the now-deleted `isRoot` parameter, per BUG-7).
- Update § 4 step 3 to state that `GetFilesToKeep` now recursively checks all files at any depth below each folder (`SearchOption.AllDirectories`), not just direct children (per BUG-3).

## Dependencies

- Steps 5 and 6 are combined (same code block). All other steps are independent.
- Step 8 depends on all other steps being complete.

## Required Components

- `SeriesOrganizer/Series.cs` — steps 1, 2
- `SeriesOrganizer/Cleanup.cs` — steps 3, 7
- `SeriesOrganizer/EmptyFolder.cs` — step 4
- `SeriesOrganizer/Main.cs` — steps 5, 6
- `docs/agents/project-manifest/constraints.md` — step 8
- `docs/agents/project-manifest/data-flows.md` — step 8

## Assumptions

- The `|` character in alias strings is always used as a sub-delimiter for multiple aliases within one `KnownSeries`. Rejecting `|` in user input is correct because users enter individual aliases, not pipe-delimited lists.
- Word-boundary enforcement (space or string boundary) is sufficient because the search string's only separator is spaces (dots were replaced with spaces during normalization).
- No existing series entries in user settings contain `|` or `;` characters. If they do, they are already corrupted and this validation prevents future corruption.

## Constraints

- No test framework exists. All fixes must be verified manually.
- All changes must preserve the .NET Framework 4.7.2 target.

## Out of Scope

- Adding a test project or test framework.
- Refactoring the synchronous UI-thread I/O pattern.
- Adding undo/redo for organize operations.
- Thread-safety of the `scanning` boolean.

## Acceptance Criteria

- AC-01: Deleting series via the Series form persists immediately; deleted series do not reappear after restart.
- AC-02: Entering a series name or alias containing `|` or `;` shows a validation error and does not add the entry.
- AC-03: Cleanup does not list a folder as empty if any of its subfolders (at any depth) contain video or preserve-list files.
- AC-04: Cleanup deletion does not throw exceptions when both a parent and child folder appear in the empty list.
- AC-05: Short aliases (e.g., `"the"`) do not match filenames where the alias appears as a substring of a larger word (e.g., `"mother"`).
- AC-06: When multiple series have aliases that match a filename, the first matching series wins, not the last.
- AC-07: The `isRoot` parameter is removed from `CheckFolders` and all call sites.
- AC-08: Manifest documents (`constraints.md`, `data-flows.md`) are updated to reflect the fixed behavior.

## Testing Strategy

No automated test framework exists. All fixes must be verified through manual testing of the application:
- Add and delete series, restart the app, verify persistence.
- Attempt to add series with `|` and `;` characters, verify rejection.
- Create nested folder structures with keep-files only in subfolders, verify cleanup behavior.
- Verify cleanup deletion completes without exceptions.
- Register a short alias and verify it does not produce false positives.
- Register overlapping aliases and verify first-match-wins.

## Test Plan

- Manual: Add a series, delete it, restart app → verify it stays deleted — AC-01
- Manual: Enter `Test|Series` as a name → verify validation error shown — AC-02
- Manual: Enter `Test;Series` as a name → verify validation error shown — AC-02
- Manual: Enter `alias|test` as alias → verify validation error shown — AC-02
- Manual: Create folder with no video files directly, but subfolder has .mkv → verify parent not listed as empty — AC-03
- Manual: Create nested empty folders (parent and child both empty) → delete all → verify no crash — AC-04
- Manual: Add series with alias `the`, scan folder containing `mother.s01e01.mkv` → verify not matched — AC-05
- Manual: Add two series with overlapping aliases, scan → verify first-registered series is matched — AC-06
- Manual: Verify app builds without warnings related to `isRoot` — AC-07

## Documentation Updates

- `docs/agents/project-manifest/constraints.md` — Remove fixed-bug annotations; update alias matching, cleanup behavior, and settings validation descriptions.
- `docs/agents/project-manifest/data-flows.md` — Update § 1 step 6 (first-match-wins), § 3 step 4 (Save called after delete), § 4 step 2 (remove `isRoot` parameter from `CheckFolders` call), and § 4 step 3 (recursive file check via `SearchOption.AllDirectories`).

## Risks & Mitigations

| Risk | Mitigation |
|------|------------|
| **Word-boundary check breaks legitimate aliases that span word boundaries** | Aliases are user-defined and lowercased. Multi-word aliases like `"the office"` already contain spaces and will match correctly at word boundaries. Single-word aliases benefit from boundary enforcement. |
| **Recursive GetFilesToKeep is slower on deeply nested trees** | The cleanup form is modal and operates on a single root folder. Performance impact is negligible for typical TV series folder structures. |
| **Existing corrupted settings entries containing delimiters** | This plan prevents future corruption but does not repair existing data. A registry repair utility could be added later if needed. |

## Recommended Workflow
- **Workflow:** standalone
- **Rationale:** All seven fixes are localized to four source files with no architectural changes, making this suitable for a single developer session.
