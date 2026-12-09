# Research Brief

## Scope Sketch

- **Scan detection loop** — `SeriesOrganizer/Main.cs` — modification (align detection with stripping pattern)
- **Add-series validation** — `SeriesOrganizer/Series.cs` — modification (add alias collision check)
- **Project manifest** — `docs/agents/project-manifest/` — modification (document updated behaviors)

## Area: Scan Detection Loop

### Verified References
- `SeriesOrganizer/Main.cs` (L163–L177): Detection loop uses single `search.IndexOf(alias)` call. If the first substring match fails the word-boundary check (`startOk`/`endOk`), no further occurrences are tried for that alias. The series is skipped even if a later occurrence in the string would satisfy the boundary.
- `SeriesOrganizer/Main.cs` (L185–L199): Stripping loop (fixed in prior rework) uses `while ((pos = search.IndexOf(alias, pos)) >= 0)` with forward scanning — correctly advances `pos` past non-boundary-aligned matches.

### Patterns & Conventions
- Word-boundary enforcement pattern: `startOk = pos == 0 || search[pos - 1] == ' '` and `endOk = (pos + alias.Length) == search.Length || search[pos + alias.Length] == ' '` — established in both detection and stripping blocks — `SeriesOrganizer/Main.cs`
- First-match-wins: outer series loop and inner alias loop both `break` on the first boundary-aligned hit — `SeriesOrganizer/Main.cs` (L169–L177)

### Constraints
- Detection must preserve the first-match-wins behavior (break out of both loops on the first boundary-aligned match)
- The `found` variable must be set before the inner `break`, and the outer `if (found != null) break;` must remain

## Area: Add-Series Validation

### Verified References
- `SeriesOrganizer/Series.cs` (L38–L45): Delimiter validation — rejects names/aliases containing `|` or `;`
- `SeriesOrganizer/Series.cs` (L54–L62): Name duplicate check — `registry.Series.Any(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase))`
- `SeriesOrganizer/KnownSeries.cs` (L30–L36): `Aliases` getter — returns `Name.ToLower()` when `aliases` field is empty, otherwise returns raw `aliases` string
- `SeriesOrganizer/KnownSeries.cs` (L38–L43): `AliasList` getter — `Aliases.Split('|')` — always returns single-element array in practice because `|` is banned from user input and is the entry delimiter in serialization
- `SeriesOrganizer/SeriesRegistry.cs` (L42–L47): `Add()` method — creates `KnownSeries(name, alias)` and adds to list

### Patterns & Conventions
- Validation pattern in `Series.Add()`: check → `MessageBox.Show(warning)` → `return` — established by delimiter check and name duplicate check — `SeriesOrganizer/Series.cs`
- Case-insensitive comparison using `StringComparison.OrdinalIgnoreCase` — `SeriesOrganizer/Series.cs` (L54)
- `System.Linq` already imported — `SeriesOrganizer/Series.cs` (L5)

### Constraints
- Effective alias for a new entry: `alias` if non-empty, `name.ToLower()` if empty (mirrors `KnownSeries.Aliases` getter)
- `|` is banned from user input, so `AliasList` always has exactly one element per entry — collision check can compare single alias strings
- Collision check should be case-insensitive to match the scan's lowercased comparison

## Area: Project Manifest

### Verified References
- `docs/agents/project-manifest/constraints.md` (L49–L51): Documents duplicate-name validation — needs alias collision note
- `docs/agents/project-manifest/constraints.md` (L56–L60): Documents word-boundary-aware alias detection — needs detection forward-scan note
- `docs/agents/project-manifest/data-flows.md` (L18–L20): Documents detection using word-boundary-aware `IndexOf` — needs forward-scan note
- `docs/agents/project-manifest/data-flows.md` (L42–L43): Documents add validation — needs alias collision note
- `docs/agents/project-manifest/api-surface.md`: No signature changes expected

## Strategic Context
No repository-specific strategic vision or prior project history found in the ledger. No directly relevant insights retrieved.
