# Plan

## Plan Audit Cycles
- Audits: 1 — Plan Auditor v1.11.0
- Architectural Reviews: none — Plan Architect Reviewer v2.3.4

## Prior Project Context

- The ledger holds no prior projects and no repository-scoped insights for `series-organizer` (`total_projects: 0`; `ledger_search_insights` returned nothing). The global insights returned concern unrelated stacks and did not inform this plan. The two earlier plans in `docs/agents/plans/` (`2026-08-26-manifest-audit-bugfixes` and `2026-08-26-manifest-audit-bugfixes-rework-1`) are the lineage; `rework-1/synthesis.md` is the source of this plan's items.
- Strategic vision: short-term is unset, mid-term is "make the app cross-platform", long-term is "keep the app functional on all platforms". Both fixes are platform-neutral string and validation logic that stay valid when the app is ported, so they do not conflict with that direction.
- Freshness: this plan was refreshed on 2026-12-09. The code and manifest were re-verified against the working tree, and the plan had not been executed at that point. Line references were corrected, and the `Structural Improvements`, `Deferred Items` and `Prior Project Context` sections were added.

## Summary

This rework plan addresses two actionable code insights from the [prior synthesis](../2026-08-26-manifest-audit-bugfixes-rework-1/synthesis.md): (1) aligning the scan detection loop's alias matching with the already-fixed stripping loop's forward-scanning pattern, and (2) extending the Series add-form's duplicate check to detect alias-level collisions, not just name-level. Both are inline modifications to existing files with no new abstractions.

## Architectural Context

Series Organizer is a fat-form WinForms application with a singleton `SeriesRegistry` that holds `KnownSeries` entries. Each entry has a `Name` and an `Aliases` string (defaulting to `Name.ToLower()` when empty). The `Main.Scan()` method iterates all video files and attempts to match each against registry entries by searching for aliases in the lowercased filename — first-match-wins. The `Series` form validates user input before adding entries to the registry.

Key files:
- `SeriesOrganizer/Main.cs` — scan/detection/stripping logic (`Scan()`; detection loop at L160–L175, stripping loop at L185–L201)
- `SeriesOrganizer/Series.cs` — add-series validation (`Add()`)
- `SeriesOrganizer/KnownSeries.cs` — alias resolution (`Aliases` L27–L35, `AliasList` L37–L41)
- `SeriesOrganizer/SeriesRegistry.cs` — `Add(name, alias)` (L40), reached only after `Series.Add()` validation passes

## Approach / Architecture

Both fixes are inline edits within existing methods, consistent with the fat-form architecture:

1. **Detection loop fix:** Replace the single `IndexOf` call in the detection block with a `while` loop that scans forward through all substring occurrences, checking word boundaries at each position — identical structure to the stripping loop that was fixed in the prior rework.

2. **Alias collision check:** After the existing name-duplicate check in `Series.Add()`, compute the new entry's effective alias and compare it case-insensitively against every existing entry's `AliasList`. Show a warning `MessageBox` and abort on conflict.

## Rationale

- **Detection alignment:** The synthesis identified a concrete bug: if an alias appears as a non-boundary-aligned substring earlier in the filename, the detection loop stops looking. The stripping loop was already fixed to scan forward — detection should use the same pattern for consistency and correctness.
- **Alias collision:** The first-match-wins scan behavior means two series with the same alias produce unpredictable results depending on registry ordering. Preventing this at entry time is the cheapest guard.
- **Case-sensitivity trade-off (accepted, per audit finding):** the collision check compares aliases with `OrdinalIgnoreCase`, while `Main.cs`'s detection `IndexOf` remains case-sensitive against an already-lowercased `search` string. This means the guard is intentionally more conservative than the scan engine — it can reject an uppercase-containing alias (e.g., `"TheFlash"`) that would never actually collide with a same-letters lowercase alias during a real scan (since the case-sensitive `IndexOf` would treat them as distinct). This is a known, accepted trade-off (favoring a stricter guard over exact scan-parity), not an oversight.

