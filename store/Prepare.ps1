<#
.SYNOPSIS
Validates and previews 0xEdit publication drafts in a new bin\Publication folder.
.DESCRIPTION
Runs the same checks as build.ps1 -ValidateLocalization. Open index.html for
the selected content and differences. The default preview uses local sources.
Export also writes manual Store sheets, site records and GitHub Markdown for
the requested platforms. Output is for review only. No command publishes.
.PARAMETER Version
An exact release key, without v. Defaults to product.json's release. Tagged versions retain
their archived GitHub body. Other channels use current copy and versioned notes.
.PARAMETER Locale
All, or canonical application tags, as an array or a comma-separated string.
.PARAMETER StoreCsv
A fresh UTF-8 0xEdit Partner Center export. Only selected columns are updated
in a new copy. Review the PartnerCenter folder as a whole. Keep private CSVs
outside version control. Without a template, use the manual Store sheets.
.PARAMETER ConfirmStoreCode
Explicitly confirmed new Store codes missing from the CSV. Held tags are excluded.
.PARAMETER StoreSubmission
Local JSON from Get an app submission. Only base listing fields are compared.
.PARAMETER GitHubRelease
Local JSON from the GitHub releases API. Must match the project and selected tag.
.PARAMETER Previous
A previous review.json for website comparison, including image digests.
.PARAMETER ReadStore
Use the last published submission via two GETs. Supply a short-lived access
token through the process environment variable ZEROXEDIT_STORE_TOKEN.
.PARAMETER ReadGitHub
Read the public release by tag, or the latest release for an unnumbered draft.
.EXAMPLE
.\store\Prepare.ps1 -Platform All -Mode Export
.EXAMPLE
.\store\Prepare.ps1 -Platform Store -Locale fr,de -StoreCsv C:\Private\listings.csv
.EXAMPLE
.\store\Prepare.ps1 -Platform GitHub -Version 1.6.0 -ReadGitHub
.EXAMPLE
.\store\Prepare.ps1 -Platform Website -Locale 'ar,pa-Arab' -Previous C:\Reviews\review.json
.LINK
https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/import-and-export-store-listings
.LINK
https://learn.microsoft.com/en-us/windows/uwp/monetize/get-an-app-submission
.LINK
https://docs.github.com/en/rest/releases/releases
#>
[CmdletBinding()]
param(
    [ValidateSet('All','Store','GitHub','Website')][string]$Platform = 'All',
    [string]$Version,
    [string[]]$Locale = @('All'),
    [ValidateSet('Preview','Export')][string]$Mode = 'Preview',
    [string]$StoreCsv,
    [string[]]$ConfirmStoreCode = @(),
    [string]$StoreSubmission,
    [string]$GitHubRelease,
    [string]$Previous,
    [switch]$ReadStore,
    [switch]$ReadGitHub
)
$ErrorActionPreference = 'Stop'
$Mode = if ($Mode -eq 'Export') { 'Export' } else { 'Preview' }
$root = Split-Path -Parent $PSScriptRoot
$store = $PSScriptRoot
. "$store\Preparation\Content.ps1"
. "$store\Preparation\Compare.ps1"
. "$store\Preparation\PartnerCenter.ps1"

$wantStore = $Platform -in 'All','Store'
$wantGitHub = $Platform -in 'All','GitHub'
$wantWebsite = $Platform -in 'All','Website'
$product = Read-Record "$store\product.json"
if (!$PSBoundParameters.ContainsKey('Version')) { $Version = $product.release }
if ($Version -cnotmatch '\A(?:unreleased|[0-9]+\.[0-9]+\.[0-9]+)\z') { throw 'Use an exact release key or unreleased.' }
if (($StoreCsv -and $StoreSubmission) -or ($ReadStore -and ($StoreCsv -or $StoreSubmission))) {
    throw 'Select only one Store comparison source.'
}
if (($StoreCsv -or $ReadStore -or $StoreSubmission) -and !$wantStore) { throw 'Select Store or All.' }
if ($ReadGitHub -and $GitHubRelease) { throw 'Select only one GitHub comparison source.' }
if (($ReadGitHub -or $GitHubRelease) -and !$wantGitHub) { throw 'Select GitHub or All.' }
if ($ConfirmStoreCode.Count -and !$StoreCsv) { throw 'New Store columns require a Partner Center CSV.' }
if ($Previous -and !$wantWebsite) { throw 'Previous compares website data. Select Website or All.' }

$english = Read-Record "$store\locales\$($product.fallback).json"
if ([string]::IsNullOrWhiteSpace($english.releases.$Version)) { throw "No release notes for $Version." }
$registry = [xml][IO.File]::ReadAllText("$root\localization\locales.xml")
$locales = @($registry.locales.locale)
$requested = @($Locale -split ',' | ForEach-Object { $_.Trim() })
if ($requested.Count -ne 1 -or $requested[0] -ne 'All') {
    foreach ($tag in $requested) {
        if (!$tag -or $tag -notin $locales.tag) { throw "Unknown application locale '$tag'." }
    }
    $locales = @($locales | Where-Object { $_.tag -in $requested })
    if ($locales.Count -ne $requested.Count) { throw 'Specify each locale once.' }
}

# Always validate the working tree and the embedded catalogs before reading a
# remote comparison source or creating any review/export directory.
& "$root\build.ps1" -ValidateLocalization | Out-Host
if ($LASTEXITCODE) { throw 'Localization validation failed.' }

