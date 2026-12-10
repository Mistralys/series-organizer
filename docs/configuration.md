# Configuration Reference

Series Organizer keeps its data in two JSON files and reads two environment variables. Most settings are changed from the app itself (see the [user guide](user-guide.md)); edit the files by hand only while the app is closed.

## File location

Both files live in the `SeriesOrganizer` folder inside the per-user application data directory, as reported by .NET (`Environment.SpecialFolder.ApplicationData`):

| File | Purpose |
|------|---------|
| `{ApplicationData}/SeriesOrganizer/settings.json` | User settings. |
| `{ApplicationData}/SeriesOrganizer/series.json` | The series list. |
| `{ApplicationData}/SeriesOrganizer/instance.lock` | Single-instance lock. Do not edit or delete it. |

On Windows `{ApplicationData}` is `%APPDATA%`. <!-- TODO: verify: the concrete Linux and macOS locations (resolved by .NET, typically ~/.config on Linux) were not checked in this repository. -->

## File handling rules

Both files are read and written the same way:

- JSON with camelCase keys, written indented. Comments and trailing commas are accepted when reading.
- Writes are atomic (temporary file, then replace).
- Unknown top-level keys are kept when the app saves. Unknown keys inside individual series entries are not.
- **Invalid (corrupt) file:** renamed to `{file}.corrupt-{UTC timestamp}`; defaults are used (an empty list for `series.json`). One warning dialog is shown at start-up.
- **Unreadable file** (for example a permission problem): left untouched; defaults are used and saving to that file is disabled for the session, so it is never overwritten.

## settings.json

All keys are optional; a missing key takes its default. The file is not versioned.

| Key | Type | Default | Meaning |
|-----|------|---------|---------|
| `lastRootFolder` | string or null | null | Root folder (downloads). Updated whenever it changes. |
| `lastTargetFolder` | string or null | null | Target folder (library). Updated whenever it changes. |
| `lastCopyToFolder` | string or null | null | Destination of the Copy window. A stored folder that no longer exists is cleared when the window opens. |
| `theme` | `"dark"`, `"light"` or `"system"` | `"dark"` | Colour theme. |
| `language` | `"en"`, `"de"`, `"fr"` or null | null | UI language. Null or absent follows the system language, then falls back to English. |
| `cleanupProtectedExtensions` | array of strings or null | null | Extensions (lower case, no leading dot) that cleanup never deletes. |

`cleanupProtectedExtensions` semantics:

- **Null or absent:** the built-in defaults apply (below). The app stores null whenever the list in the Settings window equals the defaults, so later changes to the defaults reach you.
- **Empty array `[]`:** no protection at all; this is honoured.
- **Any other list:** used as written, after normalisation (trimmed, leading dots removed, lower-cased).

Default protected extensions:

`exe`, `dll`, `bat`, `cmd`, `com`, `ps1`, `sh`, `jar`, `appimage`, `dmg`, `pkg`, `deb`, `rpm`, `apk`

Besides these, a directory named `*.app` (a macOS bundle) is always treated as protected.

Example:

```json
{
  "lastRootFolder": "/downloads/tv",
  "lastTargetFolder": "/media/library",
  "theme": "dark",
  "language": "de",
  "cleanupProtectedExtensions": ["exe", "sh", "iso"]
}
```

When editing the file by hand, write extensions without dots and in lower case, as the Settings window would store them.

## series.json

```json
{
  "version": 1,
  "series": [
    { "name": "The Show", "aliases": ["the show", "ts"] },
    { "name": "Another Show", "aliases": [] }
  ]
}
```

| Key | Type | Meaning |
|-----|------|---------|
| `version` | integer | Format version, currently `1`. A file without the key is read as version 1. Import rejects any other version. |
| `series` | array | The entries, in matching-priority order. |
| `series[].name` | string | The series name; also the folder name in the library. |
| `series[].aliases` | array of strings | Alternate names used to recognize files. |

Rules the app enforces when adding or importing (hand-edited files are not validated the same way, so follow them yourself):

- A name must be non-empty, must not contain `\ / : * ? " < > |` or control characters, must not be `.` or `..`, and must not end in a dot or a space.
- Names and aliases are compared case-insensitively; duplicates and alias conflicts between series are rejected.
- An empty alias list means the lower-cased name is used for matching.
- Matching is case-insensitive and on word boundaries; dots in file names count as spaces. If several series match, the first series in file order wins, then the first alias.

The window's add form supports one alias; several aliases per series require import or editing this file. An exported series list has this same format and can be copied into the config folder.

The Series Manager format (a bare JSON array of objects with a `name`) is accepted by **Import** only, not as `series.json`.

## Environment variables

| Variable | Value | Effect |
|----------|-------|--------|
| `SERIESORGANIZER_ALLOW_MULTIPLE` | `1` | Turns off the single-instance guard so several instances can run (intended for developer runs, such as a debug build next to an open copy). Instances then overwrite each other's `settings.json` and `series.json`. Any other value keeps the guard on. |
| `SERIESORGANIZER_RENDERING` | `gpu` | Linux only. By default the app renders in software, because GPU rendering through XWayland crashed in the NVIDIA GL driver while resizing. Set to `gpu` (case-insensitive) to let Avalonia choose GPU rendering. Ignored on Windows and macOS. |

Example:

```bash
SERIESORGANIZER_RENDERING=gpu ./SeriesOrganizer
```