## Considered Alternatives

| Decision | Chosen Shape | Alternatives Considered | Trade-Off Summary |
|----------|--------------|-------------------------|-------------------|
| Detection forward-scan | `while` loop with `IndexOf(alias, pos)` advancing on boundary failure | Regex with `\b` word boundaries | The `while`/`IndexOf` pattern is already established by the stripping loop; regex would introduce a different matching model and risk subtle boundary-definition differences (regex `\b` treats digits as word characters, which would change behavior) |
| Alias collision scope | Exact alias equality (case-insensitive) | Substring-with-boundary overlap check | Exact equality catches the direct collision case (two series matching identical filenames). Substring overlap is complex, has edge cases, and would flag legitimate non-conflicting aliases (e.g., "flash" and "the flash" can coexist if the user intends them to match different filename patterns) |

## Pattern Alignment

- **Word-boundary `IndexOf` + `while` forward scan** — follows the pattern established by the stripping loop in `SeriesOrganizer/Main.cs` (L185–L201). The detection loop currently departs from this pattern; this plan aligns it.
- **Validation-then-MessageBox-then-return** — follows the guard pattern established in `Series.Add()` for delimiter validation (L43–L51) and name duplicate check (L53–L61). The new alias collision check uses the same structure.

## Structural Improvements

| Structure | Observation | Decision | Reason |
|-----------|-------------|----------|--------|
| `SeriesOrganizer/Main.cs` detection and stripping loops | Both loops repeat the word-boundary predicate (`startOk`/`endOk`) and the forward `IndexOf` scan. A shared helper such as `FindAliasAtBoundary(string search, string alias, int start)` would remove the duplication. | Rejected | `Scan()` is a long method in a fat form. Extracting a helper there is a broader refactor than the two-line bug fix this plan funds. The stripping loop mutates `search` mid-scan, so a helper would need a different contract for each caller. Step 1 aligns the two loops structurally so that a later extraction is mechanical. |
| `SeriesOrganizer/Series.cs` `Add()` | The "effective alias" rule (explicit alias, else `Name.ToLower()`) is duplicated from `KnownSeries.Aliases`. | Rejected | Reusing it would mean constructing a throwaway `KnownSeries`, or exposing a static helper on `KnownSeries`. That adds public API surface (and an `api-surface.md` change) for one call site. The plan documents the mirroring in Step 2's notes instead. |
| `SeriesOrganizer/Series.cs` `Add()` | The validation guards are inline and growing (delimiter, name, alias). | Rejected | At three guards they are still readable. Extracting a `Validate()` method belongs with a future plan that adds a fourth rule or a test project. |

## Detailed Steps

### Step 1 — Align detection loop with forward-scanning pattern

**File:** `SeriesOrganizer/Main.cs`

Replace the detection block (L160–L175) that uses a single `IndexOf` call with a `while` loop that scans forward through all occurrences, breaking on the first boundary-aligned match.

**Current code (detection block):**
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

**Replacement code:**
```csharp
foreach (KnownSeries item in registry.Series) {
    foreach (string alias in item.AliasList) {
        int pos = 0;
        while ((pos = search.IndexOf(alias, pos)) >= 0)
        {
            bool startOk = pos == 0 || search[pos - 1] == ' ';
            bool endOk = (pos + alias.Length) == search.Length || search[pos + alias.Length] == ' ';
            if (startOk && endOk)
            {
                found = item;
                break;
            }
            pos += alias.Length;
        }
        if (found != null) break;
    }
    if (found != null) break;
}
```

**Changes:**
- Inner `foreach` body: single `IndexOf(alias)` replaced with `while ((pos = search.IndexOf(alias, pos)) >= 0)` loop.
- On boundary failure: `pos += alias.Length` advances past the non-aligned match.
- On boundary success: sets `found` and `break`s out of the `while` loop.
- Added `if (found != null) break;` after the `while` loop to exit the inner `foreach` (alias loop) when a match is found.
- Outer `if (found != null) break;` remains to exit the series loop.

