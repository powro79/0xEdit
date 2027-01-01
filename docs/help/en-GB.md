# User guide

Edit binary files, inspect bytes and compare files in hex.

Open files with Ctrl+O or drag them into the editor. Ctrl+N creates a tab. Drag a tab to move it. Scroll the tab row with the mouse wheel.

A dot indicates unsaved changes. Ctrl+S saves the file. Ctrl+Shift+S lets you choose another name. Ctrl+Z undoes a change and Ctrl+Y redoes it.

Enter two hex digits per byte. The first digit changes the byte immediately. Tab switches between hex and ASCII. Insert switches between inserting and overwriting. Use Ctrl+E to select a block. Press Ctrl+Shift+F to preview a repeating pattern before filling the selection.

Ctrl+F searches for bytes or case-sensitive text. In 49 44 ?? 00, ?? matches any single byte. Ctrl+H opens the replacement options. In hex mode, enter exact bytes without wildcards. Replacing with an empty value deletes the matched bytes. Esc cancels the scan.

Use Ctrl+G to go to a byte offset. Changing byte order in the inspector only changes how values are read. SHA-256 covers the selection or the entire file, including unsaved edits. Ctrl+Shift+C compares files. Two hyphens (--) mark a missing byte. F7 and Shift+F7 jump between differences.

Choose your language in the View menu or follow Windows. The portable and Microsoft Store editions keep separate preferences after the first import. Clearing recent files leaves the files on disk.