$ms = $product.microsoftStore
$gh = $product.github
$csv = $null
$previousSite = $null
$notes = [Collections.Generic.List[string]]::new()
$records = [Collections.Generic.List[object]]::new()
$changes = [Collections.Generic.List[object]]::new()
$images = @{}
$baselines = [ordered]@{}
# Windows PowerShell returns an entire JSON array as one pipeline item.
$history = Read-Record "$store\$($gh.originals)"
$releaseTag = $null
if ($Version -ne 'unreleased') { $releaseTag = $gh.tag.Replace('{version}', $Version) }
$original = if ($releaseTag) { $history | Where-Object { $_.tag -ceq $releaseTag } }
if ($wantStore) {
    if ($StoreCsv) { $csv = Read-PartnerCsv $StoreCsv }
    $oldStore = Get-StoreBaseline
    $notes.Add('Review remote images visually. A URL, filename or caption cannot establish image equality.')
    $notes.Add('Partner Center metadata, existing logos, trailers, pricing and certification settings are outside the managed fields.')
}
if ($wantWebsite) {
    if ($Previous) {
        $prior = Read-Record $Previous
        if ($prior.product -cne $product.name -or $prior.schema -ne 1 -or !$prior.records.website) {
            throw 'Expected a previous 0xEdit review.json containing website records.'
        }
        $previousSite = @{}
        foreach ($record in $prior.records) {
            if ($record.website) { $previousSite[$record.tag] = $record.website }
        }
        $baselines.Website = "Local review $($prior.version) - $($prior.createdUtc)"
    } else { $baselines.Website = 'No previous review. The site redirects to GitHub.' }
}
if ($wantGitHub) {
    $published = Get-GitHubBaseline
}
foreach ($item in $locales) {
    $tag = $item.tag
    $copy = Read-Record (Join-Path $store $product.locales.Replace('{tag}',$tag))
    $record = [ordered]@{ tag=$tag; name=$item.name; script=$item.script; dir='ltr' }
    if ($item.dir -eq 'rtl') { $record.dir = 'rtl' }
    if ($wantGitHub) { $record.summary = $copy.releases.$Version }
    if ($wantStore) {
        if ($item.store -in $ms.excludeStoreStatus) {
            $record.held = if ($item.candidate) { "Review $($item.candidate)" } else { 'Unlisted' }
        } else {
            $code = if ($item.listing) { $item.listing } else { $tag }
            $record.code = $code
            $record.store = New-StoreFields $tag $copy
            Compare-StoreFields $tag $code $record.store $oldStore[$code]
        }
    }
    if ($wantWebsite) {
        $record.website = New-SiteRecord $tag $copy $record.dir
        if ($null -ne $previousSite) { Compare-SiteRecord $tag $record.website $previousSite[$tag] }
    }
    $records.Add($record)
}

if ($wantGitHub) {
    $release = New-GitHubRelease
    Compare-GitHubRelease $release $published
}
$eligible = @($records | Where-Object { $_.code })
$held = @($records | Where-Object { $_.held })
if ($held.Count) { $notes.Add("Held outside Store export: $($held.tag -join ', ').") }
if ($wantStore -and $eligible.Count) {
    if ($csv) {
        Set-PartnerCells $csv $eligible ($ConfirmStoreCode -split ',')
        foreach ($entry in $eligible) {
            $entry.inCsv = $entry.code -in $csv.Selected
        }
    }
    else { $notes.Add('Manual Store files only. A matching Partner Center export is needed for an import CSV.') }
}
if ($Version -eq 'unreleased') { $notes.Add('No tag or publication date has been assigned to this draft.') }
else { $notes.Add('Version selects release notes. The listing, website and screenshots describe the working tree.') }
$notes.Add('Draft only. Native review and legal approval of privacy drafts are pending.')
$stamp = [DateTime]::UtcNow
$review = [ordered]@{
    schema=1; product=$product.name; version=$Version; platform=$Platform; mode=$Mode
    createdUtc=$stamp.ToString('u'); publication=$product.review.publication
    baselines=$baselines; warnings=$notes; records=$records; changes=$changes
}
if ($wantGitHub) { $review.github=$release }
if ($csv -and $eligible.Count) { $review.columns=$csv.Selected }
$dir = Join-Path "$root\bin\Publication" ("{0}-{1}-{2}-{3}-{4}" -f $Version,$Platform,$Mode,$stamp.ToString('yyyyMMdd-HHmmss'),[guid]::NewGuid().ToString('N').Substring(0,8))
if (Test-Path -LiteralPath $dir) { throw 'Output already exists.' }
[void][IO.Directory]::CreateDirectory($dir)
Write-Utf8 "$dir\INCOMPLETE" 'Do not use this interrupted run.'
if ($Mode -eq 'Export') {
    if ($wantGitHub) { Write-GitHubFiles $release $records }
    if ($wantWebsite) { Write-SiteFiles $records }
    if ($eligible.Count) {
        Write-StoreFiles $eligible
        if ($csv) { Write-PartnerFolder $csv $eligible }
    }
}
Copy-Item -LiteralPath "$root\bin\localization-report.txt" -Destination $dir
$json = ConvertTo-Json -InputObject $review -Depth 20
Write-Utf8 "$dir\review.json" $json
$html = [IO.File]::ReadAllText("$store\Preparation\Review.html")
# Inline data for file:// operation. Keep even a remote closing script tag inert.
Write-Utf8 "$dir\index.html" $html.Replace('__REVIEW__',$json.Replace('<','\u003c'))
[IO.File]::Delete("$dir\INCOMPLETE")
Write-Host "$Platform / $Version / $Mode - $($records.Count) locales, $($eligible.Count) Store targets, $($held.Count) held."
Write-Host "Review: $dir\index.html"
return $dir
