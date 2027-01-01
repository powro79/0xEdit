# Preparing and checking publication drafts

Generate the [standalone policy](policy.py) with `python store/policy.py` from the project root. Compare the HTML and icon under `bin/Publication/policy` with the 0xedit directory of the shared privacy repository. Verify all 53 language links, the effective date, and any changes to local storage or third-party services. The product domain redirects to GitHub. Keep promotional previews offline.

Use this repository's [product data](product.json), [localized records](Languages.md), [field rules](Listing.md) and [reviewed translations](../docs/translation-maintenance.md). A preview uses the local files, including any uncommitted changes. Check the working tree and record the reviewed revision before any authorized release.

## Validate and preview locally

From the repository root in PowerShell, run the following commands. The first is useful on its own. [Prepare.ps1](Prepare.ps1) repeats this validation on every run, even for one locale. Resolve technical failures and pending reviews before export.

~~~powershell
.\build.ps1 -ValidateLocalization
$preview = .\store\Prepare.ps1 -Platform All -Version 1.7.1
.\store\Prepare.ps1 -Platform Store -Locale 'fr,de,en-US'
.\store\Prepare.ps1 -Platform GitHub -Version 1.6.0 -Locale ar,pa-Arab
Get-Help .\store\Prepare.ps1 -Full
~~~

Open `index.html` in the returned directory under `bin\Publication`. Switch between locales, platforms and differences. The preview loads local images from this checkout. See `review.json` for machine-readable fields, warnings and comparison sources. Each run creates a fresh directory. Discard interrupted runs marked `INCOMPLETE`. Files from earlier runs remain snapshots.

Select `All`, `Store`, `GitHub` or `Website`. Use canonical application tags such as `fr` for the Store mapping `fr-FR`. Omitting `Locale` selects all 53. Omitting `Version` selects the release in [product.json](product.json). Specify a version without a leading `v`. A historical version changes the selected notes. Website and Store descriptions and pictures remain those of the current checkout.

## Export and inspect the differences

~~~powershell
$bundle = .\store\Prepare.ps1 -Mode Export -Platform All
.\store\Prepare.ps1 -Platform Website -Previous "$bundle\review.json" -Locale fr,fi
.\tests\Publication.ps1
~~~

Keep the export directory together for offline review. Only the files for the intended destination belong in a publication. Keep the report, unapproved privacy drafts and comparison inputs private.

| Destination | Files and decisions |
| --- | --- |
| Microsoft Store | `Store` contains a text sheet and JSON per mapped code, with the six referenced pictures and captions. Use the sheets for manual entry. Only Burmese is omitted from the Store. |
| GitHub Releases | `GitHub` contains a single English-led `release.md`, draft metadata, `localized-notes.md` and individual summaries. Archived tags retain the original English release body, including historical asset information. A new draft includes the selected translations. A null `tag_name` is an unfinished draft. Never post that JSON as a numbered release. |
| Website | `Website` contains the language index with aliases, JSON, guides, captions, media, licensing and marked privacy drafts. The index has no fallback if the selection excludes US English. Use the [language resolution rules](../docs/localization.md#language-resolution). The site points to GitHub. No independent web publishing service is configured. |

Without extra inputs the Store comparison uses the [four archived texts](releases/store-1.5.0.json). GitHub uses its [archive](releases/github.json). No website comparison is assumed. The optional `Previous` file compares an earlier local site export, including image digests. A missing reference shows unknown coverage. An absent language in a supplied response, a changed value and a retained extra item require different decisions. Inspect remote images separately. An asset URL or caption cannot prove a pixel match.

### Partner Center

Use the [official listing export](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/import-and-export-store-listings) for this product and submission. Save the original privately, outside Git. Keep any token, account information and asset URLs out of commits, tickets and shared reports. A template can include sensitive links. The CSV and any generated copy require the same protection.

~~~powershell
$csv = 'C:\Private\0xEdit-listings.csv'
.\store\Prepare.ps1 -Platform Store -StoreCsv $csv -Locale fr,de
.\store\Prepare.ps1 -Platform Store -StoreCsv $csv -Locale fr,de -Mode Export
~~~

The script uses the existing code spelling and retains Field, ID, Type, defaults, extra fields, trailers and other languages. It applies the scene order in `product.json`, including the en-US exception. Without a matching column, the localized sheet remains available for manual review. Only after confirming a missing column in Partner Center, pass its exact mapped code to `ConfirmStoreCode` alongside the selected app locales. A held mapping cannot be enabled by this option.

When at least one selected column is available, the export adds `PartnerCenter/listings.csv` and images with paths including the folder name. Keep the folder name and structure. Compare inherited defaults, retained features and search terms, and check every image and caption before import. Blank cells can inherit or clear values. The test suite uses synthetic data and cannot establish account acceptance.

### Optional read-only comparisons

~~~powershell
.\store\Prepare.ps1 -Platform GitHub -Version 1.6.0 -ReadGitHub
.\store\Prepare.ps1 -Platform Store -ReadStore
~~~

Only these switches enable remote GET requests. No translation is sent. GitHub reads the [public release](https://docs.github.com/en/rest/releases/releases) by tag or the latest release for an unnumbered draft. Compare the tag, title, body and asset names. Distinguish an archive discrepancy from expected differences with the next version. Verify binary digests separately before distributing an executable.

For Microsoft, supply a short-lived access token through the process environment variable `ZEROXEDIT_STORE_TOKEN` from the publisher's approved secret source. Never save it in a script, command line or file here. The script reads the [application](https://learn.microsoft.com/en-us/windows/uwp/monetize/get-an-app) and the [last published submission](https://learn.microsoft.com/en-us/windows/uwp/monetize/get-an-app-submission) for product `9N6KD8P8LC35`. It compares the managed base listing fields and flags platform overrides for separate review. A failed request stops the run. Protect the private responses. For offline use, pass an authorized local JSON response with `GitHubRelease` or `StoreSubmission` instead of the corresponding live switch. Select a single Store input per run.

## Version and publication procedure

1. Draft new summaries under `unreleased` in every locale. Once a version is approved for preparation, move each summary to that exact version and keep `unreleased` as an empty string in all locales until the next draft. An empty draft cannot be exported. A new English draft requires all 52 translations. Set `release` in `product.json` and align the executable and both manifests. Record the numbered notes and retirement of the previous draft in the [review queue](../docs/translation-maintenance.md). Preserve earlier entries and frozen evidence.
2. Run the [incremental review](../docs/translation-maintenance.md), independent linguistic review, technical and desktop suites. Review claims, native wording, privacy and capability disclosures with the responsible people. Compare fresh platform data with the exact source revision and exported files. Resolve each difference deliberately in source or leave it on hold. Regenerate and compare again after any changes.
3. Obtain explicit authorization for the target, version and operations. Keep publishing separate from validation and export. No script here creates or edits an online listing. Commit, push, Store import, release creation and publication are distinct actions.
4. Only with authorization, use the [Store package procedure](README.md#build-for-partner-center) for the approved submission package. Review **Import folder** or enter the fields manually. Import itself changes the submission. Check logos, pricing, availability, markets, declarations, language coverage and certification notes before sending. Wait for the actual outcome. Submission or certification alone is insufficient evidence of publication.
5. For an authorized GitHub release, verify owner, tag, reviewed revision, rendered Markdown, file version and checksum of the portable `0xEdit.exe`. Review the draft before publishing. Use the repository's existing site route. Never deploy a replacement website as part of this procedure.
6. Read back the published values, reconcile approved deviations and preserve the original release text in the archive once published. Keep private exports out of Git. Re-run the comparison for the numbered version and separately record the media and binary checks.