### Step 2 — Add alias collision detection to Series.Add()

**File:** `SeriesOrganizer/Series.cs`

After the existing name-duplicate check (L53–L61), before `registry.Add(name, alias)` (L63), add an alias collision check.

**Insert after the name-duplicate guard block:**
```csharp
var effectiveAlias = alias.Length > 0 ? alias : name.ToLower();
var conflicting = registry.Series.FirstOrDefault(s =>
    s.AliasList.Any(a => a.Equals(effectiveAlias, StringComparison.OrdinalIgnoreCase)));

if (conflicting != null)
{
    MessageBox.Show(
        string.Format("The alias \"{0}\" conflicts with existing series \"{1}\".", effectiveAlias, conflicting.Name),
        "Alias Conflict",
        MessageBoxButtons.OK,
        MessageBoxIcon.Warning);
    return;
}
```

**Notes:**
- `effectiveAlias` mirrors the `KnownSeries.Aliases` getter logic: use the explicit alias if provided, otherwise fall back to `name.ToLower()`.
- `FirstOrDefault` + `Any` + `OrdinalIgnoreCase` checks all existing entries' alias lists for an exact case-insensitive match.
- `System.Linq` is already imported in `Series.cs` (L7).
- The error message names both the conflicting alias and the existing series to help the user understand the conflict.

### Step 3 — Update project manifest

**File:** `docs/agents/project-manifest/constraints.md`

In the **Series Registry** section, update the paragraph about duplicate-name rejection to also mention alias collision detection:

> The `Series` form rejects adding a series whose name matches an existing entry case-insensitively, showing a `MessageBox` warning. It also rejects entries whose effective alias (explicit alias or lowercased name) matches any alias of an existing entry, preventing ambiguous first-match-wins scan results.

In the **Episode Recognition** section, update the alias-matching description to note that detection uses forward scanning:

> Alias matching uses `IndexOf` with **word-boundary enforcement** and **forward scanning**: if the first substring occurrence is not word-boundary-aligned, the search advances past it and continues looking for later occurrences. The character immediately before the match must be a space or the start of the string, and the character immediately after the match must be a space or the end of the string.

**File:** `docs/agents/project-manifest/data-flows.md`

In **§ 1 (Scan)**, step 6: clarify that detection uses forward scanning, not a single `IndexOf`:

> The normalized string is searched for each alias in `SeriesRegistry.Series[n].AliasList` using word-boundary-aware `IndexOf` with forward scanning — if the first substring match fails the boundary check, the search advances and tries the next occurrence. **First match wins** — ...

In **§ 3 (Series Management)**, step 3: add alias collision check to the validation description:

> input is validated for reserved delimiters (`|`, `;`), checked case-insensitively against existing series names, and checked for alias conflicts against all existing entries' aliases; a duplicate name or alias conflict shows a `MessageBox` warning and aborts the add

## Dependencies
- Step 2 depends on Step 1 only in the testing sense (detection must be correct for alias collision to be meaningful). Implementation can proceed independently.
- Step 3 depends on Steps 1 and 2 (documents the new behaviors).

## Required Components
- `SeriesOrganizer/Main.cs` — modify detection loop
- `SeriesOrganizer/Series.cs` — add alias collision guard
- `docs/agents/project-manifest/constraints.md` — update constraint descriptions
- `docs/agents/project-manifest/data-flows.md` — update flow descriptions

## Assumptions
- Each `KnownSeries` in practice has exactly one alias (since `|` is banned from user input and is the entry delimiter in serialization). The code handles `AliasList` generically but this assumption simplifies reasoning about the collision check.
- The existing `String.IndexOf` call in the detection loop is case-sensitive and operates on already-lowercased data. This behavior is preserved.
- The new alias collision check's case-insensitive comparison is deliberately stricter than the scan engine's case-sensitive matching (see Rationale). This discrepancy is accepted, not reconciled, by this plan.

