# 0xEdit terminology

Use these meanings in the interface, accessibility labels, documentation, release notes and Microsoft Store copy. The source language is US English. Consult the [translation guide](translation-guide.md) before choosing a local term. Record a market-specific decision here with its locale, context and reviewer when it resolves a recurring ambiguity.

## Shared vocabulary

| Source term | Meaning in this editor | Translation constraint |
| --- | --- | --- |
| File / document | A file has a path on disk. A document can be new or contain edits that have not been saved. | In a warning, identify the copy that would be replaced. |
| Tab / active tab | The tab selects a document. Scrolling the strip can reveal more tabs without selecting one. | Distinguish the control from the Tab key and a tab character. |
| Selection / caret | A highlighted range / an insertion position. | State the scope of an action when the selection is empty. |
| Modified / saved | The current document differs from or matches the saved revision. | “Modified” does not by itself mean the file on disk changed. |
| Save as / overwrite | Choose a destination / replace existing data at that destination. | Preserve the question, target and explicit consequence of confirmation. |
| Recent files / clear history | A list of up to 20 local file paths. Clearing the list leaves the files intact. | Avoid words suggesting that documents or their contents will be deleted. |
| Find / match / replace all | Search action / one result / apply a replacement in the stated scope. | Keep matches distinct from files, bytes and occurrences skipped. |
| Undo / redo | Reverse or reapply an edit. | Use the same verbs on the menu, in help and in accessibility labels. |
| Color theme / palette | A named group of display colors. | Localize the label only. Preserve the stored theme name and palette key. |
| File Explorer / Edit with {0} | A Windows shell command with the product name as argument. | Follow localized Windows terminology. Match the actual command in each edition. |
| Portable edition / Microsoft Store edition | The standalone executable / the packaged desktop app. | Their preferences are separate after the initial import. Keep instructions specific to the edition. |

## 0xEdit vocabulary

| Source term | Meaning in this editor | Translation constraint |
| --- | --- | --- |
| Byte / nibble | Eight bits / four bits. Two hex digits represent one byte. | Keep byte counts separate from character counts and bits. |
| Hex / ASCII | Two views of the same bytes. | Preserve ASCII, sample values and the order of the bytes. |
| Offset / length | Zero-based byte position / number of bytes in a range. | Avoid wording that implies a line number or physical memory address. |
| Insert / overwrite | Add bytes and shift later positions / edit bytes in place. | Distinguish the editing mode from confirming a disk overwrite. |
| Fill selection / pattern | Repeat bytes over a selection, truncating the last repetition if necessary. | State that the length stays fixed. Preserve the byte pattern. |
| Wildcard byte | A search token matching any one byte. | Preserve `??`. The replacement field takes literal bytes. |
| Byte order / little endian / big endian | How multiple bytes form one numeric value. | Do not imply that changing the inspector rewrites the file. |
| Data inspector / byte distribution | Interpret bytes numerically / show a histogram for up to the first 64 KiB. | Keep the sample limit and data types explicit. |
| Align insertions and deletions / gap | Line up matching sequences / display a missing byte on one side. | Keep `--` distinct from a zero byte. Distinguish differing bytes from ranges. |
| SHA-256 digest | Hash of the selection or whole document including pending edits. | Preserve the algorithm name and output. Avoid implying encryption. |

## Protected content

- Keep **0xEdit**, `0xEdit.exe`, Microsoft Store, Windows, the publisher's name, URLs, email addresses, filenames supplied by users and identifiers intact.
- Keep shortcuts, extensions, encoding identifiers, paths, format specifiers, registry keys, configuration names, command IDs, package identities and GUIDs intact. Translate the human-readable part of a file filter only.
- Keep `aurora.png`, `selection.bin`, `0x`, `AA 55`, `UInt32`, `Float64`, `SHA-256`, `KiB`, `MiB` and example byte sequences intact.
- Keep the original legal notices and license texts. A localized explanation may accompany them after review.
