# Localization in 0xEdit

**View → Language** applies the selected display language immediately. **Use Windows language** removes the manual override. Switching languages keeps the open documents and their undo histories. The portable and packaged editions save their preferences separately after the initial import.

The [offline guides](user-guides.md) cover 53 locales across 47 languages. The Help menu opens the guide for the active interface. Keep the title on the first line, a blank line next and the application summary on the third line. The editor displays the remaining paragraphs as plain text. Keep the original license notices intact.

## Where to make changes

| File | Responsibility |
| --- | --- |
| [locales.xml](../localization/locales.xml) | One authoritative list of application language tags, aliases, native names, scripts, direction and plural rules in this repository. |
| [strings/en-US.resx](../localization/strings/en-US.resx) | US English reference messages and context comments. A translated catalog uses the canonical tag as its filename in the same folder. |
| [Glossary](../localization/glossary.md) · [Guide](../localization/translation-guide.md) · [Locale notes](../localization/locale-notes.md) | Shared terminology and editorial decisions for the product, documentation, release notes and listing. |
| [Linguistic review](../localization/linguistic-review.md) | Second AI pass across all 53 locales, changes by language and open questions for native speakers and specialists. |
| [Localization.cs](../src/Localization.cs) · [Cardinals.cs](../src/Cardinals.cs) | Language negotiation, resource lookup, regional formatting and nonnegative integer counts. |
| [Preferences.cs](../src/Preferences.cs) | Optional `uiLanguage` in the current XML profile. Omit it for automatic selection. |
| [Publication sources](../store/Listing.md) · [Packaging](../store/README.md) | [Localized records, release summaries and galleries](../store/Languages.md). Reconcile them with an official Partner Center export before changing public listings. |

The registry, glossary, matching and plural code, translation decisions, catalogs and tests are local to 0xEdit. Any comparison with another editor is optional. No sibling checkout is required to build, validate, review or export.

Use the [incremental translation workflow](translation-maintenance.md) for a changed key or release and the [publication procedure](../store/Publication.md) for version selection, preview, export and comparison.

## Language resolution

[Ui.Start](../src/Ui.cs) reads the ordered Windows UI language list and passes it and the saved preference to `UiLocale.Resolve(preference, systemLanguages)`. Files and regional number formats keep their own settings.

1. Prefer a recognized saved language. Otherwise try each system language in order. Match tags case-insensitively and normalize underscores to hyphens.
2. Prefer an exact tag or alias. When a full tag includes an explicit script, match the script before inferring it from a region. Reject incompatible scripts and ambiguous territories for languages with multiple writing systems. A language with a single catalog can serve regional variants, such as `fr-BE` → `fr`.
3. Return `en-US` if no supported preference matches. Use the canonical BCP 47 string for persistence, not the Windows numeric LCID. Resetting the preference removes only the language field. Legacy profiles and the one-time portable-to-Store import continue to work.

| Requested | Selected | Reason |
| --- | --- | --- |
| `es-MX`, `es-AR` | `es-419` | Latin American Spanish alias |
| `en-AU`, `en` | `en-GB`, `en-US` respectively | Regional alias and default for bare English |
| `pt-BR`, `pt` | `pt-BR`, `pt-PT` respectively | Explicit Brazilian Portuguese and project default |
| `pa-PK`, `pa-IN` | `pa-Arab`, `pa-Guru` respectively | Different scripts and text directions |
| `zh-HK`, `zh-Hans-HK` | `zh-Hant`, `zh-Hans` respectively | Explicit writing system takes precedence |
| `uz-Cyrl-UZ`, `uz` | `uz-Cyrl`, `uz-Latn` respectively | Explicit script and project default |

Only `ar`, `fa`, `pa-Arab` and `ur` have `dir="rtl"`. Direction applies to interface text. Preserve the logical order of technical values, paths and edited data. Keep the grid, byte distribution and numeric offsets in their original order.

## Catalog contract

Use string-only ResX files and stable, case-sensitive keys such as `Explorer.EditWith`. Use `xml:space="preserve"`. Document argument types and context in `comment`. Keep command IDs, persisted theme values and protocol strings independent from labels.

