# 0xEdit linguistic review · Phase 5

**A second AI review covered all 53 locales in 47 languages.** Native-speaker review and specialist approval remain pending. The review used the local working copy after Phase 4. No online translation service, external proofreader, publication or change to a live listing was involved.

| Material | Reviewed | Changed |
| --- | ---: | ---: |
| Interface values, including accessibility labels, dialogs, status text, errors and plural forms | 11,826 | 576 |
| Offline guide sections, including headings and Windows package descriptions | 424 | 196 |
| Publication text fields, including site copy and privacy drafts | 2,194 | 367 |
| **Total** | **14,444** | **1,139** |

Counts compare text values with the local pre-review snapshot. Each locale has 219 logical UI keys before expanding plural forms. Each guide has a title, a summary and six sections. Each publication record contributes nine website strings, two descriptions, six features, five to seven search phrases, six captions, eight release summaries and five privacy paragraphs. The locale ID, shared product metadata, media files, repository documentation and original publication archives are outside these text counts. A changed value counts once even if multiple phrases changed. Editing volume does not measure linguistic quality.

## Review method

The [US English catalog](strings/en-US.resx), actual commands and [release archive](../store/releases/github.json) supplied the reference. The source language received its own review. Each target was read across the catalog, guide and publication record. Regional and writing-system variants were compared separately. The [glossary](glossary.md), [translation guide](translation-guide.md) and [locale notes](locale-notes.md) guided terminology and register. This was an editorial pass distinct from drafting, performed by AI without an independent human reviewer.

| Criteria | What was examined |
| --- | --- |
| Fidelity and context | Compare the verb, affected object, timing and outcome with the editor. Distinguish preview, confirmation, undo and deletion. Check the disk copy against the active tab. |
| Grammar and spelling | Check noun and verb agreement, count forms, case endings, diacritics, script-specific letters, punctuation and spacing. Read the last partial repetition with one byte left. |
| Fluency and register | Compare direct commands, polite instructions and short labels. Read the guide as a sequence of actions and remove literal or ambiguous phrasing. |
| Terminology and consistency | Compare insert, overwrite, replace, offset, pattern, byte order, hash, tab and recent files across controls, accessible names, help, captions and release summaries. |
| Regional usage | Check the regional vocabulary, script and forms of address, including the two Spanish, Portuguese and English variants. Keep technical sequences in logical order in RTL text. |
| Concision and technical integrity | Check the wording in the available control space, measure selected labels and check publication field lengths. Compare field names, placeholders, commands, shortcuts, byte samples and substitution tokens with the starting copy. |
| Marketing accuracy | Read descriptions, features, keywords, captions and local site copy against the Windows product. Check each release summary against its version. Keep the unnumbered language update separate. |

### Actions with a risk of data loss

- **Replace.** Ctrl+H displays options. In a hexadecimal search, `??` matches one byte. Replacement bytes must be literal. Running a replacement with an empty value removes the matched bytes. All 53 guides and the warning and tooltip for this action were checked together.
- **Fill.** Ctrl+E opens block selection. Ctrl+Shift+F previews a repeating pattern. A confirmed fill preserves the selection length, can end with a partial repetition and can be undone in one step. The first number in `Hex.LastCopy` counts bytes that fit, even in translations that put the pattern length first.
- **Save and history.** The overwrite prompt distinguishes a file changed on disk from the tab containing edits. Clearing the recent list leaves files on disk. Moving the portable editor preserves the theme and recent paths. Each tab remembers its horizontal scroll position.
- **Interpretation.** The inspector's byte order changes how values are read. The `--` comparison marker denotes an absent byte. SHA-256 covers the selection or the whole file, including edits in memory. A digest makes no authenticity claim.

## Changes by locale

The three count columns show **changed / reviewed**. The locale link opens the catalog. The other links open its guide and publication text. Each note records an example from the review. All rows have the same AI review status and await native review.

