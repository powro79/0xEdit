# 0xEdit 1.7.1 · 1 January 2027

[Download 0xEdit 1.7.1](https://github.com/powro79/0xEdit/releases/tag/v1.7.1) · [Microsoft Store](https://apps.microsoft.com/detail/9N6KD8P8LC35) · [Privacy policy](https://powro79.github.io/privacy-policies/0xedit/)

This release improves language selection and menu consistency. The app includes 53 locales in 47 languages. The x64 package declares 52 Store languages. Burmese remains available in the app. Gurmukhi Punjabi maps to `pa-IN` and Tagalog has a Filipino listing under `fil-PH`.

## Verify the release

Use the [product workflow](../store/Publication.md) for builds and previews. Keep private Partner Center exports, media links and the submission package outside Git. Run these offline checks with Python 3.10 or later from the repository root. Supply the actual paths to the files.

```powershell
python scripts/check-publication.py
python scripts/test-publication-checks.py
python scripts/check-publication.py --msix 0xEdit-1.7.1.0-x64-Submission.msix --portable 0xEdit.exe
python scripts/check-publication.py --batches staging
python scripts/check-publication.py --store staging/expected.csv exported.csv
```

Place expected.csv in staging and each import in a separate subdirectory containing listings.csv and its PNG files. Keep only the files for that batch. The expected CSV must contain all 52 language columns and the intended text, captions and media references. Re-export after the last batch. The check follows existing image links when Microsoft reorders them. Inspect new images and their captions separately. A successful export proves neither certification nor public availability.

The [reference table](../localization/publication.tsv) is shared across the projects. The first two columns after the language tag describe the editor and regional Store codes. The last two columns contain the shared Language and Help commands. When the three repositories are siblings, run `python scripts/check-publication.py --suite ..` to check all copies and compare common commands by English source. Keep each product's specific terminology and tests.

## Publication record

Microsoft published submission 6 on 1 January 2027. The Belgian and US catalogs returned x64 version 1.7.1.0. In the Canadian catalog, all 52 listing languages, descriptions, release notes, features and screenshot captions matched the final export, including caption order. Some other storefronts still returned earlier release notes at the time of this check.

The downloaded GitHub executable matched the local SHA-256 digest. The final Partner Center re-export matched all 52 language columns, text fields and caption sets. It contained 312 screenshot references in total and three logo formats per listing. The review checked links and captions together for reused images. Microsoft can reorder media. New images still require a visual check on the storefront.

The shared checks cover 53 app locales, with storefront language codes adapted to the package. The editors retain their legacy .NET aliases for simplified and traditional Chinese. The live privacy pages were compared with local output. All 53 language choices were tested in a browser at a width of 390 pixels.

## SHA-256

| File | Digest |
| --- | --- |
| `0xEdit.exe` | `99aa94510e361c40e64560e0a7f6d9a6b0eb8168a3905ef08df068af5762d9d7` |
| Unsigned MSIX sent to Microsoft | `9506c1160248e36c53cfb93fafb72b565d4da5afe4741343f1cd10fb25be56a1` |

Record the tag, public catalog version and policy check separately. Microsoft signs the distributed package. Language reviews used AI and automated checks. They do not establish native-speaker or legal approval.
