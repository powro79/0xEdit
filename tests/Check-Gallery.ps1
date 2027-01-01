# Compare fresh off-screen renders with the publication pictures. Never update the sources.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$runner = Join-Path $root 'bin\Release\0xEdit.Tests.exe'
if (!(Test-Path -LiteralPath $runner)) { throw 'Run .\build.ps1 -ValidateLocalization first.' }
$report = Join-Path $root 'bin\Visual\gallery.txt'
[void][IO.Directory]::CreateDirectory((Split-Path -Parent $report))
[IO.File]::WriteAllText($report, 'INCOMPLETE: rendering the example on this desktop.')
& $runner --gallery
if ($LASTEXITCODE -ne 0) { throw 'Gallery rendering failed.' }

$store = Join-Path $root 'store'
$product = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $store 'product.json') | ConvertFrom-Json
$registry = [xml][IO.File]::ReadAllText((Join-Path $root 'localization\locales.xml'))
$rows = foreach ($locale in $registry.locales.locale) {
    $tag = $locale.tag
    $sharing = $product.desktop.samePixelsAs.$tag
    foreach ($scene in $product.desktop.order) {
        $target = $tag
        if ($sharing.'*') { $target = $sharing.'*' }
        elseif ($sharing.$scene) { $target = $sharing.$scene }
        $file = $product.desktop.images.Replace('{tag}', $target).Replace('{scene}', $scene)
        $expected = Join-Path $store $file
        $actual = Join-Path $root "bin\Store\Gallery\$tag\$scene.png"
        $match = (Get-FileHash -LiteralPath $expected).Hash -eq (Get-FileHash -LiteralPath $actual).Hash
        $status = if ($match) { 'PASS' } else { 'REVIEW' }
        "$status  $tag/$scene  $file"
    }
}
$changed = @($rows -match '^REVIEW')
$summary = "$($rows.Count) desktop slots, $($changed.Count) differing PNGs. Reference desktop scaling: 125%."
[IO.File]::WriteAllLines($report, [string[]](@($summary) + $rows))
Write-Host $summary
if ($changed.Count -or $rows.Count -ne 318) {
    throw "Review desktop settings, fonts and changed scenes in $report"
}