| Locale | UI | Guide | Publication | Editorial decision |
| --- | ---: | ---: | ---: | --- |
| [ar](strings/ar.resx) | 8 / 234 | [4 / 8](../docs/help/ar.md) | [6 / 41](../store/locales/ar.json) | Preserve dual الملفان and count labels. Explicitly tie deletion to executing replacement, and distinguish byte weight from general importance. |
| [bg](strings/bg.resx) | 6 / 222 | [4 / 8](../docs/help/bg.md) | [7 / 41](../store/locales/bg.json) | Distinguish redo from going back. Match Файлов мениджър across UI and copy and reserve презапис for overwrite. |
| [bn](strings/bn.resx) | 9 / 222 | [3 / 8](../docs/help/bn.md) | [6 / 41](../store/locales/bn.json) | Distinguish insertion and deletion from addition and subtraction. Align preview and hash labels and clarify both byte orders. |
| [cs](strings/cs.resx) | 6 / 225 | [4 / 8](../docs/help/cs.md) | [5 / 41](../store/locales/cs.json) | Clarify byte significance, keep shoda throughout search and use spojovníky for the missing-byte marker. |
| [da](strings/da.resx) | 5 / 222 | [4 / 8](../docs/help/da.md) | [7 / 41](../store/locales/da.json) | Use forhåndsvisning to distinguish preview from example. Check compounds and the byte unit after counts. |
| [de](strings/de.resx) | 8 / 222 | [4 / 8](../docs/help/de.md) | [3 / 43](../store/locales/de.json) | Align Tab, Treffer and SHA-256-Hash across surfaces. Keep formal Sie and make case sensitivity a property of the search. |
| [el](strings/el.resx) | 8 / 222 | [4 / 8](../docs/help/el.md) | [6 / 41](../store/locales/el.json) | Preserve the Greek question mark and indeclinable byte. Name the hash value explicitly and remove an inflected verb after a variable count. |
| [en-GB](strings/en-GB.resx) | 6 / 222 | [3 / 8](../docs/help/en-GB.md) | [3 / 43](../store/locales/en-GB.json) | Keep British colour spelling. Distinguish opening replacement options from running a replacement. |
| [en-US](strings/en-US.resx) | 6 / 222 | [3 / 8](../docs/help/en-US.md) | [3 / 43](../store/locales/en-US.json) | Distinguish a recent file path from a moved document. Explain when an empty replacement removes data. |
| [es-419](strings/es-419.resx) | 5 / 225 | [4 / 8](../docs/help/es-419.md) | [5 / 42](../store/locales/es-419.json) | Correct the article in the preference summary. Use equipo, presiona, encabezado and punto flotante for Latin America. |
| [es-ES](strings/es-ES.resx) | 5 / 225 | [4 / 8](../docs/help/es-ES.md) | [6 / 42](../store/locales/es-ES.json) | Use ordenador, ratón, cabecera and coma flotante. Disambiguate the developer from the editor in the privacy statement. |
| [et](strings/et.resx) | 8 / 222 | [4 / 8](../docs/help/et.md) | [9 / 41](../store/locales/et.json) | Keep nihe distinct from a count, name the andmevaatur consistently and disambiguate countryside from earth in the themes. |
| [fa](strings/fa.resx) | 44 / 222 | [4 / 8](../docs/help/fa.md) | [6 / 41](../store/locales/fa.json) | Use فایل and کلیپ‌بورد consistently. Correct Persian ezafe and indefinite forms after فایل. Distinguish بازنویسی from copying. |
| [fi](strings/fi.resx) | 12 / 222 | [3 / 8](../docs/help/fi.md) | [4 / 41](../store/locales/fi.json) | Standardize binääri and yleismerkki. Avoid a fixed partitive after an unknown final byte count. |
| [fr](strings/fr.resx) | 7 / 225 | [4 / 8](../docs/help/fr.md) | [5 / 43](../store/locales/fr.json) | Use octet and décalage consistently. Make the final partial fill and the recent file list explicit. |
| [ga](strings/ga.resx) | 15 / 231 | [3 / 8](../docs/help/ga.md) | [4 / 41](../store/locales/ga.json) | Use count labels to avoid mutation after arbitrary numbers. Refer to undoing the edit. Use hais for the hash in UI and caption. |
| [ha](strings/ha.resx) | 51 / 222 | [4 / 8](../docs/help/ha.md) | [8 / 41](../store/locales/ha.json) | Reconcile bayit with baiti and baitoci across UI, help and copy. A literal reading of bai inganta ba suggested something had not improved. Invalid now means incorrect. |
| [hi](strings/hi.resx) | 7 / 222 | [3 / 8](../docs/help/hi.md) | [8 / 41](../store/locales/hi.json) | Check postpositions after parameters, use संपादक and पूर्वावलोकन in authored text and leave search synonyms in keywords. |
| [hr](strings/hr.resx) | 6 / 225 | [4 / 8](../docs/help/hr.md) | [5 / 41](../store/locales/hr.json) | Keep prepisivanje distinct from replacement and use preglednik podataka for the inspector. Retain the established short Croatian menu commands. |
| [hu](strings/hu.resx) | 9 / 222 | [3 / 8](../docs/help/hu.md) | [9 / 41](../store/locales/hu.json) | Avoid a variable article before filenames. Use Fájlkezelő in release and privacy text and express byte order by place value. |
| [id](strings/id.resx) | 6 / 219 | [5 / 8](../docs/help/id.md) | [9 / 41](../store/locales/id.json) | Use pola for the wildcard pattern and nilai hash for the digest. Keep bita and berkas with no plural suffix after numbers. |
| [it](strings/it.resx) | 20 / 225 | [3 / 8](../docs/help/it.md) | [5 / 42](../store/locales/it.json) | Match direct commands with inserisci, distinguish insertion from sovrascrittura and use sequenza and caratteri jolly throughout. |
| [ja](strings/ja.resx) | 7 / 219 | [3 / 8](../docs/help/ja.md) | [4 / 42](../store/locales/ja.json) | Use 値 for a replacement that can be binary, retain ASCII tokens with Japanese punctuation and clarify when the deletion occurs. |
| [ko](strings/ko.resx) | 8 / 219 | [4 / 8](../docs/help/ko.md) | [7 / 42](../store/locales/ko.json) | Avoid variable particles by adding 앱 or 인코딩. Align 바이너리 파일 with help and distinguish the portable desktop edition from a handheld app. |
| [lt](strings/lt.resx) | 4 / 225 | [3 / 8](../docs/help/lt.md) | [4 / 41](../store/locales/lt.json) | Use maišos reikšmė in the digest window and listing. Keep file manager separate from browser. Avoid a fixed counted noun in the last repetition. |
| [lv](strings/lv.resx) | 3 / 225 | [4 / 8](../docs/help/lv.md) | [19 / 41](../store/locales/lv.json) | Align polite instructions across copy and help. Clarify that ?? denotes a byte in search and cannot be used as a replacement. |
| [mr](strings/mr.resx) | 14 / 222 | [3 / 8](../docs/help/mr.md) | [9 / 41](../store/locales/mr.json) | Use Marathi फायली and फायलींची consistently for multiple files. A pair of hyphens marks one absent byte. Use हॅश for the digest. |
| [mt](strings/mt.resx) | 10 / 231 | [3 / 8](../docs/help/mt.md) | [5 / 41](../store/locales/mt.json) | Check feminine agreement for blokka and tab. Use a term for viewing the fill in advance. Keep undo and delete distinct. |
| [my](strings/my.resx) | 20 / 219 | [4 / 8](../docs/help/my.md) | [9 / 41](../store/locales/my.json) | Use တက်ဘ် consistently and distinguish previous from next. Express byte significance as place value and remove a literal face-covering translation of mask. |
| [nl](strings/nl.resx) | 6 / 222 | [4 / 8](../docs/help/nl.md) | [5 / 43](../store/locales/nl.json) | Retain je and use Over 0xEdit to match the menu. Distinguish scrolling from dragging tabs and a list from its files. |
| [pa-Arab](strings/pa-Arab.resx) | 23 / 222 | [4 / 8](../docs/help/pa-Arab.md) | [4 / 41](../store/locales/pa-Arab.json) | Use Punjabi plural ٹیباں in Shahmukhi. Distinguish scrolling the strip from reordering tabs. Describe a gap as an absent byte. |
| [pa-Guru](strings/pa-Guru.resx) | 21 / 222 | [4 / 8](../docs/help/pa-Guru.md) | [7 / 41](../store/locales/pa-Guru.json) | Align Gurmukhi ਬਾਈਨਰੀ, ਫ਼ਰਕ and ਡਾਟਾ ਨਿਰੀਖਕ with the commands. Clarify what is overwritten when the disk version changed. |
| [pl](strings/pl.resx) | 3 / 225 | [3 / 8](../docs/help/pl.md) | [8 / 41](../store/locales/pl.json) | Keep wzorzec in the pattern preview. Remove the fixed ending after the second variable in the last repetition and check bajt, bajty, bajtów. |
| [pt-BR](strings/pt-BR.resx) | 6 / 225 | [4 / 8](../docs/help/pt-BR.md) | [5 / 42](../store/locales/pt-BR.json) | Use guia for a tab to match the editor's menu commands. Retain salvar, arquivo, ponto flutuante and prévia. |
| [pt-PT](strings/pt-PT.resx) | 9 / 225 | [3 / 8](../docs/help/pt-PT.md) | [8 / 42](../store/locales/pt-PT.json) | Use a verificar for progressive messages and Acerca de for the actual menu. Keep ficheiro, guardar, separador and vírgula flutuante. |
| [ro](strings/ro.resx) | 21 / 225 | [6 / 8](../docs/help/ro.md) | [20 / 41](../store/locales/ro.json) | Use polite plural in sentences, compact command forms on controls and a label to avoid a missing de after a variable byte count. |
| [ru](strings/ru.resx) | 7 / 225 | [3 / 8](../docs/help/ru.md) | [7 / 42](../store/locales/ru.json) | Use шаблон for the repeated byte pattern. Clarify that XML is readable text under Windows permissions and resetting settings does not save documents. |
| [sk](strings/sk.resx) | 5 / 225 | [3 / 8](../docs/help/sk.md) | [8 / 41](../store/locales/sk.json) | Use náhľad with the Slovak control and identify the encoding explicitly. Distinguish navigation between differences from moving files. |
| [sl](strings/sl.resx) | 6 / 228 | [4 / 8](../docs/help/sl.md) | [4 / 41](../store/locales/sl.json) | Check dual bajta, zadetka, zamenjavi and ohranita. Correct agreement with masculine zadetek and the preposition before shortcuts. |
| [sv](strings/sv.resx) | 5 / 222 | [4 / 8](../docs/help/sv.md) | [5 / 41](../store/locales/sv.json) | Match position and datagranskare. Replace ambiguous sidoläget with the distance scrolled sideways. |
| [sw](strings/sw.resx) | 17 / 222 | [3 / 8](../docs/help/sw.md) | [8 / 41](../store/locales/sw.json) | Separate ruwaza (repeated pattern) from byte order. Replace a guarantee-like word for preview with onyesho la awali. Check baiti and matokeo agreement. |
| [ta](strings/ta.resx) | 14 / 222 | [4 / 8](../docs/help/ta.md) | [7 / 41](../store/locales/ta.json) | Replace the face-mask reading of mask. Use short endian names with a place-value explanation in help. Distinguish the portable edition from a phone app. |
| [te](strings/te.resx) | 12 / 222 | [3 / 8](../docs/help/te.md) | [5 / 41](../store/locales/te.json) | Use place value for endian order, clarify the absent byte and distinguish overwriting from rewriting or redoing an edit. |
| [th](strings/th.resx) | 8 / 219 | [3 / 8](../docs/help/th.md) | [6 / 41](../store/locales/th.json) | Use Thai clause spacing around shortcuts. Clarify significance, preview versus example, and the destination of a disk overwrite. |
| [tl](strings/tl.resx) | 12 / 222 | [3 / 8](../docs/help/tl.md) | [6 / 41](../store/locales/tl.json) | Use I-drag for the desktop gesture. Prefer standard endian labels to ordering by byte magnitude. Keep Tagalog separate from Filipino Store eligibility. |
| [tr](strings/tr.resx) | 9 / 222 | [3 / 8](../docs/help/tr.md) | [5 / 41](../store/locales/tr.json) | Restore the spacing in Göz at, use Dosya Gezgini and clarify that both byte orders are supported. Preserve dotted and dotless I. |
| [uk](strings/uk.resx) | 8 / 225 | [4 / 8](../docs/help/uk.md) | [5 / 41](../store/locales/uk.json) | Replace the ornamental sense of візерунок with зразок байтів, align the edit menu and retain Ukrainian apostrophes. |
| [ur](strings/ur.resx) | 13 / 222 | [5 / 8](../docs/help/ur.md) | [7 / 41](../store/locales/ur.json) | Replace a Punjabi plural with the Urdu form ٹیبوں. Refer to changes awaiting a save to avoid an unintended safety claim. |
| [uz-Cyrl](strings/uz-Cyrl.resx) | 9 / 222 | [5 / 8](../docs/help/uz-Cyrl.md) | [13 / 41](../store/locales/uz-Cyrl.json) | Keep the Cyrillic inspector label and Uzbek letters. Clarify byte significance and distinguish scrolling the row from moving individual tabs. |
| [uz-Latn](strings/uz-Latn.resx) | 10 / 222 | [5 / 8](../docs/help/uz-Latn.md) | [26 / 41](../store/locales/uz-Latn.json) | Use U+02BB for oʻ and gʻ and U+02BC in maʼlumot. Match taqqoslash and the inspector label. Explain that no account is required. |
| [vi](strings/vi.resx) | 8 / 222 | [4 / 8](../docs/help/vi.md) | [4 / 42](../store/locales/vi.json) | Distinguish the portable Windows edition from mobile software. Clarify byte weight and match the term giá trị băm. |
| [zh-Hans](strings/zh-Hans.resx) | 10 / 219 | [4 / 8](../docs/help/zh-Hans.md) | [4 / 42](../store/locales/zh-Hans.json) | Use 字节序列 for a repeated pattern, 覆盖 for overwrite and 哈希值 for the digest. Narrow the history claim to identical writes. |
| [zh-Hant](strings/zh-Hant.resx) | 11 / 219 | [3 / 8](../docs/help/zh-Hant.md) | [4 / 42](../store/locales/zh-Hant.json) | Keep Taiwan terms 檔案, 另存新檔, 位元組 and 雜湊值. Distinguish a byte sequence from an editing mode. |

