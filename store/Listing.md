# 0xEdit Store listing draft

## Description

See what changed between two versions of a binary file. 0xEdit shows hex and ASCII together, aligns insertions and deletions, and lets you jump between differences.

Edit individual bytes, inspect their numeric values or find a sequence even when some bytes are unknown. Work with large files without loading the entire document into memory. On Windows 11, right-click one or more files and choose Edit with 0xEdit.

## Features

- Insert or overwrite bytes in hex or ASCII.
- Search for text or hex patterns with wildcard bytes.
- Compare files side by side, including unsaved edits.
- Inspect integers and floating-point values in either byte order.
- Calculate SHA-256 for a selection or an entire file.

## Listing details

| Field | Suggested value |
| --- | --- |
| Category | Developer tools |
| Search terms | hex editor, binary editor, hexadecimal, file comparison, byte viewer |
| Website | [www.0xedit.com](https://www.0xedit.com) |
| Support | [info@0xedit.com](mailto:info@0xedit.com) |
| 300 × 300 logo | `bin\Store\Submission\0xEdit-StoreIcon.png` |
| [Screenshot 1](../docs/editor.png) | Inspect the bytes in a PNG image. |
| [Screenshot 2](../docs/editor-dark.png) | Read hex and ASCII side by side in dark mode. |

## Full-trust justification

0xEdit is a .NET Framework Windows Forms desktop editor. It needs `runFullTrust` to run the desktop application, read and save files selected by the user, and open files through a packaged Windows Explorer command. The command passes the selected paths to the editor. The application runs as the current user without elevation.

## Certification notes

No sign-in is required. Choose File → Open example to load the bundled PNG. Select a byte to see its value, edit it and use Save As to save a copy. On Windows 11, right-click two local files and choose Edit with 0xEdit. Each opens in its own tab. Preferences and up to 20 recent file paths are stored locally. File → Recent files → Clear history removes the list.
