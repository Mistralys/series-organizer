# Series Organizer User Guide

Series Organizer sorts downloaded TV episodes into a `Series Name/S01/` library. You keep a list of series (with optional alternate names), point the app at a folder of downloads, and it moves recognized episodes into your library.

Contents: [Install](#install-and-first-launch) · [Main window](#the-main-window) · [Series list](#managing-your-series) · [Scan](#scan) · [Organize](#organize) · [Unrecognized](#unrecognized-files) · [Clean up](#clean-up) · [Copy](#copy) · [Import/export](#import-and-export-the-series-list) · [Settings](#settings) · [Troubleshooting](#troubleshooting)

For where the app stores its data, see the [configuration reference](configuration.md).

## Install and first launch

### Download a release

Prebuilt downloads are attached to each release on the project's [GitHub Releases page](https://github.com/Mistralys/series-organizer/releases). A release is published when a version tag is pushed. Each one carries one self-contained archive per platform (no .NET installation needed):

| Platform | Archive |
|----------|---------|
| Windows (x64) | `SeriesOrganizer-{tag}-win-x64.zip` |
| Linux (x64) | `SeriesOrganizer-{tag}-linux-x64.tar.gz` |
| macOS (Apple silicon) | `SeriesOrganizer-{tag}-osx-arm64.tar.gz` |
| macOS (Intel) | `SeriesOrganizer-{tag}-osx-x64.tar.gz` |

`{tag}` is the version tag of the release. Unpack the archive and run the `SeriesOrganizer` executable (`SeriesOrganizer.exe` on Windows). The macOS download is a bare executable, not an `.app` bundle.

To run from source instead, see the [development guide](development.md).

### Unsigned binaries

Release binaries are not code-signed and not notarised, so the operating system may warn on first launch.

- **macOS:** Gatekeeper blocks unsigned downloads. Remove the quarantine flag once, then start the app:
  ```bash
  xattr -d com.apple.quarantine ./SeriesOrganizer
  ```
- **Windows:** SmartScreen may show a warning on first launch.
- **Linux:** the archives are `.tar.gz` so that the executable bit survives. If the file is not executable after unpacking, run `chmod +x SeriesOrganizer`.

<!-- TODO: verify: the exact SmartScreen click-through steps (not described in the project sources). -->

### Linux: add to the application menu

On Linux the menu bar has a **Setup** menu with **Add to Application Menu** and **Remove from Application Menu**. Adding writes a per-user launcher and icon (no administrator rights needed); you can then find the app in your desktop's application menu and pin it. If you move the application, run the item again to update the launcher. The Setup menu is hidden on other systems and when the app runs from Flatpak, Snap or through the `dotnet` host.

### One window at a time

Only one instance runs per user. Starting the app a second time brings the existing window to the front and exits. (On Wayland the desktop may only flag the window as needing attention.)

## The main window

The menu bar has **File** (**Settings...**, **Exit**) and **Series** (**Manage Series**). On macOS the menu appears in the system menu bar and Exit is not shown (use the standard Quit).

Below it:

- **Root folder** — the folder holding your downloads, with a **Browse...** button.
- **Target folder** — your library folder, with a **Browse...** button.
- Four buttons in workflow order: **1) Scan**, **2) Organize**, **3) Copy...**, **4) Clean up**, plus **Show unrecognized...**.
- A results list with the columns Name, Season, Episode, Filename and Prettified, and a status line.

Your root, target and copy folders are remembered between sessions.

## Managing your series

Open **Series → Manage Series**. The window lists your series with their aliases, sorted by name.

**Add a series:** enter a **Name** (required) and optionally an alias, then click **Add**. The list is saved immediately.

**Delete:** select a series and click **Delete selected**. This is saved immediately too.

How names and aliases work:

- **The name becomes a folder name**, so it must be valid on every operating system: it cannot be empty, cannot contain `\ / : * ? " < > |` or control characters, and cannot end with a dot or a space.
- **Aliases are alternate names** used to recognize files. Matching is case-insensitive. If you leave the alias empty, the series name (lower-cased) is used for matching.
- **Dots count as spaces** in file names: `the.show.name.s01e02.mkv` matches an alias of `the show name`. Other separators such as `_` and `-` are not treated as spaces.
- An alias matches only as whole words, at the start or end of the name or next to a space.
- Names and aliases must be unique, ignoring case. The window reports a duplicate name or an alias already used by another series.
- If two series could match the same file, the first series in the list order wins, then the first alias.
- The add form takes a single alias. A series can have several aliases only through [import](#import-and-export-the-series-list) or by editing `series.json` (see the [configuration reference](configuration.md)).
- `|` and `;` are ordinary characters in names and aliases.

When you close the Series window after changing the list, the main window clears its results and rescans if a root folder is set.

## Scan

1. Choose the **Root folder** (**Browse...** or type the path).
2. Click **1) Scan**.

The app searches the root folder and all subfolders for video files and matches each against your series. The video file types are `mkv`, `avi`, `mpg`, `mp4`, `wmv`, `mpeg` and `divx`.