```csharp
var locale = UiLocale.Resolve(null, "fr-BE");
var text = new LocalizedText(locale);
string busy = text["Settings.Busy"];
string command = text.Format("Explorer.EditWith", "0xEdit");
string results = text.Count("Search.Matches", 23);
```

Only the reference and the requested catalog are read. A missing catalog, missing entry or whitespace-only translation falls back to the English source. An unknown source key or missing reference catalog raises `MissingManifestResourceException`. A stale translation cannot introduce a new source key. The format provider is the user's current regional culture. Language selection never changes it.

`Count` uses nonnegative integers and suffixes such as `.one`, `.two`, `.few`, `.many` and `.other`, including `.zero` where required. Provide all reachable categories for the target language, even if English lacks them. The lookup recomputes the English category on fallback. The rule identifiers in XML refer to [Unicode CLDR 49 cardinal rules](https://www.unicode.org/cldr/charts/49/supplemental/language_plural_rules.html) for ordinary counts. Decimals, ordinals and compact numbers are outside this helper.

For a sentence with two counts, `text.Count("Search.Scope", matches, documents)` selects a complete message such as `Search.Scope.other.one` for two matches in one document in English. Append the categories in argument order, even if a translator puts `{1}` before `{0}`. A missing combination falls back as a whole sentence. Use separate messages for independent statistics where the layout permits.

## Windows integration

[Build.ps1](../store/Build.ps1) expands the [package template](../store/AppxManifest.xml) at build time. It indexes each guide summary as `ms-resource:AppDescription` under an explicit `language-<tag>` qualifier and adds the languages to the generated manifest. Local builds index all 53 guides. Store packages omit the three languages flagged for review or unavailable from the manifest and PRI. All guides remain embedded in the editor. Windows selects the description independently of a manual editor preference. Distribution platform listings are managed separately.

The packaged [Explorer command](../store/ExplorerCommand.cpp) uses the Windows UI language list and a native table generated from `Explorer.EditWith`. The portable command takes the current editor language when the user adds or updates it. Run the same command again after a language change to refresh its label.

## Build and verification

Run `.\build.ps1 -ValidateLocalization` for the [offline source and runtime checks](localization-validation.md). Read `bin\localization-report.txt` for the per-locale results and any errors or warnings. The full core suite includes this validation.

Run the [Windows desktop checks](desktop-validation.md) after changing UI text, fonts or layout. They cover all 53 locales and an expanded pseudo-locale, including mixed-direction text and the offline guides.

Run `.\build.ps1 -Test` from the repository root in PowerShell. [Localization tests](../tests/LocalizationTests.cs) cover the registry, language selection, script conflicts, reference resources, plural boundaries and fallback. The regular profile tests exercise persistence and separation of the two editions. To check the local x64 package and native Explorer handler, run `.\store\Build.ps1 -LocalTest -Test` with the [Store build prerequisites](../store/README.md). These commands do not publish anything.

MSBuild embeds `localization/locales.xml` and compiles each ResX into `localization/<tag>.resources` in the executable. The explicit logical names and `WithCulture=false` keep languages together in the portable file. The standalone PowerShell build uses ResourceWriter and the Framework compiler to produce the same resource names without requiring the SDK. Generated files belong under `obj/` or `bin/`. Never rely on sidecar catalogs.

## Adding a locale or message

1. For a locale, add a unique tag, native name, script, applicable aliases, direction and plural rule in the registry. Check all aliases for collisions. Update the locale notes, coverage expectations and matching tests. Add a new plural rule only if the existing rules do not fit.
2. For a message, update the English value and comment first. Check each affected language against the previous source revision and keep unrelated entries unchanged. For new translated resources, use `localization/strings/<tag>.resx`. No project-file edit is needed. Run both a technical and linguistic review before considering coverage complete.
3. Keep release readiness separate from registration. The optional `listing` attribute records a regional Store code, with the canonical tag as a starting point otherwise. `store="review"` marks `pa-Guru` and `tl` for review of their candidates, and `store="unlisted"` records the lack of a confirmed mapping for `my`. A candidate never creates an automatic application alias or authorizes an export. Recheck the [Microsoft language table](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/app-package-requirements#supported-languages) and the official export. Keep the existing listing texts, image order and privacy links until explicitly approved changes are ready.
