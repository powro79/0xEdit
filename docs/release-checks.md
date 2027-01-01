# 0xEdit 1.7.1 · 1 January 2027

[Download 0xEdit 1.7.1](https://github.com/powro79/0xEdit/releases/tag/v1.7.1) · [Microsoft Store](https://apps.microsoft.com/detail/9N6KD8P8LC35) · [Privacy policy](https://powro79.github.io/privacy-policies/0xedit/)

This release improves language selection and menu consistency. The app includes 53 locales in 47 languages. The x64 package declares 52 Store languages. Burmese remains available in the app. Gurmukhi Punjabi maps to `pa-IN` and Tagalog has a Filipino listing under `fil-PH`.

## Verify the release

Use the [product workflow](../store/Publication.md) for builds and previews. Keep private Partner Center exports, media links and the submission package outside Git. Run these offline checks with Python 3.10 or later from the repository root. Supply the actual paths to the files.

```powershell
python scripts/check-publication.py
python scripts/check-publication.py --msix 0xEdit-1.7.1.0-x64-Submission.msix --portable 0xEdit.exe
python scripts/check-publication.py --store expected.csv exported.csv
```

The expected CSV must contain all 52 language columns and the intended text, captions and media references. Re-export after the last batch. The check follows existing image links when Microsoft reorders them. Inspect new images and their captions separately. A successful export proves neither certification nor public availability.

The [reference table](../localization/publication.tsv) is shared across the projects. The first two columns after the language tag describe the editor and regional Store codes. The last two columns contain the shared Language and Help commands. When the three repositories are siblings, run `python scripts/check-publication.py --suite ..` to check all copies and compare common commands by English source. Keep each product's specific terminology and tests.

## SHA-256

| File | Digest |
| --- | --- |
| `0xEdit.exe` | `99aa94510e361c40e64560e0a7f6d9a6b0eb8168a3905ef08df068af5762d9d7` |
| Unsigned MSIX sent to Microsoft | `9506c1160248e36c53cfb93fafb72b565d4da5afe4741343f1cd10fb25be56a1` |

Record the tag, public catalog version and policy check separately. Microsoft signs the distributed package. Language reviews used AI and automated checks. They do not establish native-speaker or legal approval.
