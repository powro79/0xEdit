# 0xEdit

0xEdit is a hex editor for Windows. Edit bytes in hex or ASCII, inspect their numeric values, and compare two versions of a binary file. Version 1.7.1 includes the interface and offline guide in 53 locales across 47 languages.

[Download 0xEdit 1.7.1](https://github.com/powro79/0xEdit/releases/tag/v1.7.1) · [Microsoft Store](https://apps.microsoft.com/detail/9N6KD8P8LC35) · [Privacy policy](https://powro79.github.io/privacy-policies/0xedit/) · [Release checks](docs/release-checks.md)

![0xEdit showing a PNG file in the hex editor and data inspector](store/media/desktop/en-US/header.png)

[View the editor in dark mode](store/media/desktop/en-US/dark.png) · [Screenshots and guides in 53 locales](store/Languages.md)

## Getting started

Run `0xEdit.exe` on Windows with .NET Framework 4.8. The editor opens with an empty workspace. Press **Ctrl+O** to open a file, drag files into the window, or choose **File → Open example** to explore the bundled PNG. You can also open several files from PowerShell.

```powershell
.\0xEdit.exe "C:\Images\aurora.png" "C:\Images\aurora-revised.png"
```

Opening files from File Explorer or PowerShell brings the running editor forward and opens each file in its own tab. If a file is already open, its tab is selected.

Use **+** on the tab strip to create a file. A dot beside a filename marks unsaved changes.

Tabs stay on one row. When they don't all fit, hover over the row and scroll the mouse wheel up for earlier tabs or down for later tabs. The left and right arrows do the same. Scrolling keeps the current file active. Use the down arrow to pick from all open files. Hover over a filename in the list to see its full path.

Drag a tab by its name and release at the vertical line to move it. Hold near either end of the visible tabs to scroll farther. Moving a tab keeps the same file active. Press **Esc** or release outside the row to cancel.

The status bar shows the file state, size, offset and selection length. **HEX** or **ASCII** identifies the active pane, followed by **Insert** or **Overwrite**. Choose **View → Color theme** for Light, Dark, or 24 palettes grouped under Classic, Seasons, Holidays, Places, and Elements.

**File → Recent files** remembers the 20 most recently opened paths. Choose a path to reopen it or select its existing tab. **Clear history** empties the list and leaves the files on disk.

**Portable edition.** Choose **File → Explorer integration → Add or update Explorer command** to add **Edit with 0xEdit** for your Windows account. On Windows 11, right-click one or more files and choose **Show more options** to find it. Use **Remove Explorer command** to remove it, or add it again after moving the executable.

**Microsoft Store edition.** Windows registers **Edit with 0xEdit** in the main Windows 11 right-click menu when you install the package. Select one or more files to open them in the Store edition. Uninstalling the package removes its command. The portable edition’s command is independent.

## Editing

- Click a byte and type two hexadecimal digits. The first digit changes the high nibble immediately. Undo restores the entire byte after you finish the pair.
- Press **Tab** to switch between hex and ASCII input. **Insert** toggles insert and overwrite modes. Typing at the end of a file appends bytes.
- Drag or use **Shift** with the arrow keys to select bytes. Typing or pasting over a selection replaces the whole selection. **Edit → Select block** (**Ctrl+E**) accepts a start offset and length in hexadecimal or decimal.
- **Edit → Fill selection** (**Ctrl+Shift+F**) repeats a hex pattern over the selected bytes. Use the default `00` to clear a range, or enter a pattern such as `AA 55`. The preview shows `AA 55 AA 55 AA` for a five-byte selection. The fill preserves the selection and file length, even in Insert mode. **Ctrl+Z** undoes the entire fill. Press **Esc** to cancel while 0xEdit checks the existing bytes. Canceled or identical fills leave undo and redo history intact.
- Copy from the hex pane to get space-separated hex text, or from the ASCII pane to get text. Copies also carry the original bytes for lossless pasting between 0xEdit windows. Clipboard copies support up to 16 MiB. **File → Save selection as** streams larger selections directly to a file.
- **Search → Find** (**Ctrl+F**) accepts hex bytes or case-sensitive text. Choose **ASCII**, **Windows-1252**, **UTF-8**, **UTF-16 LE**, **UTF-16 BE**, **UTF-32 LE**, or **UTF-32 BE** from the search format list. Hex searches accept **??** for one arbitrary byte. For example, `49 44 ?? 00` matches both `49 44 01 00` and `49 44 FF 00`. Text searches match the exact encoded bytes. Both wrap in either direction and include unsaved edits.
- **Search → Replace** (**Ctrl+H**) opens the replacement options. Both fields use the selected format. **Replace** changes the first match at or after the start of the selection or caret, wrapping if needed. **Replace all** changes every non-overlapping match in the active file in one undo step. A replacement can have a different byte length. In hex mode, enter literal replacement bytes without wildcards. If you leave **Replace with** empty, running **Replace** or **Replace all** deletes the matched bytes. Press **Esc** to cancel a scan in progress.
- The data inspector interprets bytes starting at the caret or the first selected byte. Switch the byte order to inspect integers and IEEE 754 floating-point values. The distribution chart groups the first 64 KiB into 32 buckets.
- **View → Calculate SHA-256** hashes the current selection, or the whole document when the selection is empty. The result includes unsaved edits.

## Compare files

Choose **File → Compare files** (**Ctrl+Shift+C**). Select an open tab on each side or use **Browse** to choose a file from disk. Open tabs include unsaved edits, so you can compare an edited tab with its saved file.

The read-only view aligns insertions and deletions by default. Each pane shows its own file offsets. A `--` marks a gap opposite an inserted or deleted byte. Difference cells are highlighted in both hex and ASCII, and **F7** and **Shift+F7** jump between changed ranges. Clear **Align insertions and deletions** to compare at the same offsets. Alignment uses matching byte sequences to resynchronize large inputs. Repeated sequences can admit several possible alignments.

![Two versions of a PNG with differing bytes highlighted in pink in both the hex and ASCII columns](store/media/desktop/en-US/compare.png)

## Keyboard shortcuts

| Action | Shortcut |
| --- | --- |
| New, open, save | Ctrl+N, Ctrl+O, Ctrl+S |
| Save as | Ctrl+Shift+S |
| Undo, redo | Ctrl+Z, Ctrl+Y |
| Cut, copy, paste | Ctrl+X, Ctrl+C, Ctrl+V |
| Select all, select block | Ctrl+A, Ctrl+E |
| Fill selection | Ctrl+Shift+F |
| Find, next match, previous match | Ctrl+F, F3, Shift+F3 |
| Replace | Ctrl+H |
| Compare files | Ctrl+Shift+C |
| Next or previous difference (comparison window) | F7, Shift+F7 |
| Go to offset | Ctrl+G |
| Beginning or end of file | Ctrl+Home, Ctrl+End |
| Next or previous file | Ctrl+Tab, Ctrl+Shift+Tab |
| Close file | Ctrl+W |

## Files and settings

0xEdit uses 64-bit offsets. A piece table references ranges in the original file and stores newly typed or pasted bytes in memory. A fill stores one copy of the pattern regardless of the selection size. Undo and redo reuse those ranges. The hex grid reads the visible rows, and searches scan in chunks.

Saving writes the edited document to a temporary file in the destination directory and replaces the destination after flushing the new contents. Allow enough disk space for the full output. Undo history remains available after saving. Closing a modified tab prompts you to save.

The portable edition uses `%LOCALAPPDATA%\0xEdit\settings.xml` for the language preference, color theme and up to 20 recent file paths for your Windows account. On first use, 0xEdit imports its previous .NET `user.config` for this executable, or the most recently updated 0xEdit profile if the executable moved. Close 0xEdit and delete `settings.xml` to restore the defaults. The bytes-per-row selector above the hex grid changes the row width for the active tab.

The Store edition uses `%LOCALAPPDATA%\Packages\<package-family>\LocalState\settings.xml`. It imports existing portable settings, including recent paths, once. Changes in either edition then stay separate.

## Build and test

Run these commands from the project directory in PowerShell. The build script uses the C# compiler included with .NET Framework. You can also open `0xEdit.csproj` in Visual Studio with the .NET Framework 4.8 targeting pack.

```powershell
.\build.ps1
.\build.ps1 -ValidateLocalization
.\build.ps1 -Test
.\bin\Release\0xEdit.Tests.exe --ui
```

Use `-ValidateLocalization` to check the 53 catalogs, guides, publication records, media and embedded language fallback offline. The full `-Test` run includes those checks. See the [report and exception guide](docs/localization-validation.md).

The [Windows desktop checks](docs/desktop-validation.md) exercise localized workflows at multiple window sizes, save screenshots and compare the promotional scenes with their local references.

The release executable is `bin\Release\0xEdit.exe`. The core tests cover randomized edits, undo history, save failures, selection fills and exports, searches, numeric conversion and native clipboard data. The large-file test exercises offsets and a fill spanning more than 4 GiB on NTFS. The UI tests exercise the Windows Forms controls in a Windows desktop session.

See the [Microsoft Store guide](store/README.md) to build the MSIX, test the Windows 11 Explorer command and prepare a submission.

Choose **View → Language** to switch languages while editing. Select **Use Windows language** to follow your Windows display preferences again. Open **Help → User guide** for offline instructions or browse the [guides by language](docs/user-guides.md).

See the [localization guide](docs/localization.md) for the registry, resource format, terminology and tests. The [publication guide](store/Listing.md) describes the localized Store, website and release copy.

For ongoing work, follow the [incremental translation workflow](docs/translation-maintenance.md) and [publication preview and comparison procedure](store/Publication.md). The [final report in French](docs/localization-report.md) records the first multilingual review and coverage by locale.

## Contact

You can also find these links in **Help → About 0xEdit**.

- The 0xedit.com domain redirects to this GitHub repository. The public privacy notice is hosted separately on GitHub Pages.
- Email — [info@0xedit.com](mailto:info@0xedit.com)

## License

The source and bundled example are available under the [MIT License](LICENSE).