An episode is recognized from a whole word of the file name that is either `S<season>E<episode>` in any letter case (`S01E02`) or exactly three digits, where the first digit is the season and the last two the episode (`101` means season 1, episode 1). A standalone year (`2019`, `(2019)` or `[2019]`) within the 20 years up to the current year is dropped from the name. Digits inside other words are left alone.

The results list shows each episode's series name, season, episode, original file name and a prettified name. The status line reports the number of episodes and unrecognized files found. If the root folder is missing or not set, a message explains it and the list stays empty.

Note: a video file that matches a series but contains no episode number is neither listed as an episode nor as unrecognized; the scan leaves it out silently.

## Organize

1. Choose the **Target folder** (your library).
2. Click **2) Organize**.

Each recognized episode is moved to `{target}/{Series Name}/S{nn}/{file}`, creating folders as needed. The button is enabled once a scan found episodes and a target folder is set.

- **There is no confirmation before files are moved, and the app cannot undo a move.**
- An existing file at the destination is never overwritten; the episode is counted as skipped.
- A single failure does not stop the run; it is recorded and the run continues.

A summary dialog shows the moved, skipped and failed counts and the first failures. If a root folder is set, a new scan runs afterwards.

## Unrecognized files

After a scan that found video files matching no series, **Show unrecognized...** opens a read-only window listing each file's name and full path. You cannot assign a file to a series from this window. To get those files recognized, add a series or alias in **Manage Series**; closing that window rescans.

## Clean up

After organizing, empty leftover folders often remain in the root folder. **4) Clean up** (enabled when a root folder is set) opens a window that searches for them.

- A folder counts as empty when it contains no video file and no preserved file (`iso`, `zip`, `rar`, `7z`, `msi`) at any depth.
- The root folder itself is never listed. Symbolic links and junctions are skipped, and a folder the app cannot read is treated as not empty.
- **Protected files:** a folder that contains a protected file, or a macOS bundle (a folder named `*.app`), is listed with a note naming those items. Deleting while such folders are listed asks for one confirmation, and **Cancel is the default button**. The protected extensions are configurable under [Settings](#settings).
- **Delete all** removes every listed folder (recursively). The list is then searched again and the status line shows how many folders were deleted and any failures.

## Copy

**3) Copy...** (enabled when a target folder is set) mirrors your library to a second place, such as a NAS or an external drive.

1. The **From** field shows your target folder (read-only).
2. Click **Browse...** next to **Copy to** and choose the destination. It is remembered.
3. Click **Copy now**. A progress bar shows files and bytes.

Only files that are missing at the destination, or differ in size or timestamp, are copied; source timestamps are kept. **Nothing is ever deleted at the destination.** The destination cannot be the library folder or inside it. While copying, the button reads **Cancel** and stops the copy between files; closing the window also cancels. The final status shows copied, skipped and failed counts and the first errors.

## Import and export the series list

In **Manage Series**:

- **Export...** writes your series list to a JSON file (suggested name `series.json`).
- **Import...** reads such a file and adds the valid entries to your list in one step. A dialog reports how many were added, how many already existed, how many were skipped because of an alias conflict, and how many were invalid, with the first names of each group.

Import accepts files exported by this app. It also accepts a Series Manager `series.json` (a plain JSON array): only each entry's `name` is imported, without aliases. A missing, unreadable, malformed or newer-format file is reported as one failure and nothing is added.

The exported file has the same format as the app's own `series.json`, so it is a convenient way to move your list to another machine or back it up. The list from the old Windows-only version is not migrated automatically; re-create it or import an exported list.

## Settings

Open **File → Settings...**. Language and theme apply as soon as you select them; if saving fails, the window shows a message and the choice lasts only until you close the application.

| Setting | Options |
|---------|---------|
| **Language** | **Automatic (system language)**, English, German, French. Automatic follows the operating system language and falls back to English. |
| **Theme** | **Dark** (default), **Light**, **System** (follows the operating system). |
| **Protected file extensions** | Files with these extensions are never deleted by cleanup. |

**Protected file extensions:** enter extensions separated by commas, spaces or new lines, then click **Apply**. Leading dots and letter case are ignored. Each entry must be 1 to 16 letters, digits, `-` or `_`; invalid entries are named in the status line and nothing is saved. An empty list removes all protection and asks for confirmation first (Cancel is the default). **Reset to defaults** restores the built-in list, which is:

`exe`, `dll`, `bat`, `cmd`, `com`, `ps1`, `sh`, `jar`, `appimage`, `dmg`, `pkg`, `deb`, `rpm`, `apk`

## Troubleshooting

- **A startup warning says a file was invalid or could not be read.** An invalid `settings.json` or `series.json` is renamed to `{file}.corrupt-{UTC timestamp}` and defaults (or an empty list) are used. An unreadable file is left untouched, defaults are used, and saving to it is disabled for that session. See the [configuration reference](configuration.md).
- **A file is not recognized.** Check that it is a supported video type, that a series name or alias appears in the file name as whole words, and that the name carries an episode token as described under [Scan](#scan).
- **The window renders in software on Linux.** This is intentional; see `SERIESORGANIZER_RENDERING` in the [configuration reference](configuration.md#environment-variables).
