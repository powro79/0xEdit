# Offline tests. The synthetic CSV never leaves the test directory.
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$store=Join-Path $root 'store'
. "$store\Preparation\Content.ps1"
. "$store\Preparation\Compare.ps1"
. "$store\Preparation\PartnerCenter.ps1"
function Assert-Review($ok,$message) { if (!$ok) { throw $message } }
function Assert-Rejection([scriptblock]$action,$reason) {
    try { & $action | Out-Null }
    catch {
        if ($_.Exception.Message -like "*$reason*") { return }
        throw
    }
    throw "Expected rejection: $reason"
}
$product=Read-Record "$store\product.json"
$ms=$product.microsoftStore
$gh=$product.github
$version=$product.release
$images=@{}
$notes=[Collections.Generic.List[string]]::new()
$changes=[Collections.Generic.List[object]]::new()
$registry=[xml][IO.File]::ReadAllText("$root\localization\locales.xml")
$prepare="$store\Prepare.ps1"
Assert-Rejection { & $prepare -Version '0.0.0' } 'No release notes'
if (!(Read-Record "$store\locales\en-US.json").releases.unreleased) {
    Assert-Rejection { & $prepare -Version 'unreleased' } 'No release notes'
}
Assert-Rejection { & $prepare -Locale 'fr-FR' } 'Unknown application locale'
Assert-Rejection { & $prepare -Locale 'fr,FR' } 'each locale once'
Assert-Rejection { & $prepare -ReadStore -StoreCsv invalid } 'one Store comparison'
Assert-Rejection { & $prepare -Version '..\release' } 'exact release key'

$out=& $prepare -Mode Export
$report=Read-Record "$out\review.json"
Assert-Review ($report.records.Count -eq 53 -and !(Test-Path "$out\INCOMPLETE")) 'Incomplete export'
Assert-Review (!(Test-Path "$out\PartnerCenter")) 'Import without a template'
Assert-Review (@(Get-ChildItem "$out\Store\*.json").Count -eq 52) 'Store eligibility'
Assert-Review (@(Get-ChildItem "$out\GitHub\locales\*.json").Count -eq 53) 'GitHub count'
Assert-Review (@(Get-ChildItem "$out\Website\media\desktop" -Recurse -Filter *.png).Count -eq 307) 'Shared images'
$release=Read-Record "$out\GitHub\release.json"
$expectedTag=if ($version -ne 'unreleased') { "v$version" }
Assert-Review ($report.version -ceq $version -and $release.draft -and $release.tag_name -ceq $expectedTag) 'Unexpected GitHub tag or state'
foreach ($item in $registry.locales.locale) {
    $tag=$item.tag
    $rec=$report.records | Where-Object tag -CEQ $tag
    $copy=Read-Record "$store\locales\$tag.json"
    $web=Read-Record "$out\Website\$tag.json"
    $summary=Read-Record "$out\GitHub\locales\$tag.json"
    Assert-Review ($summary.summary -and $summary.summary -ceq $copy.releases.$version -and $release.body.Contains($summary.summary)) "$tag release"
    Assert-Review ($web.releaseNotes -ceq $summary.summary -and $web.subtitle -and $web.guideTitle) "$tag website"
    Assert-Review ($web.privacyDraft.paragraphs.Count -eq 8 -and ($web.privacyDraft.paragraphs -join ' ') -notmatch '\{.*?\}') "$tag privacy"
    Assert-Review ($web.privacyLanguage -ceq $tag -and $web.privacyUrl.EndsWith("#$tag")) "$tag privacy anchor"
    Assert-Review (($item.dir -eq 'rtl') -eq ($web.direction -eq 'rtl')) "$tag direction"
    foreach ($asset in ($web.gallery + $web.artwork)) {
        Assert-Review ((Get-FileHash -LiteralPath "$out\Website\$($asset.path)").Hash -eq $asset.sha256) "$tag asset"
    }
    if ($tag -eq 'my') {
        Assert-Review ($rec.held -and !$rec.store -and !$rec.code) "$tag held"
        continue
    }
    $code=if ($item.listing) { $item.listing } else { $tag }
    $listing=Read-Record "$out\Store\$code.json"
    Assert-Review ($listing.Title -ceq '0xEdit' -and $listing.Description -ceq $copy.description -and
        $listing.ReleaseNotes -ceq $copy.releases.$version) "$tag copy"
    if ($tag -eq 'tl') { Assert-Review ($listing.ShortDescription -ceq (Read-Record "$store/platforms/fil-PH.json").shortDescription) "Filipino override" }
    for ($i=1;$i -le $copy.keywords.Count;$i++) {
        Assert-Review ($listing."SearchTerm$i" -ceq $copy.keywords[$i-1]) "$tag SearchTerm$i"
    }
    $order=if ($tag -eq 'en-US') { $ms.orderOverrides.'en-US' } else { $product.desktop.order }
    foreach ($i in 1..6) {
        Assert-Review ($listing."Feature$i" -ceq $copy.features[$i-1]) "$tag Feature$i"
        $scene=$order[$i-1]
        $path=$listing."DesktopScreenshot$i"
        Assert-Review ($listing."DesktopScreenshotCaption$i" -ceq $copy.captions.$scene -and
           $path.EndsWith("/$scene.png") -and (Test-Path -LiteralPath "$out\Store\$path")) "$tag scene $i"
    }
}
Write-Host 'PASS  All publication records, order, captions, shared media, legal and language boundaries'

