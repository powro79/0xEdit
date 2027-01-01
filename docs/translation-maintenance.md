# Maintaining translations

The review ledger includes the [localized policy headings, date labels and hosting text](../store/policy-text.json). The Tagalog short description also tracks its [Filipino Store adaptation](../store/platforms/fil-PH.json). Verify both texts when this entry changes.

Start in this checkout. See the [architecture and language matching rules](localization.md), [glossary](../localization/glossary.md), [translation conventions](../localization/translation-guide.md), [locale notes](../localization/locale-notes.md) and [listing index](../store/Languages.md). All editing and review can take place offline.

## Change only the affected text

1. Read the actual command, error path or feature first. Edit the US English source with the existing key for the same meaning. Add a new key for a new meaning. Include a ResX comment about ambiguous wording, arguments or available space. For deletions remove the call site and the English item together.
2. Run the validation command below. Read the technical diagnostics and the per-item queue. Missing or obsolete keys are expected while a change is incomplete. If parsing fails, repair the invalid file and rerun before relying on the queue.
3. Edit only the listed values that need new wording. Keep the rest of each file intact. Check reused words in menus, help, captions, release summaries and safety warnings. Contextual links in natural language still need a reader.
4. Perform a separate review against the new English text and the application. Check the same criteria as the [linguistic review](../localization/linguistic-review.md). Record the reviewer type, affected keys, reasoning for any unchanged translation, remaining questions and screenshots in the change record. Protect numbers, shortcuts, placeholders, scripts and punctuation. Escalate legal, security and data-loss wording to a specialist.
5. Record the decisions for the exact keys and locales that were reviewed. Re-run the checks and review the diff before sharing any changes. Keep translations, related media and their corresponding reviewed rows in the same revision.

~~~powershell
.\build.ps1 -ValidateLocalization
Import-Csv .\bin\translation-review.tsv -Delimiter ([char]9) |
    Format-Table Locale,Key,State,Affected
~~~

For example, after actually reviewing the French and German translations of a changed subtitle, use the following command. The source itself also has a row under `en-US`.

~~~powershell
.\build.ps1 -ValidateLocalization -ReviewedLocale fr,de -ReviewedKey ui.About.Description
~~~

Both parameters accept comma-separated lists. They select pending rows at the intersection of those locales and keys. Use separate calls for different decisions. Wildcards and unknown keys do not grant approval. A partial selection updates only those decisions. The command still reports failure while other reviews remain. If the technical checks or the embedded resource tests fail, the ledger stays unchanged. Running ordinary validation never acknowledges a change. The release executable has no dependency on the ledger.

## Understand the queue

The [validator](../tests/Validation/Reviews.cs) compares two SHA-256 fingerprints per decision in [reviewed.tsv](../localization/reviewed.tsv), one for the English reference and one for the local content. It normalizes file line endings and reads structured values. An English edit can require review even when the target text remains appropriate. A local edit also needs review. Recording the source never clears another locale. Restoring the reviewed values clears a pending change without an acknowledgement.

| State | Action |
| --- | --- |
| `new`, `reference-edit` | Review a new decision or changed source in context. |
| `missing`, `obsolete` | Add the absent translation or remove the abandoned entry. Fix the technical errors before recording review. |
| `stale` | Compare an unchanged target with a changed reference. Change wording only if needed. |
| `local-edit`, `revised` | Review a changed target, or a decision whose two fingerprints changed. |
| `removed` | Both texts are gone. Verify the removal and retire the decision explicitly. |

| Key prefix | Scope |
| --- | --- |
| `ui.` | One logical key with its resource comments and all reachable plural forms. Check Explorer for `Explorer.EditWith` and the site subtitle for `About.Description`. |
| `guide.1` to `guide.8` | Heading, package description and six guide paragraphs. The order follows the [guide contract](user-guides.md). |
| `listing.` | One JSON field per item. Features use one-based positions. Search terms form one market-specific list. Captions use scene names and release notes use exact version keys. Privacy blocks include menu labels and support tokens used in that block. |
| `image.` | The locale's actual PNG and matching caption, including reused artwork. Changing an English image alone affects only its consumers. |
| `mapping` | The locale's registry entry and the selected Store scene order. Review locally when names, aliases, script, direction or platform mapping changes. |

The initial ledger records the earlier AI review, image checks and registry decisions. It certifies neither native fluency nor legal approval. The ledger contains no translated text. Keep it with the sources. Restore a missing ledger from a trusted local revision. Do not clear it, regenerate it from an unreviewed translation batch or edit hashes by hand.

The queue tracks the keys above. Product-wide artwork, licensing, editorial guidance, shared metadata and behavioral changes still require a cross-check against the affected text. A text fingerprint cannot detect a change of meaning in the application's code.

## Add a locale

1. Add the canonical BCP 47 tag, native name, script, direction, aliases and integer plural rule to [locales.xml](../localization/locales.xml). Verify script-specific fallbacks and avoid alias collisions. Confirm a Store code independently of application matching. Keep uncertain codes outside the import.
2. Supply the complete ResX, eight-part help file and listing JSON, including every archived and pending version. Add six localized screenshots or declare verified identical scenes. Update the [language index](../store/Languages.md), [guide index](user-guides.md) and editorial notes.
3. Update the independent expectations in [Registry.cs](../tests/Validation/Registry.cs), [localization tests](../tests/LocalizationTests.cs), [catalog tests](../tests/EmbeddedCatalogTests.cs) and any inventory, gallery, packaging and publication counts. Add a new cardinal rule only if necessary. Test the script and region aliases against the shipped resources.
4. Verify all new rows and record them after review. Run both the portable and package checks. Update the coverage documentation with the new counts. No project-file entry is needed for another ResX or help file.

## Finish a batch

~~~powershell
.\build.ps1 -Test
.\tests\Incremental.ps1
.\bin\Release\0xEdit.Tests.exe --ui
.\bin\Release\0xEdit.Tests.exe --visual
.\tests\Check-Gallery.ps1
.\tests\Publication.ps1
.\store\Build.ps1 -LocalTest -Test
~~~

Run the commands sequentially because several build the same test host. The [incremental tests](../tests/Incremental.ps1) exercise source additions, removals, stale and revised translations, related privacy text, website changes, selective recording and export blocking inside a temporary copy. See the [technical](localization-validation.md), [desktop](desktop-validation.md) and [publication](../store/Publication.md) guides for prerequisites, evidence and remaining manual checks.
