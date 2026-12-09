# Bug Report — Manifest Audit Findings

**Date:** 2026-08-26
**Source:** Manifest Curator audit of codebase vs. initial manifest

---

## BUG-1: Series deletions are not persisted

**Severity:** High
**File:** `SeriesOrganizer/Series.cs` — `Handle_ButtonDeleteSelected_Click`
**Manifest ref:** `docs/agents/project-manifest/constraints.md` § Series Registry, `docs/agents/project-manifest/data-flows.md` § 3 step 4

The delete handler calls `registry.Remove(toDelete)` but never calls `registry.Save()`. Deleted series reappear on next application launch. Deletions are only persisted if the user happens to add a new series afterward (the add handler does call `Save()`).

**Fix:** Call `registry.Save()` after `registry.Remove(toDelete)`.

---

## BUG-2: Delimiter characters not validated on series input

**Severity:** High
**File:** `SeriesOrganizer/Series.cs` — `Add()`
**Manifest ref:** `docs/agents/project-manifest/constraints.md` § Settings Persistence Format

The characters `|` and `;` are used as delimiters in the `series_names` settings string. If a user enters a series name or alias containing either character, the registry is silently corrupted on next load (entries split at wrong boundaries).

**Fix:** Reject or strip `|` and `;` from `FieldName.Text` and `FieldAlias.Text` before calling `registry.Add()`, with a user-facing validation message.

---

## BUG-3: Cleanup can delete folders that contain populated subfolders

**Severity:** High
**File:** `SeriesOrganizer/Cleanup.cs` — `CheckFolders`, `GetFilesToKeep`
**Manifest ref:** `docs/agents/project-manifest/constraints.md` § Cleanup Behavior

`GetFilesToKeep(sub)` only checks files **directly** in the folder (`Directory.GetFiles` without `SearchOption.AllDirectories`). A folder whose own files are all non-keep types but whose subfolders contain video or preserve-list files is still listed as "empty". Clicking Delete recursively removes it, destroying the subfolder contents.

**Fix:** Either use `SearchOption.AllDirectories` in `GetFilesToKeep`, or skip folders whose subfolders were not themselves listed as empty.

---

## BUG-4: Cleanup parent/child double-delete throws exception

**Severity:** Medium
**File:** `SeriesOrganizer/Cleanup.cs` — `BtnDelete_Click`
**Manifest ref:** `docs/agents/project-manifest/constraints.md` § Cleanup Behavior

`CheckFolders` recurses depth-first and may list both a parent and its child as empty. The delete loop iterates all entries sequentially. If the parent is deleted first (recursively), the child no longer exists and `Directory.Delete` throws `DirectoryNotFoundException`.

**Fix:** Sort the deletion list deepest-first, or filter out entries whose parent is already in the list, or catch `DirectoryNotFoundException` and continue.

---

## BUG-5: Alias matching uses substring, causing false positives

**Severity:** Medium
**File:** `SeriesOrganizer/Main.cs` — `Scan()` (alias matching loop)
**Manifest ref:** `docs/agents/project-manifest/constraints.md` § Episode Recognition

Alias matching uses `search.IndexOf(alias)` — a plain substring check. A short alias like `"the"` matches any filename containing that substring (e.g., `the.office`, `mother`, `the.witcher` all match). There is no word-boundary enforcement.

**Fix:** Match aliases as whole words by checking that the character before and after the match is a space or string boundary.

---

## BUG-6: Last alias match wins, not first

**Severity:** Low
**File:** `SeriesOrganizer/Main.cs` — `Scan()` (alias matching loop)
**Manifest ref:** `docs/agents/project-manifest/data-flows.md` § 1 step 6

The inner alias-matching loop has no `break` after finding a match. If a filename matches aliases from multiple `KnownSeries` entries, the last match silently overwrites earlier ones. This is unlikely to cause visible problems unless two series share overlapping alias substrings, but the behavior is unintuitive.

**Fix:** Add `break` statements (inner and outer loop) after the first successful match, or document the last-wins behavior as intentional.

---

## BUG-7: `isRoot` parameter is dead code

**Severity:** Low
**File:** `SeriesOrganizer/Cleanup.cs` — `CheckFolders(string rootFolder, bool isRoot=false)`
**Manifest ref:** `docs/agents/project-manifest/constraints.md` § Cleanup Behavior

The `isRoot` parameter is declared and passed as `true` from the constructor call, but is never referenced inside the method body.

**Fix:** Remove the parameter, or implement the intended root-exclusion logic if the root folder should be exempt from the empty-folder list.
