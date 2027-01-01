function Read-Record([string]$Path) {
    $file = (Resolve-Path -LiteralPath $Path).Path
    try { [IO.File]::ReadAllText($file, [Text.UTF8Encoding]::new($false,$true)) | ConvertFrom-Json }
    catch { throw "Invalid UTF-8 JSON in $([IO.Path]::GetFileName($file))." }
}

function Write-Utf8($Path, [string]$Text) {
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($Path))
    [IO.File]::WriteAllText($Path,$Text,[Text.UTF8Encoding]::new($false,$true))
}

function Write-Record($Path,$Value) {
    Write-Utf8 $Path (ConvertTo-Json -InputObject $Value -Depth 16)
}

function Copy-Media($Destination, $Relative) {
    $target = Join-Path $Destination $Relative
    if (!(Test-Path -LiteralPath $target)) {
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target))
        [IO.File]::Copy((Join-Path $store $Relative),$target)
    }
}

function Get-MediaHash($Path) {
    if (!$images.ContainsKey($Path)) {
        $images[$Path] = (Get-FileHash -LiteralPath (Join-Path $store $Path) -Algorithm SHA256).Hash
    }
    $images[$Path]
}

function Get-Scenes($Tag,$Copy,[switch]$ForStore) {
    $desktop = $product.desktop
    $order = $desktop.order
    if ($ForStore -and $ms.orderOverrides.$Tag) { $order = $ms.orderOverrides.$Tag }
    $sharing = $desktop.samePixelsAs.$Tag
    foreach ($scene in $order) {
        $source = $Tag
        if ($sharing.'*') { $source = $sharing.'*' }
        elseif ($sharing.$scene) { $source = $sharing.$scene }
        $path = $desktop.images.Replace('{tag}',$source).Replace('{scene}',$scene)
        [ordered]@{ scene=$scene; path=$path; caption=$Copy.captions.$scene; sha256=Get-MediaHash $path }
    }
}

function New-StoreFields($Tag,$Copy) {
    $fields = [ordered]@{
        Title=$product.name; Description=$Copy.description; ShortDescription=$Copy.shortDescription
        ReleaseNotes=$Copy.releases.$Version
    }
    $n = 0
    if ($Tag -eq 'tl') {
        $fields.ShortDescription = (Read-Record "$store/platforms/fil-PH.json").shortDescription
    }
    foreach ($feature in $Copy.features) { $n++; $fields["Feature$n"] = $feature }
    $n = 0
    foreach ($term in $Copy.keywords) { $n++; $fields["SearchTerm$n"] = $term }
    $n = 0
    foreach ($image in Get-Scenes $Tag $Copy -ForStore) {
        $n++
        $fields["DesktopScreenshot$n"] = $image.path
        $fields["DesktopScreenshotCaption$n"] = $image.caption
    }
    $fields
}

function Write-StoreFiles($Entries) {
    foreach ($entry in $Entries) {
        $fields = $entry.store
        $base = "$dir\Store\$($entry.code)"
        Write-Record "$base.json" $fields
        $lines = foreach ($key in $fields.Keys) {
            if ($key -match '^DesktopScreenshot\d+$') { Copy-Media "$dir\Store" $fields[$key] }
            "[$key]"; $fields[$key]; ''
        }
        Write-Utf8 "$base.txt" ($lines -join [Environment]::NewLine)
    }
}

