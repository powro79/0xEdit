# 0xEdit publication sources

**Multilingual draft · review required.** These texts and screenshots describe the working tree. The last archived GitHub release is 1.6.0. No version number or publication date has been assigned to the language update. A language listed here does not imply a live storefront or an approved legal translation.

[All 53 records and galleries](Languages.md) · [English](locales/en-US.json) · [Français](locales/fr.json) · [Product data](product.json) · [Package guide](README.md)

## Where to edit

Run `.\build.ps1 -ValidateLocalization` from the repository root after changing text, mappings, release notes or images. The [offline validation guide](../docs/localization-validation.md) explains the report and the three held Store mappings.

Use the [publication procedure](Publication.md) to select locales and a version, compare local or published data, inspect a preview and export drafts. The [maintenance guide](../docs/translation-maintenance.md) covers item-level review after edits.

| Source | Responsibility |
| --- | --- |
| [product.json](product.json) | Product identity, links, approval state, channel mappings, media order, identical images and privacy references. Paths are relative to this directory. |
| [locales](locales) | One UTF-8 JSON file per BCP 47 tag. Short and long copy, six features, search phrases, captions keyed by scene, website copy, change summaries by version and a draft privacy notice. |
| [Registry](../localization/locales.xml) | Language names, scripts, direction and Store exceptions. A Windows alias does not create a listing. |
| [Resources](../localization/strings) and [guides](../docs/user-guides.md) | The subtitle is the localized `About.Description`. The first heading of each guide labels the help link. Its first paragraph supplies the Windows package description. |
| [Media](media) | Desktop PNGs and shared artwork. [Capture source](media/Captures.cs) runs in the test host. |
| [GitHub history](releases/github.json) and [Store history](releases/store-1.5.0.json) | Original public GitHub notes for 1.0.0–1.6.0 and the four historic Store texts from the 1.5.0 export. Frozen evidence, including then-current language statements. No account data, upload URLs or raw export. |

Use the same localized copy across channels. Keep Windows shortcuts, byte values, filenames, product names and hashes intact. Consult the [glossary](../localization/glossary.md) and [locale notes](../localization/locale-notes.md). Preserve earlier entries when adding a version. The short localized summaries concentrate on user-visible changes. The GitHub archive retains the exact original wording, installation instructions and checksums where present. Keep the unnumbered `unreleased` draft separate from existing versions.

## Windows desktop · Microsoft Store

