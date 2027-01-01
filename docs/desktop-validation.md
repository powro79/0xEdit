# Windows desktop checks

Run these commands from the 0xEdit checkout in a Windows desktop session with the fonts for the supported scripts installed. Everything runs locally. The first command includes the [offline catalog and publication checks](localization-validation.md).

~~~powershell
.\build.ps1 -Test
.\bin\Release\0xEdit.Tests.exe --ui
.\bin\Release\0xEdit.Tests.exe --visual
.\tests\Check-Gallery.ps1
~~~

For a focused run, use `.\bin\Release\0xEdit.Tests.exe --visual de fi ar fa ur pa-Arab pseudo`. Each run replaces `bin\Visual\report.txt` and writes the selected folders under `bin\Visual`. Check the completion line and the exit code. Older pictures from other locales can remain on disk. Run the full matrix again after a fix.

## Coverage

The [desktop runner](../tests/LocaleDesktop.cs) exercises Windows Forms off screen with a temporary profile and sample data. The full run uses all 53 registered locales and a separate stress case with English labels expanded by about one third in memory. Each case produces eleven client-area captures.

| Surface | Checks |
| --- | --- |
| Editor | Minimum window, short window with the inspector and wide window. Check menu sizes, overlaps, clipping, search controls, status, byte order, column order and distribution. |
| Language and region | Switch languages and reload the saved preference with the tab, query and selection intact. Check decimal and grouping separators independently of the UI language. The report records the region. When Windows returns an invariant culture for `tl`, the test uses `fr-BE` for number formatting. |
| Editing | Search with wildcards, reject invalid input, replace and undo, cycle tabs, save a temporary file and verify its bytes on reopening. |
| Dialogs | Exercise offsets, block selection, fill preview, selection digest, the About box and comparison navigation with a gap at two window sizes. |
| Help | Check scrolling to the end and keep shortcuts, SHA-256 and the byte example together at widths of 340, 404, 480, 572 and 660 logical pixels. Verify that display controls are removed from text prepared for copying. |

The [layout checks](../tests/LayoutChecks.cs) measure visible Windows controls and custom text areas. The [script checks](../tests/ScriptChecks.cs) probe installed fonts and Windows text shaping for catalog strings, native names and guides. For `ar`, `fa`, `ur` and `pa-Arab`, also inspect mixed-direction text around identifiers and numbers. Menus and prose follow the locale. The hex grid, tab order, byte inputs, digest and comparison data retain their technical reading order.

## Reviewing the results

Start with `narrow.png` and `threshold.png` for German and Finnish, then compare `guide.png`, `compare-small.png` and `wide.png` for the four right-to-left locales. Check marks, ligatures, punctuation, icons, graph direction and the position of technical data at native resolution. Include complex scripts and the expanded labels when reviewing any layout change.

[Check-Gallery.ps1](../tests/Check-Gallery.ps1) renders the six existing promotional scenes for every locale under `bin\Store\Gallery`. It compares PNG hashes with the local references declared in [product.json](../store/product.json), including shared images. A `REVIEW` entry in `bin\Visual\gallery.txt` fails this check. Compare the pictures and check scaling, regional settings and fonts before changing a reference. The script leaves the originals untouched.

## Regression cases

| Case | Expected behavior |
| --- | --- |
| Spanish in Spain and Latin America | The replace checkbox clears the close button in the narrow editor. |
| Romanian and Telugu | The inspector's byte order selector fits both choices with a vertical scrollbar. |
| Tamil and expanded English | The comparison footer grows to show the full gap explanation, then shrinks when widened. The editor status can use a second row. |
| Shahmukhi Punjabi | The guide keeps `Ctrl+Shift+F` together even when it falls at a line break in a right-to-left paragraph. |
| Off-screen promotional captures | The fill dialog keeps the initial pattern selected when focus moves to another window. This avoids differences in the highlight on identical content. |

## Repeating the 96 DPI simulation

The reference desktop used 1920 × 1200 at 125% scaling. To exercise 100% layout on that machine, use Windows DPI virtualization on a copy of the test host. Run the following in Developer PowerShell with the Windows SDK's `mt.exe` on the path. The release executable, original test runner and desktop settings stay unchanged.

~~~powershell
$dir = [IO.Directory]::CreateDirectory("$PWD\bin\Dpi96\Release").FullName
$test = Join-Path $dir '0xEdit.Tests.exe'
$manifest = Join-Path $dir 'virtual96.manifest'
$xml = [IO.File]::ReadAllText("$PWD\app.manifest")
[IO.File]::WriteAllText($manifest, $xml.Replace('>true</dpiAware>', '>false</dpiAware>'))
Copy-Item -LiteralPath 'bin\Release\0xEdit.Tests.exe' -Destination $test
mt.exe -nologo -manifest $manifest "-outputresource:$test;#1"
if ($LASTEXITCODE) { throw 'Test manifest update failed.' }
& $test --visual
~~~

Check the scale in `bin\Dpi96\Visual\report.txt`. On the reference machine Windows reported a virtual desktop of 1536 × 960 at 100%. Keep the promotional comparison on the original desktop. Physical monitor changes, other scales, actual keyboard and clipboard interactions and native-speaker review require separate checks. Font coverage and shaping tests alone cannot establish that every ligature or diacritic looks correct.