function New-SiteRecord($Tag,$Copy,$Direction) {
    $site = $product.website
    $policy = $product.privacy
    $anchor = $policy.anchors.$Tag
    if (!$anchor) { $anchor=$policy.anchorFallback }
    $guide = [IO.File]::ReadAllText((Join-Path $store $product.guide.Replace('{tag}',$Tag))).Replace("`r`n","`n")
    $xml = [xml][IO.File]::ReadAllText((Join-Path $store $product.resources.Replace('{tag}',$Tag)))
    $strings = @{}
    foreach ($row in $xml.root.data) { $strings[$row.name]=[string]$row.value }
    $tokens = @{}
    foreach ($menu in $policy.menuTokens.PSObject.Properties) {
        $path = foreach ($key in $menu.Value) { $strings[$key].Replace('{0}',$product.name) }
        $tokens[$menu.Name] = $path -join ' > '
    }
    $tokens.support = $product.support
    $paragraphs = foreach ($block in $policy.blocks) {
        if ($block -eq 'editions') {
            foreach ($edition in $policy.editions.PSObject.Properties) {
                "$($edition.Name) - $($edition.Value)"
            }
        } elseif ($block -eq 'microsoft') { $policy.microsoft }
        else {
            $text = $Copy.privacy.$block
            foreach ($key in $tokens.Keys) {
                $value = $tokens[$key]
                if ($Direction -eq 'rtl') {
                    $isolate = if ($key -eq 'support') { [char]0x2066 } else { [char]0x2068 }
                    $value = "$isolate$value$([char]0x2069)"
                }
                $text = $text.Replace("{$key}",$value)
            }
            if ($text -match '\{[a-z0-9]+\}') { throw "Unresolved privacy token in $Tag." }
            $text
        }
    }
    $artwork = foreach ($art in $site.artwork.PSObject.Properties) {
        [ordered]@{ role=$art.Name; path=$art.Value; sha256=Get-MediaHash $art.Value }
    }
    [ordered]@{
        locale=$Tag; direction=$Direction; name=$product.name; subtitle=$strings[$product.subtitle]
        site=$Copy.site; shortDescription=$Copy.shortDescription; description=$Copy.description
        features=$Copy.features; keywords=$Copy.keywords; version=$Version; releaseNotes=$Copy.releases.$Version
        gallery=@(Get-Scenes $Tag $Copy); artwork=@($artwork)
        requirements="$($ms.architecture) / Windows $($ms.minimumOS)+ / $($gh.runtime)"
        download=$ms.url; source=$gh.url; contact="mailto:$($product.support)"
        guideTitle=$guide.Split("`n")[0].Substring(2); guide=$guide
        privacyUrl=$policy.publicUrl+'#'+$anchor; privacyLanguage=$anchor
        privacyLabel=if ($policy.anchors.$Tag) { $Copy.site.privacy } else { $Copy.site.privacy+' (English)' }
        privacyDraft=[ordered]@{ status=$policy.status; title=$Copy.site.privacy; paragraphs=@($paragraphs) }
    }
}

function Write-SiteFiles($Entries) {
    $dest = "$dir\Website"
    $languages = foreach ($entry in $Entries) {
        $web = $entry.website
        $file = "$($entry.tag).json"
        Write-Record "$dest\$file" $web
        foreach ($asset in ($web.gallery + $web.artwork)) { Copy-Media $dest $asset.path }
        $locale = $registry.locales.locale | Where-Object tag -EQ $entry.tag
        [ordered]@{ tag=$entry.tag; name=$entry.name; script=$entry.script; direction=$entry.dir
                    aliases=@($locale.aliases -split ' ' | Where-Object { $_ }); file=$file }
    }
    $fallback = $null
    if ($product.fallback -in $Entries.tag) { $fallback = $product.fallback }
    Write-Record "$dest\languages.json" ([ordered]@{ fallback=$fallback; languages=@($languages) })
    Copy-Item -LiteralPath (Join-Path $store $product.license) -Destination "$dest\LICENSE"
}

function New-GitHubRelease {
    # Never attach today's translations to a historical tag or change an archived body.
    if ($original) {
        return [ordered]@{ tag=$original.tag; name=$original.name; body=$original.body; asset=$original.asset }
    }
    $name = if ($releaseTag) { "$($product.name) $releaseTag" } else { "$($product.name) (unreleased)" }
    $body = "## Changes`n`n$($english.releases.$Version)`n`n$($gh.asset) - $($gh.runtime)"
    $body += "`n`n[Localized notes](#localized-notes)`n`n## Localized notes"
    foreach ($entry in $records) {
        $body += "`n`n### $($entry.name) ($($entry.tag))`n`n$($entry.summary)"
    }
    [ordered]@{ tag=$releaseTag; name=$name; body=$body; asset=$gh.asset }
}

function Write-GitHubFiles($Release,$Entries) {
    $dest = "$dir\GitHub"
    Write-Utf8 "$dest\release.md" $Release.body
    $notesByLanguage = foreach ($entry in $Entries) {
        $tag = $entry.tag
        $body = $entry.summary
        "## $($entry.name) ($tag)"; ''; $body; ''
        Write-Record "$dest\locales\$tag.json" ([ordered]@{ locale=$tag; direction=$entry.dir; summary=$body })
    }
    Write-Utf8 "$dest\localized-notes.md" (("# $($Release.name)`n`n") + ($notesByLanguage -join "`n"))
    Write-Record "$dest\release.json" ([ordered]@{
        tag_name=$Release.tag; name=$Release.name; body=$Release.body; draft=$true
    })
}