$dir=[IO.Directory]::CreateDirectory((Join-Path "$root\obj" ('publication-test-'+[guid]::NewGuid().ToString('N')))).FullName
$file=Join-Path $dir 'input.csv'
$old=@('Field,ID,Type,default,fr-fr,en-US')
$entries=foreach ($tag in 'fr','de','ar') {
    $copy=Read-Record "$store\locales\$tag.json"
    $code=@{fr='fr-FR';de='de-DE';ar='ar'}[$tag]
    [ordered]@{ code=$code; store=New-StoreFields $tag $copy }
}
$n=100
foreach ($key in $entries[0].store.Keys) {
    $n++
    $type=if ($key -match '^DesktopScreenshot\d+$') { 'Relative path' } else { 'Text' }
    $text=if ($key -eq 'Title') { '0xEdit' } else { 'Original' }
    $old+="$key,$n,$type,$text,,$text"
}
$old+='Trailer1,600,Relative path,,https://example.invalid/keep,'
$old+='Unmanaged,601,Text,"Keep ""quotes"", too",,"line one'+"`r`n"+'line two"'
[IO.File]::WriteAllLines($file,[string[]]$old,[Text.UTF8Encoding]::new($true))
$hash=(Get-FileHash $file).Hash
$csv=Read-PartnerCsv $file
Assert-Review ($csv.Listings['fr-FR'].Description -ceq 'Original') 'Default inheritance'
Assert-Rejection { Set-PartnerCells $csv $entries @('pa-IN') } 'eligible Store codes'
Set-PartnerCells $csv $entries @('de-DE')
Write-PartnerFolder $csv $entries
$after=Read-PartnerCsv "$dir\PartnerCenter\listings.csv"
Assert-Review ((Get-FileHash $file).Hash -eq $hash) 'CSV modified'
Assert-Review (($after.Header -join ',') -ceq 'Field,ID,Type,default,fr-fr,en-US,de-DE') 'Column preservation'
Assert-Review ($after.Fields.Description[4] -ceq $entries[0].store.Description -and
    $after.Fields.Description[6] -ceq $entries[1].store.Description) 'CSV multiline translation'
$source=Read-PartnerCsv $file
foreach ($row in $source.Rows) {
    $result=$after.Fields[$row[0]]
    foreach ($col in 0,1,2,3,5) { Assert-Review ($row[$col] -ceq $result[$col]) "Changed $($row[0]) column $col" }
}
Assert-Review ($after.Fields.Trailer1[4] -ceq 'https://example.invalid/keep' -and
   (Test-Path "$dir\$($after.Fields.DesktopScreenshot6[6])") -and
   @((Get-ChildItem "$dir\PartnerCenter" -Recurse -Filter '*.csv')).Count -eq 1) 'Import folder'
Write-Utf8 "$dir\bad.csv" (($old + $old[1]) -join "`n")
Assert-Rejection { Read-PartnerCsv "$dir\bad.csv" } 'duplicate'
Write-Utf8 "$dir\foreign.csv" (($old -join "`n").Replace('0xEdit','Other'))
Assert-Rejection { Read-PartnerCsv "$dir\foreign.csv" } 'title'
Write-Host 'PASS  UTF-8 CSV, defaults, untouched cells, quoted multiline data, explicit new column and guarded import'

$raw='{"fileUploadUrl":"private-marker","listings":{"fr-fr":{"baseListing":{"title":"0xEdit","description":"old","features":["a","b"],"keywords":["key"],"images":[{"imageType":"Screenshot","description":"one","fileName":"private-marker"}]}}}}'
$sample=$raw | ConvertFrom-Json
$mapped=Convert-SubmissionListings $sample
Assert-Review ($mapped['fr-FR'].Feature2 -ceq 'b' -and $mapped['fr-FR'].DesktopScreenshotCaption1 -ceq 'one' -and
    ($mapped | ConvertTo-Json -Depth 10) -notmatch 'private-marker') 'Store API projection'
Compare-StoreFields fr fr-FR $entries[0].store $mapped['fr-fr']
Assert-Review (@($changes | Where-Object { $_.field -eq 'Description' -and $_.before -ceq 'old' }).Count -eq 1) 'Store diff'
$changes.Clear()
$fr=New-SiteRecord fr (Read-Record "$store\locales\fr.json") ltr
Compare-SiteRecord fr $fr (Read-Record "$out\Website\fr.json")
Assert-Review ($changes.Count -eq 0) 'False website diff'
$preview=& $prepare -Mode Preview -Locale 'de,fr' -Version '1.6.0' -Previous "$out\review.json" -StoreCsv $file -ConfirmStoreCode de-DE
$result=Read-Record "$preview\review.json"
Assert-Review (!$result.records[2] -and $result.records.Count -eq 2 -and $result.github.tag -ceq 'v1.6.0' -and
    $result.columns.Count -eq 2 -and !(Test-Path "$preview\PartnerCenter") -and !(Test-Path "$preview\GitHub")) 'Preview isolation'
Assert-Review (@($result.changes | Where-Object channel -EQ Website).Count -eq 4) 'Expected version and notes only'
Assert-Review (@($result.changes | Where-Object channel -EQ GitHub).Count -eq 0) 'Expected original GitHub release'
Write-Host 'PASS  API projection, field comparison, version selection, preview isolation and website comparison'