Start with the exact `listing` attribute or the registry tag when absent. Compare codes case-insensitively and preserve the spelling in a fresh Partner Center export. The [MSIX language table](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/app-package-requirements#supported-languages) covers 50 mapped codes. The archived 1.5.0 export contained en-US, fr-FR, nl-NL and de-DE. The other 46 still need confirmation in this product's dashboard. Retain all 53 for the app, portable download, guides and site.

* `my` has no listed code. Do not assign a neighbouring language.
* `pa-Guru` has a possible `pa-IN` mapping. Confirm script, region and account availability before using it. Keep `pa-Arab` separate.
* `tl` is Tagalog. The supported Filipino code `fil-PH` needs editorial and platform approval before reuse.

Both review cases and the unlisted code stay out of Store language declarations and listing imports. The [package builder](Build.ps1) keeps every translation in the editor and Explorer, and tests all 53 package descriptions locally. Store builds limit the manifest and PRI descriptions to documented codes. The app’s [language fallback](../docs/localization.md) remains independent of storefront selection. The Store controls which available listing a customer sees. Never create an English duplicate under an unsupported tag.

### Fields and limits

| Field | Rule for this product |
| --- | --- |
| Title | Use the reserved name **0xEdit** throughout. Partner Center requires it for a listing without an associated package language. |
| Description | Required plain text, up to 10,000 characters. Use paragraph breaks, no links, markup or code blocks. |
| DesktopScreenshot | At least one per listing, up to ten. Six supplied. Captions are optional, up to 200 characters each. |
| ShortDescription | Optional, 1,000 characters. Target under 270. When absent, the Store can show up to 500 characters from the opening paragraph. |
| Feature | Optional, up to 20 items of 200 characters each. The Store adds bullets. |
| SearchTerm | Optional, up to seven phrases, 40 characters each and 21 words in total. Keep terms relevant to the editor. |
| ReleaseNotes | Optional for an update, maximum 1,500 characters. Leave empty for a first submission. Use the approved entry for that exact version. |
| Other optional text | Short title 50, sort title 255, voice title 255, developer 255, copyright 200, additional terms 10,000. Minimum and recommended hardware each allow 11 items of 200 characters. Leave existing values untouched unless specifically reviewed. |

Sources for [listing fields](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/add-and-edit-store-listing-info), [keywords and additional terms](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/add-additional-information), [visuals](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/screenshots-and-images) and [Store policy](https://learn.microsoft.com/en-us/windows/apps/publish/store-policies). Describe only behavior in the target build. Keep pricing, contact information and external links out of the Store description. Confirm the selected category, markets, name, capabilities and privacy URL against the actual submission.

### Partner Center interchange

The [official import and export workflow](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/import-and-export-store-listings) uses a UTF-8 CSV. Keep each exported Field, ID and Type unchanged. Use the existing default and language columns. Only add a column for a confirmed code. Number arrays from one. Pair each desktop image and caption by **scene** before applying the channel order. Use the preserved en-US order when updating that listing.

A blank cell can inherit the default or clear text. Omitting a whole unchanged row preserves it, with special handling for trailers and their metadata. Removing an image URL does not delete the image. Existing asset URLs can be reused. New images use a folder containing a single CSV and paths that include the folder name. Compare every field and the preview with a fresh export before any authorized import. Keep exports, credentials and generated packages outside Git.

## Gallery and artwork

[Icon](media/icon.png) 300 × 300, [square](media/square.png) 1080 × 1080 and [poster](media/poster.png) 720 × 1080 contain no translatable copy. The dedicated Windows app tile is available for review. The historical export has the 720 × 1080 and 1080 × 1080 logo fields populated, with the Windows 10 override off. Preserve these values pending comparison and approval. The two formats also serve as website artwork. No additional localized banner or trailer is in use.

Desktop captures are 1550 × 1000 PNGs, above the 1366 × 768 minimum. Microsoft supports 4K (3840 × 2160) and a maximum of 50 MB per PNG. Keep the essential detail in the upper two thirds, with no added ads or branding. The series uses the bundled PNG, a modified in-memory example, the fill dialog, a byte search for Aurora, the file digest and the dark theme.

```powershell
.\build.ps1 -Test
.\bin\Release\0xEdit.Tests.exe --gallery fr ar
```

Omit the tags to capture all locales. The test host uses a temporary profile, renders application controls without reading the desktop and writes to `bin/Store/Gallery`. The reference run used 125% scaling. Check the output size, type and legibility before replacing an approved scene. Keep only distinct publication images in the repository. The 318 slots use 307 distinct PNGs. Shared paths in `desktop.samePixelsAs` are byte-identical in this batch. Recheck equality on recapture. Do not assume that a shared language always gives an identical picture.

## Website, support and GitHub

[www.0xedit.com](https://www.0xedit.com/) currently points to the [project](https://github.com/powro79/0xEdit). The repository holds the site content. It does not create or deploy a second site. Use `site` for the slogan, navigation and calls to action. Keep the localized free Windows label with the x64 and system requirements on the website. Use the corresponding guide, contact email, gallery, privacy link and version summary. No separate FAQ, support portal, Apple or Google Play product was identified for this Windows application.

For a website language choice, resolve the exact tag first, then an explicit matching registry alias or the application’s same-script match, and finally en-US. Indicate the actual language and use the registry direction. Keep technical values left to right. No external platform imposes a listing schema or character cap on these site sources. Use the same short copy and accessible captions as the Windows listing.

A [GitHub release](https://docs.github.com/en/repositories/releasing-projects-on-github/managing-releases-in-a-repository) has a single tag and optional name and Markdown body. The [release API](https://docs.github.com/en/rest/releases/releases) requires the tag and provides no localized body fields or documented body character limit in the create schema. Keep one English release with links to the [language index](Languages.md) and the corresponding localized summaries. Prefer links pinned to that release tag. The portable asset is 0xEdit.exe for .NET Framework 4.8. [GitHub release limits](https://docs.github.com/en/repositories/releasing-projects-on-github/about-releases) allow up to 1,000 assets, each below 2 GiB.

## Privacy and licensing

The [public privacy notice](https://powro79.github.io/privacy-policies/0xedit/) has English, French, Dutch and German sections. The source reviewed was revision `19161a8a57851f83765ee8f034011b51a6002ea9` of the publisher's privacy repository. Use its existing anchors only. For other languages show the English link explicitly labelled English. Do not imply that these new translations are effective or that the public notice already mentions the saved language. The [Store readiness checklist](https://learn.microsoft.com/en-us/windows/apps/publish/store-readiness-checklist) requires a public policy URL for a desktop app.

The [second AI review](../localization/linguistic-review.md) covered the local drafts for all 53 locales. Native-speaker review remains pending. The [policy draft](../PRIVACY.md) and all localized notices require legal review of both editions, settings migration, language storage, retention, support contact, local requirements and effective date before publication.

In each notice follow the block order in [product.json](product.json). Insert the common settings paths after preferences and the Microsoft privacy link after services. Use `site.privacy` as the heading. Resolve menu tokens from the matching resource file, replace the UI argument `{0}` with 0xEdit and join the menu path in reading order. Replace `{support}` with the product email. Keep paths and email addresses isolated in bidirectional text. No custom terms of service were found. Preserve the [MIT license](../LICENSE) unchanged. Do not insert new Store license terms without legal approval.

## Full-trust justification

0xEdit is a .NET Framework Windows Forms desktop editor. It needs `runFullTrust` to run the desktop application, read and save files selected by the user, and open files through a packaged Windows Explorer command. The command passes the selected paths to the editor. The application runs as the current user without elevation.

## Certification notes

No sign-in is required. In English, choose File → Open example to load the bundled PNG. Select a byte to see its value, edit it and use Save As to save a copy. On Windows 11, right-click two local files and choose Edit with 0xEdit. Each opens in its own tab. Preferences and up to 20 recent file paths are stored locally. File → Recent files → Clear history removes the list.
