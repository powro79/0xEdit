# Offline localization checks

Run either command in PowerShell at the 0xEdit repository root. Both use the installed .NET Framework compiler. They work with this checkout alone. There is no package restore, translation service, network request, Store sign-in or publishing step.

~~~
.\build.ps1 -ValidateLocalization
.\build.ps1 -Test
~~~

The first command runs just the source checks, build and two localization test cases. The second runs the same checks and the rest of the core suite. The regular build without switches stays unchanged. The Store build's existing test switch also invokes the core suite.

Read the console and `bin\localization-report.txt`. Each run replaces this local UTF-8 report. It lists blocking errors, warnings and per-locale results for the UI, guide, shared website and GitHub text, desktop media and Store. Global errors apply to every row. The mapping column shows the expected code. `HELD` means the Store locale is excluded even when its local files pass.

* `ERROR` stops the build or fails the test run. Fix the indicated file and key or field, then rerun the same command. A failed PowerShell script returns a nonzero process status when run with `-File`. A source failure skips compilation of the editor and runtime tests. An older executable can remain in `bin\Release`.
* `WARN` requests review and allows the build to continue. Confirm the wording, code or exception against its context before changing it. The current three warnings concern Store eligibility.
* Read the [translation queue](translation-maintenance.md) in `bin\translation-review.tsv` after the source checks. Validation and export fail while any review is pending, even if the build and embedded tests pass. Explicitly acknowledging a reviewed subset leaves the remaining rows pending.
* A successful run ends with both `PASS` lines, zero pending decisions and a successful exit. An interrupted or failed build cannot establish runtime coverage. The console includes the compiler and test diagnostics.

## What is checked

| Area | Blocking checks |
| --- | --- |
| [Registry](../tests/Validation/Registry.cs) | The exact 53 targets in 47 languages, unique tags, names and aliases, scripts, direction, English fallback, integer rule assignment and Store code eligibility. Catalog, guide and listing filenames must match the targets exactly. |
| [Catalogs and guides](../tests/Validation/Catalogs.cs) | Strict UTF-8, XML without DTDs, string-only ResX, headers, keys, empty or unfinished text, unsupported markup, format argument index, repetition, alignment and format, protected shortcuts and byte examples. Each guide has a title, a one-line package description and six paragraphs. |
| [Source use](../tests/Validation/Sources.cs) | Check literal `Ui.Text` indexers and `Format` and `Count` lookups against the English catalog in both directions. Derive theme keys from the real palette groups and names. A counted message needs all reachable integer forms, including the million case. |
| [Publication records](../tests/Validation/Listings.cs) | Parse JSON with duplicate member checks. Require the product's local fields, six features, one to seven distinct search phrases totaling at most 21 words, six captions, localized site labels and privacy paragraphs. Validate the substitution tokens and every historical and pending version. |
| [Product and releases](../tests/Validation/Product.cs) | Check the manifest identity fields, platform field mappings, product and support destinations, privacy anchors and fallback, menu keys, original release records, current build and draft notes. A new archive tag requires a corresponding entry in every locale. |
| [Images and links](../tests/Validation/Assets.cs) | Check the gallery index, direct image sharing, asset inventory and desktop dimensions. Verify PNG signature, chunk boundaries, CRCs, decoding and the 50 MB limit. Check local Markdown links and headings. Validate required external destinations against the recorded HTTPS addresses and email. No live availability checks are made. |
| [Runtime tests](../tests/EmbeddedCatalogTests.cs) and [fallback tests](../tests/LocalizationTests.cs) | Check the built executable's embedded values, aliases, format calls, guide titles, form selection, ordered preferences, missing catalogs, absent or blank values, unknown keys and fallback using the English count rule. The separate synthetic two-count fixture exercises complete-message fallback. |

The editor currently uses one count per production message. The validator samples 0–200, one million and the largest signed 64-bit integer with [the production rules](../src/Cardinals.cs). Its independent rule assignments follow the repository's [CLDR 49 reference](https://www.unicode.org/cldr/charts/49/supplemental/language_plural_rules.html). If introducing multiple count arguments in a production message, extend the catalog and portable tests to enumerate combinations in argument order.

[Publication limits](../store/Listing.md) are measured conservatively in UTF-16 units. The short description has a 1,000-unit ceiling and a warning above 269. The description limit is 10,000, each caption or feature 200, each search phrase 40 and each release summary 1,500. Shared source requirements apply to all 53 records, including the three held locales. Website-only navigation and privacy drafts have no invented Store field limit. GitHub has one release per tag and links to the localized summaries.

## Exceptions and review boundaries

* The [language index](../store/Languages.md) has 50 mapped Store codes. `my` has no documented code. `pa-Guru` and `tl` retain `pa-IN` and `fil-PH` as review candidates. The validator rejects silently enabling these mappings. Confirm future changes with the publisher and update the registry, independent expectations and index together.
* English regional variants share copy. Short identical labels raise a warning unless the exact key and locale have been reviewed. Examples include Danish “Find”, French “Air” and technical terms such as “Big endian”. Individual English search terms can aid discovery. A copied keyword set raises a warning. A whole copied sentence blocks validation. A retained English sentence in a translated paragraph, an unusually short translation and possible encoding damage require review.
* Spanish and Portuguese “todo” is ordinary text. The uppercase marker `TODO` remains invalid. A second standalone `??` may explain the prohibition on wildcards in replacements. The complete sample `49 44 ?? 00` is still required. Four RTL policy drafts use a left-to-right mark before `.NET`. Some privacy drafts refer to Explorer without quoting its command. The five full versions require `{explorer}`.
* `Search.Matches` is used in the documented example and embedded tests. Dynamic theme names come from [Palette.cs](../src/Palette.cs) plus Light and Dark. The heuristic source scan warns on literal control properties, tooltips, messages, drawing calls, menu labels and native shell titles. It skips product names, technical labels, key combinations and the internal unknown-rule diagnostic. Computed strings, custom APIs and indirect assignments still need review.
* The six scenes per locale resolve to 307 files for 318 slots in this set. English regional variants share all images, Spanish variants share five. Duplicate image bytes outside the declared sharing map merit review. These checks cover files and references. Layout, legibility, RTL display and interactions remain separate.
* The [in-memory regression cases](../tests/Validation/SelfTests.cs) deliberately feed invalid and valid inputs to the checker before each run. Extend them when fixing a false positive. Never edit the original publication archives to silence a warning.

A passing report does not certify language quality, legal notices, live links, dashboard availability or readiness to publish. The [linguistic review](../localization/linguistic-review.md) records those open questions.