## Constraints
- No new files, classes, or abstractions — inline edits only (fat-form architecture).
- No `using` directives need to be added — `System.Linq` is already imported in `Series.cs`.
- Windows-only, .NET Framework 4.7.2.

## Out of Scope
- Aligning the detection `IndexOf` to use `StringComparison.OrdinalIgnoreCase` (the search string is already lowercased; changing comparison semantics is a separate concern).
- Detecting substring-with-boundary alias overlap (e.g., "flash" partially matching "the flash") — this is complex and aliases like these can legitimately coexist for different matching intents.
- Adding a test project — the solution has no test infrastructure (documented constraint).

## Acceptance Criteria

- AC-01: When a filename contains a non-boundary-aligned occurrence of an alias followed by a boundary-aligned occurrence later in the string, detection correctly matches the series (forward-scanning detection).
- AC-02: When a user attempts to add a series whose effective alias (explicit or defaulted from name) exactly matches (case-insensitive) any existing series' alias, a `MessageBox` warning is shown and the entry is not added.
- AC-03: The existing name-duplicate check still works as before (not regressed by the alias check).
- AC-04: `constraints.md` and `data-flows.md` are updated to document the new behaviors.

## Testing Strategy

No test project exists. Verification is by code inspection — confirm the modified code paths match the plan's specified logic exactly, and that all existing guard clauses remain in place.

## Test Plan

- Manual inspection of `Main.cs` detection loop — verify the `while` loop structure matches the stripping loop, and that `found` + `break` chain exits both inner and outer loops — covers AC-01.
- Manual inspection of `Series.cs` alias collision guard — verify `effectiveAlias` computation mirrors `KnownSeries.Aliases` getter, `FirstOrDefault`/`Any` checks all entries, and the `MessageBox`+`return` guard follows the established pattern — covers AC-02.
- Manual inspection that the name-duplicate check block is unchanged — covers AC-03.
- Review `constraints.md` and `data-flows.md` diffs — covers AC-04.

## Documentation Updates

- `docs/agents/project-manifest/constraints.md` — update Series Registry section (alias collision) and Episode Recognition section (forward-scanning detection)
- `docs/agents/project-manifest/data-flows.md` — update § 1 step 6 (forward scanning) and § 3 step 3 (alias collision validation)

## Deferred Items

| # | Deferred Item | Origin | Reason Deferred | Notes |
|---|---------------|--------|-----------------|-------|
| 1 | Create a test project covering `Main.Scan()` detection and `Series.Add()` validation | `AGENTS.md` §4 ("New feature requires tests") | The solution has no test infrastructure, and the classes under change are tightly coupled to WinForms and `Settings.Default`. A seam would be needed first, which exceeds this plan's blast radius. | Reconsider if the cross-platform mid-term goal makes the scan logic worth extracting into a testable class. |
| 2 | Align detection `IndexOf` to `StringComparison.OrdinalIgnoreCase` (or lowercase aliases on entry) | Audit finding 1 (`audit.md`) | Changes scan comparison semantics, so it is a separate concern. | This would also remove the case-sensitivity mismatch accepted in the Rationale. |

## Risks & Mitigations

| Risk | Mitigation |
|------|------------|
| **Detection `while` loop could infinite-loop if `pos` is not advanced** | The `pos += alias.Length` on boundary failure guarantees forward progress; `search.Remove()` in the stripping loop (different code path) also guarantees forward progress. Both patterns are verified by inspection. |
| **Alias collision check could be too strict, rejecting intentional duplicates** | The check only blocks exact case-insensitive alias equality. Users who want to create series with the same alias would need to rename one — which is correct behavior since first-match-wins makes same-alias entries ambiguous. |

## Recommended Workflow
- **Workflow:** standalone
- **Rationale:** Two small inline edits within well-understood patterns — a single developer session with self-review is sufficient.
