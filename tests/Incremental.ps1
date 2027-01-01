# Run mutations only on a temporary checkout without .git, user files or network calls.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$work = [IO.Directory]::CreateDirectory((Join-Path $root 'obj')).FullName
$name = 'review-test-' + [guid]::NewGuid().ToString('N')
$fixture = [IO.Directory]::CreateDirectory((Join-Path $work $name)).FullName

function Assert-ReviewTest($ok, $message) {
    if (!$ok) { throw $message }
}
function Get-Queue {
    Import-Csv -LiteralPath 'bin\translation-review.tsv' -Delimiter "`t" -Encoding UTF8
}
function Test-Queue($exitCode) {
    $log = & '.\bin\Release\0xEdit.Validation.exe'
    if ($LASTEXITCODE -ne $exitCode) { throw ($log -join "`n") }
    Get-Queue
}
function Set-FixtureText($path,$text) {
    [IO.File]::WriteAllText((Join-Path $fixture $path),$text,[Text.UTF8Encoding]::new($false))
}
function Get-FixtureText($path) { [IO.File]::ReadAllText((Join-Path $fixture $path)) }

Push-Location $fixture
try {
    foreach ($item in 'README.md','PRIVACY.md','LICENSE','0xEdit.csproj','build.ps1','app.manifest',
                       'assets','docs','localization','src','store','tests') {
        Copy-Item -LiteralPath (Join-Path $root $item) -Destination $fixture -Recurse
    }
    & '.\build.ps1' -ValidateLocalization
    $en='localization\strings\en-US.resx'
    $fr='localization\strings\fr.resx'
    $ledger='localization\reviewed.tsv'
    $source=Get-FixtureText $en
    $target=Get-FixtureText $fr
    $before=Get-FixtureText $ledger
    $headings='store\policy-text.json'
    $market='store\platforms\fil-PH.json'
    $headingsText=Get-FixtureText $headings
    $marketText=Get-FixtureText $market
    Set-FixtureText $headings ($headingsText.Replace('Vos fichiers','Vos fichiers !'))
    Set-FixtureText $market ($marketText.Replace('Ihambing','Ihambing din'))
    $policyChanges=@(Test-Queue 2)
    Assert-ReviewTest ($policyChanges.Count -eq 2 -and
        ($policyChanges | Where-Object Locale -eq 'fr').Key -eq 'listing.privacy.web.files' -and
        ($policyChanges | Where-Object Locale -eq 'tl').Key -eq 'listing.shortDescription') 'Policy headings and Filipino adaptation'
    Set-FixtureText $headings $headingsText
    Set-FixtureText $market $marketText
    $extra='<data name="Fixture.New" xml:space="preserve"><value>New action</value></data>'
    Set-FixtureText $en ($source.Replace('</root>',"$extra</root>"))
    $added=@(Test-Queue 1)
    Assert-ReviewTest ($added.Count -eq 53 -and @($added | Where-Object State -eq missing).Count -eq 52) 'Missing translations'
    Set-FixtureText $en ([regex]::Replace($source,'(?s)<data name="About\.Description".*?</data>',''))
    $deleted=@(Test-Queue 1)
    Assert-ReviewTest ($deleted.Count -eq 53 -and @($deleted | Where-Object State -eq obsolete).Count -eq 52 -and
                       @($deleted | Where-Object State -eq removed).Count -eq 1) 'Deleted source'
    Write-Host 'PASS  Added and removed source keys, missing and obsolete translations'

    Set-FixtureText $en ([regex]::Replace($source,'(<data name="Hex\.Bytes\.one"[^>]*>\s*<value>[^<]+)','$1!'))
    $plural=@(Test-Queue 2)
    Assert-ReviewTest ($plural.Count -eq 53 -and @($plural | Where-Object Key -ne ui.Hex.Bytes).Count -eq 0) 'Plural group'

    $pattern='(<data name="About\.Description"[^>]*>\s*<value>[^<]+)'
    Set-FixtureText $en ([regex]::Replace($source,$pattern,'$1!'))
    $changed=@(Test-Queue 2)
    Assert-ReviewTest (@($changed | Where-Object State -eq stale).Count -eq 52 -and
                       @($changed | Where-Object Affected -ne 'App+Website').Count -eq 0) 'Stale reference'
    Set-FixtureText $fr ([regex]::Replace($target,$pattern,'$1!'))
    $changed=@(Test-Queue 2)
    Assert-ReviewTest (($changed | Where-Object Locale -eq fr).State -eq 'revised') 'Updated target still needs review'
    $refHash=(Get-FileHash $en).Hash
    $frHash=(Get-FileHash $fr).Hash
    foreach ($newline in "`n","`r`n") {
        $originalLedger=$before.Replace("`r`n","`n").Replace("`n",$newline)
        Set-FixtureText $ledger $originalLedger
        try {
            & '.\build.ps1' -ReviewedLocale fr -ReviewedKey 'ui.About.Description'
            throw 'Still pending in the other locales'
        } catch { if ($_.Exception.Message -notlike 'Translation review is still pending*') { throw } }
        $remaining=@(Get-Queue)
        Assert-ReviewTest ($remaining.Count -eq 52 -and 'fr' -notin $remaining.Locale) 'Selective acknowledgement'
        $after=Get-FixtureText $ledger
        $other='(?m)^fr\tui\.About\.Description\t[^\r\n]*'
        Assert-ReviewTest ($originalLedger -cne $after -and ($originalLedger -replace $other,'') -ceq ($after -replace $other,'') -and
                          $refHash -eq (Get-FileHash $en).Hash -and $frHash -eq (Get-FileHash $fr).Hash) 'Unrelated data changed'
    }
    Write-Host 'PASS  Only one selected decision recorded, LF and CRLF preserved, no translation rewritten'

    Set-FixtureText $ledger $before
    Set-FixtureText $en $source
    Set-FixtureText $fr ([regex]::Replace($target,'(<data name="Menu\.File"[^>]*>\s*<value>[^<]+)','$1!'))
    $local=@(Test-Queue 2)
    Assert-ReviewTest ($local.Count -eq 2 -and 'listing.privacy.control' -in $local.Key -and 'ui.Menu.File' -in $local.Key -and
                      @($local | Where-Object Locale -ne fr).Count -eq 0 -and
                      ($local | Where-Object Key -eq listing.privacy.control).Affected -eq 'Privacy+Website') 'Privacy dependency'
    Set-FixtureText $fr $target
    $picture='store\media\desktop\en-US\header.png'
    $bytes=[IO.File]::ReadAllBytes((Join-Path $fixture $picture))
    Copy-Item -LiteralPath 'store\media\desktop\fr\header.png' -Destination $picture -Force
    $media=@(Test-Queue 2)
    Assert-ReviewTest ($media.Count -eq 2 -and ($media.Locale -join ',') -ceq 'en-GB,en-US' -and
                      @($media | Where-Object Key -ne image.header).Count -eq 0) 'Shared images'
    [IO.File]::WriteAllBytes((Join-Path $fixture $picture),$bytes)
    Write-Host 'PASS  Plural group, localized privacy dependencies and shared images'
    $ad='store\locales\en-US.json'
    $original=Get-FixtureText $ad
    $current=(Get-FixtureText 'store\product.json' | ConvertFrom-Json).release
    $releasePattern='("' + [regex]::Escape($current) + '"\s*:\s*"[^"]+)'
    Set-FixtureText $ad ([regex]::Replace($original,$releasePattern,'$1!'))
    $notes=@(Test-Queue 2)
    Assert-ReviewTest ($notes.Count -eq 53 -and @($notes | Where-Object Key -ne "listing.releases.$current").Count -eq 0 -and
                   @($notes | Where-Object Affected -eq 'Store+Website+GitHub').Count -eq 52 -and
                   (($notes | Where-Object Affected -eq 'Website+GitHub').Locale -join ',') -ceq 'my') 'Release targets'
    Write-Host 'PASS  Release notes affect all locales and only eligible Store codes'
    if ($current -ne 'unreleased' -and !($original | ConvertFrom-Json).releases.unreleased) {
        Set-FixtureText $ad ($original.Replace('"unreleased": ""','"unreleased": "New draft"'))
        $draft=@(Test-Queue 1)
        Assert-ReviewTest ($draft.Count -eq 53 -and @($draft | Where-Object State -eq missing).Count -eq 52) 'Incomplete next draft'
        Write-Host 'PASS  Starting the next draft requires a new review in every locale'
    }
    Set-FixtureText $ad ([regex]::Replace($original,'("slogan"\s*:\s*"[^"]+)','$1!'))
    $copy=@(Test-Queue 2)
    Assert-ReviewTest ($copy.Count -eq 53 -and @($copy | Where-Object Affected -ne Website).Count -eq 0) 'Website impact'
    try {
        & '.\store\Prepare.ps1' -Platform Website -Mode Export -Locale fr
        throw 'Stale publication allowed'
    } catch { if ($_.Exception.Message -notlike 'Translation review is still pending*') { throw } }
    Assert-ReviewTest (!(Test-Path 'bin\Publication')) 'Unexpected export'
    Set-FixtureText $ad $original
    Assert-ReviewTest (@(Test-Queue 0).Count -eq 0) 'Reverting inputs should clear the queue'
    Write-Host 'PASS  Menu, privacy, website-only change, export gate and clean reversion'
} finally {
    Pop-Location
    $resolved=(Resolve-Path -LiteralPath $fixture).Path
    if ((Split-Path -Parent $resolved) -eq $work -and (Split-Path -Leaf $resolved) -eq $name -and
        $resolved -eq (Join-Path "$root\obj" $name) -and !((Get-Item -LiteralPath $resolved).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
