# Remote reads are opt-in. The only paths are fixed API destinations and
# validated tag/submission identifiers. Never log response bodies or headers.
function Read-PublishedJson([uri]$Uri, $Headers) {
    try {
        Invoke-RestMethod -Uri $Uri -Method Get -Headers $Headers -MaximumRedirection 0 -TimeoutSec 30 -ErrorAction Stop
    } catch { throw "Read failed on $($Uri.Host). Verify access and the target. No archive substituted." }
}

function Get-GitHubBaseline {
    if (!$ReadGitHub -and !$GitHubRelease) {
        $ref = if ($original) { $original } else { $history[0] }
        $baselines.GitHub = "Local archive $($ref.tag)"
        return $ref
    }
    if ($ReadGitHub) {
        $route = if ($releaseTag) { "tags/$releaseTag" } else { 'latest' }
        $raw = Read-PublishedJson "https://api.github.com/repos/powro79/0xEdit/releases/$route" @{
            Accept='application/vnd.github+json'; 'User-Agent'='0xEdit-listing-review'
        }
        $source = 'GitHub public API'
    } else {
        $raw = Read-Record $GitHubRelease
        $source = 'Local GitHub API response'
    }
    if (!$raw.tag_name -or $raw.draft -or $raw.html_url -cne "$($gh.releases)/tag/$($raw.tag_name)" -or
        ($releaseTag -and $raw.tag_name -cne $releaseTag)) {
        throw 'Expected a published release from powro79/0xEdit for the selected tag.'
    }
    $baselines.GitHub = "$source $($raw.tag_name)"
    [ordered]@{ tag=$raw.tag_name; name=$raw.name; body=$raw.body; asset=(@($raw.assets | ForEach-Object { $_.name }) -join ', ') }
}

function Convert-SubmissionListings($Submission) {
    if (!$Submission.listings -or !$Submission.listings.PSObject.Properties.Name) {
        throw 'Expected Store submission listings.'
    }
    $result = @{}
    foreach ($property in $Submission.listings.PSObject.Properties) {
        $listing = $property.Value.baseListing
        if (!$listing -or ($listing.title -and $listing.title -cne $product.name)) {
            throw 'Unexpected Store product or missing base listing.'
        }
        if ($property.Value.platformOverrides.PSObject.Properties.Name) {
            $notes.Add("Review platform overrides separately for $($property.Name).")
        }
        $fields = @{}
        foreach ($name in 'Title','Description','ShortDescription','ReleaseNotes') {
            if ($listing.PSObject.Properties[$name]) { $fields[$name] = [string]$listing.$name }
        }
        $n=0
        foreach ($feature in $listing.features) { $n++; $fields["Feature$n"]=$feature }
        $n=0
        foreach ($term in $listing.keywords) { $n++; $fields["SearchTerm$n"]=$term }
        $n=0
        foreach ($image in $listing.images) {
            if ($image.imageType -eq 'Screenshot') {
                $n++
                $fields["DesktopScreenshot$n"] = 'Remote image'
                $fields["DesktopScreenshotCaption$n"] = [string]$image.description
            }
        }
        $result[$property.Name] = $fields
    }
    $result
}