## Priority language checks

These are contextual back-translations by the same AI. They identify the intended meaning and the points a fluent reader should verify. All nine locales still need native review.

| Locale and key | Reviewed wording or meaning | Question for the reviewer |
| --- | --- | --- |
| Burmese `my` · `Inspector.Big` | `အမြင့်ဆုံးနေရာတန်ဖိုးရှိ ဘိုက်အရင်` reads as “byte with the highest place value first.” The earlier wording suggested the largest numeric byte. | Is the place-value phrasing immediately clear beside the inverse option? Check syllable breaks and line height in the selector. |
| Hausa `ha` · `Hex.Mask` | `ba daidai ba ne` means “is incorrect.” The earlier `bai inganta ba` could mean “has not improved.” | Confirm the wildcard wording and whether the borrowed forms `baiti` and `baitoci` are natural for this audience. |
| Swahili `sw` · `Hex.Preview` | `Onyesho la awali` gives a view in advance. `Hakikisho` could suggest an assurance. | Check `ruwaza` for repeated pattern and noun agreement around byte counts and results. |
| Punjabi `pa-Arab` · `Tabs.Left` | `ٹیباں دی قطار کھبے سرکاؤ` means “scroll the row of tabs left.” The command leaves the active file selected. | Confirm the Shahmukhi plural, regional technical vocabulary and reading order around Latin keys. |
| Punjabi `pa-Guru` · `File.Overwrite` | `ਇਸ ਦੀ ਥਾਂ ਇਸ ਟੈਬ ਦੀਆਂ ਬਾਈਟਾਂ ਲਿਖਣੀਆਂ ਹਨ` asks whether to write the tab's bytes in place of the disk version. | Confirm respectful phrasing, byte gender and the counted-byte wording in Gurmukhi. |
| Uzbek `uz-Cyrl` · `Inspector.Big` | `Аввал юқори разрядли байт` means “high-order byte first.” | Check the paired term `қуйи разрядли` and the inspector name with a Cyrillic reader. |
| Uzbek `uz-Latn` · `Search.Empty` | `Boʻsh qiymatga almashtirsangiz, mos baytlar oʻchiriladi.` means “If you replace with an empty value, matching bytes are deleted.” | Check Latin-script usage, apostrophe conventions and the wording for a tab versus a sheet. |
| Irish `ga` · `Hex.Digest` | `Hais SHA-256` names a hash. `Achoimre` could suggest a written summary. | Confirm technical usage, initial mutations and `Líon na mbeart` for a number of bytes. |
| Maltese `mt` · `Hex.Preview` | `Dehra minn qabel` means “view in advance.” `Previżjoni` could suggest a prediction. | Check articles and agreement around `tab`, `blokka` and the borrowed plural `bytes`. |