function Get-StoreBaseline {
    if ($csv) {
        $baselines.Store = 'Partner Center CSV (local export, default values resolved)'
        return $csv.Listings
    }
    if ($ReadStore) {
        if (!$env:ZEROXEDIT_STORE_TOKEN) { throw 'ReadStore requires ZEROXEDIT_STORE_TOKEN in the process environment.' }
        $headers = @{ Authorization="Bearer $env:ZEROXEDIT_STORE_TOKEN" }
        $uri = "https://manage.devcenter.microsoft.com/v1.0/my/applications/$($ms.productId)"
        $app = Read-PublishedJson $uri $headers
        $id = [string]$app.lastPublishedApplicationSubmission.id
        if ($app.id -ne $ms.productId -or $id -notmatch '\A[0-9]+\z') { throw 'Published Store submission unavailable.' }
        $submission = Read-PublishedJson "$uri/submissions/$id" $headers
        if ($submission.id -ne $id) { throw 'Unexpected Store submission.' }
        $baselines.Store = 'Microsoft Store API - last published submission'
        return Convert-SubmissionListings $submission
    }
    if ($StoreSubmission) {
        $baselines.Store = 'Local Store submission response (publication status unverified)'
        return Convert-SubmissionListings (Read-Record $StoreSubmission)
    }
    $baselines.Store = 'Local Store archive 1.5.0 (four locales, text only)'
    $snapshot = Read-Record (Join-Path $store $ms.history.snapshot)
    $result = @{}
    foreach ($p in $snapshot.PSObject.Properties) {
        $fields = @{}
        foreach ($f in $p.Value.PSObject.Properties) { $fields[$f.Name] = $f.Value }
        $result[$p.Name]=$fields
    }
    $result
}

function Add-ReviewChange($Channel,$Tag,$Field,$Before,$After,$State) {
    if (!$State) {
        $old = ([string]$Before).Replace("`r`n","`n")
        $new = ([string]$After).Replace("`r`n","`n")
        if ([string]::Equals($old,$new,[StringComparison]::Ordinal)) { return }
        $State='changed'
    }
    $changes.Add([ordered]@{ channel=$Channel; tag=$Tag; field=$Field; state=$State; before=$Before; after=$After })
}

function Compare-GitHubRelease($Candidate,$Reference) {
    $archive = $history | Where-Object tag -CEQ $Reference.tag
    foreach ($key in 'tag','name','body','asset') {
        if ($archive -and ($ReadGitHub -or $GitHubRelease)) {
            Add-ReviewChange 'GitHub archive' '*' $key $Reference.$key $archive.$key
        }
        Add-ReviewChange 'GitHub' '*' $key $Reference.$key $Candidate.$key
    }
    if (!$archive) { $notes.Add('The observed GitHub tag has no corresponding local archive entry.') }
}

function Compare-StoreFields($Tag,$Code,$Fields,$Reference) {
    if ($null -eq $Reference) {
        $state = if ($csv -or $ReadStore -or $StoreSubmission) { 'absent' } else { 'unknown' }
        Add-ReviewChange Store $Tag $Code $null $null $state
        return
    }
    foreach ($key in $Fields.Keys) {
        if ($key -match '^DesktopScreenshot\d+$') {
            Add-ReviewChange Store $Tag $key $null $Fields[$key] 'inspect image'
        } elseif (!$Reference.ContainsKey($key)) {
            Add-ReviewChange Store $Tag $key $null $Fields[$key] 'unknown'
        } else {
            Add-ReviewChange Store $Tag $key $Reference[$key] $Fields[$key]
        }
    }
    foreach ($key in $Reference.Keys) {
        if ($key -match '^(Feature|SearchTerm|DesktopScreenshot(Caption)?)\d+$' -and !$Fields.Contains($key) -and $Reference[$key]) {
            $value = if ($key -match '^DesktopScreenshot\d+$') { 'Remote image' } else { $Reference[$key] }
            Add-ReviewChange Store $Tag $key $value $null 'retained'
        }
    }
}

function Compare-SiteRecord($Tag,$Web,$Reference) {
    if (!$Reference) { Add-ReviewChange Website $Tag 'locale' $null $Tag 'absent'; return }
    foreach ($key in $Web.Keys) {
        $a = ConvertTo-Json -InputObject $Reference.$key -Depth 10 -Compress
        $b = ConvertTo-Json -InputObject $Web[$key] -Depth 10 -Compress
        Add-ReviewChange Website $Tag $key $a $b
    }
    foreach ($property in $Reference.PSObject.Properties) {
        if (!$Web.Contains($property.Name)) {
            Add-ReviewChange Website $Tag $property.Name $null $null 'previous only'
        }
    }
}