For the other locales, native review should use the focus in the [locale notes](locale-notes.md) and the examples above. Particular uncertainties include long compounds in small controls, inflection around filenames, regional search vocabulary and the suitability of Taiwan-oriented Traditional Chinese for Hong Kong. In Croatian the existing compact command verbs were retained for consistency with existing menu labels. Assess them against the infinitive preference in the locale notes.

## Evidence and limits

- The existing `.\build.ps1 -Test` suite passed 17 checks. The existing `.\bin\Release\0xEdit.Tests.exe --ui` suite passed 7 desktop checks. These are regression results for the editor. They cannot establish fluency.
- Local comparison preserved the key sets, format arguments, guide shortcuts and example bytes. Field lengths were checked in UTF-16 units. The longest short description used 141 units, the longest feature 83, caption 69, search phrase 28 and release summary 313. All 53 records fit the project limits.
- A width check found that the long Tamil byte-order explanations needed more room. The selector now uses familiar endian names, with the significance explanation in the guide. The technical headers size themselves to the translated text.
- The existing gallery host rendered six scenes for each locale using the bundled example. The 318 slots resolve to 307 distinct pictures. Shared scenes use the same PNG file. Spot checks included the Tamil inspector, Burmese fill preview and Shahmukhi search. Full visual and functional testing across all locales and display settings remains outstanding.
- The original GitHub and Store archives remain unchanged. The [platform mapping](../store/Listing.md) still has 50 mapped Microsoft codes. Burmese has no recorded code. Gurmukhi Punjabi and Tagalog require separate decisions on `pa-IN` and `fil-PH`. All 53 local records remain available. No current Partner Center state was verified.

## Specialist review required before publication

| Area | Open human review |
| --- | --- |
| Legal and privacy | Have counsel compare the [English policy draft](../PRIVACY.md) and all localized notices with actual handling of documents, temporary files, clipboard data, settings, recent paths, migration, deletion and support messages. Some translations condense the English explanations. Check material omissions, local disclosures, retention and effective date. Preserve the [MIT license](../LICENSE) and review any localized legal explanation. |
| Regulatory and Store | Have the publisher confirm the applicable markets, privacy links and language coverage, required declarations, availability, pricing, limited language mappings and capability justification against the actual submission. The drafts have no legal or publication approval. |
| Security and data loss | Have a qualified engineer confirm the wording on `runFullTrust`, Explorer paths, local file permissions, readable XML, network and clipboard exposure, SHA-256 scope, overwrite, empty replacement and recovery. Verify those statements against the intended release build. |
| Medical and financial | No clinical advice or financial guidance was identified. No specialist assessment in those domains was performed. |

No reusable validation tools, publication exports or deployment were added in this phase.
