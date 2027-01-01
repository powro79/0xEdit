param(
    [switch]$Test,
    [switch]$ValidateLocalization,
    [string[]]$ReviewedLocale,
    [string[]]$ReviewedKey
)
$ErrorActionPreference = 'Stop'
$recordReview = $PSBoundParameters.ContainsKey('ReviewedLocale') -or $PSBoundParameters.ContainsKey('ReviewedKey')
if ($recordReview) {
    if (!$ReviewedLocale -or !$ReviewedKey) { throw 'Specify both ReviewedLocale and ReviewedKey after a separate language review.' }
    $ValidateLocalization = $true
}
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (-not (Test-Path -LiteralPath $framework)) {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
}
$compiler = Join-Path $framework 'csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) { throw 'Install .NET Framework 4.8 and run this script on Windows.' }

Push-Location $PSScriptRoot
$runtimePending = $false
try {
    $output = Join-Path $PSScriptRoot 'bin\Release'
    [void][IO.Directory]::CreateDirectory($output)
    if ($Test -or $ValidateLocalization) {
        $report = Join-Path $PSScriptRoot 'bin\localization-report.txt'
        $validator = Join-Path $output '0xEdit.Validation.exe'
        Write-Host "Localization report: $report"
        [IO.File]::WriteAllText($report, "INCOMPLETE  Building the offline validator.$([Environment]::NewLine)")
        $checks = @('/nologo', '/optimize+', '/warn:4', '/warnaserror+', '/codepage:65001', '/target:exe',
            '/r:System.Drawing.dll', '/r:System.Xml.Linq.dll', '/r:System.Runtime.Serialization.dll',
            'src\Cardinals.cs', 'src\Palette.cs', 'tests\Validation\*.cs')
        & $compiler "/out:$validator" @checks
        if ($LASTEXITCODE -ne 0) { throw 'Validation tool build failed.' }
        & $validator
        if ($LASTEXITCODE -notin 0,2) { throw "Localization checks failed. See $report" }
        $pending = $LASTEXITCODE -eq 2
        $queue = Join-Path $output '..\translation-review.tsv'
        if ($recordReview) { $queueHash = (Get-FileHash -LiteralPath $queue).Hash }
        $runtimePending = $true
    }
    $sources = @(Get-ChildItem -LiteralPath 'src' -Filter '*.cs' | Sort-Object Name | ForEach-Object FullName)
    $options = @('/nologo', '/optimize+', '/warn:4', '/warnaserror+', '/codepage:65001', '/platform:anycpu',
        '/r:System.dll', '/r:System.Core.dll', '/r:System.Configuration.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll', '/r:System.Xml.dll', '/r:System.Xml.Linq.dll',
        '/win32manifest:app.manifest', '/win32icon:assets\0xEdit.ico', '/resource:assets\aurora.png,ZeroXEdit.aurora.png',
        '/resource:LICENSE,ZeroXEdit.LICENSE', '/resource:localization\locales.xml,localization/locales.xml')
    foreach ($guide in Get-ChildItem -LiteralPath 'docs\help' -Filter '*.md' -File | Sort-Object Name) {
        $options += "/resource:$($guide.FullName),help/$($guide.Name)"
    }
    # Keep the standalone Framework compiler path usable without MSBuild or the Windows SDK.
    # Only plain string values are supported in the editor's .resx files.
    $resources = [IO.Directory]::CreateDirectory((Join-Path $PSScriptRoot 'obj\Localization')).FullName
    foreach ($file in Get-ChildItem -LiteralPath 'localization\strings' -Filter '*.resx' -File | Sort-Object Name) {
        $name = $file.BaseName + '.resources'
        $path = Join-Path $resources $name
        $xml = [Xml.XmlDocument]::new()
        $xml.PreserveWhitespace = $true
        $xml.XmlResolver = $null
        $xml.Load($file.FullName)
        $writer = [Resources.ResourceWriter]::new($path)
        try {
            foreach ($entry in $xml.SelectNodes('/root/data')) {
                if ($entry.HasAttribute('type') -or $entry.HasAttribute('mimetype') -or !$entry.SelectSingleNode('value')) {
                    throw "Expected a string in $($file.Name) at $($entry.GetAttribute('name'))."
                }
                $writer.AddResource($entry.GetAttribute('name'), $entry.SelectSingleNode('value').InnerText)
            }
        } finally { $writer.Dispose() }
        $options += "/resource:$path,localization/$name"
    }
    $app = Join-Path $output '0xEdit.exe'
    & $compiler @options '/target:winexe' "/out:$app" @sources
    if ($LASTEXITCODE -ne 0) { throw 'Application build failed.' }
    Write-Host "Built $app"
    if ($Test -or $ValidateLocalization) {
        $runner = Join-Path $output '0xEdit.Tests.exe'
        & $compiler @options '/target:exe' '/main:ZeroXEdit.Tests' "/out:$runner" @sources 'tests\*.cs' 'store\media\Captures.cs'
        if ($LASTEXITCODE -ne 0) { throw 'Test build failed.' }
        if ($Test) { & $runner } else { & $runner --localization }
        if ($LASTEXITCODE -ne 0) { throw 'Tests failed.' }
        if ($recordReview) {
            & $validator --review ($ReviewedLocale -join ',') ($ReviewedKey -join ',') $queueHash
            if ($LASTEXITCODE -notin 0,2) { throw "Cannot record review. See $report" }
            $pending = $LASTEXITCODE -eq 2
        }
        [IO.File]::AppendAllText($report, "PASS   Embedded resources, plural selection and fallback.$([Environment]::NewLine)")
        $runtimePending = $false
        if ($pending) { throw 'Translation review is still pending. See bin\translation-review.tsv.' }
    }
} catch {
    if ($runtimePending) {
        [IO.File]::AppendAllText($report, "ERROR  Build or tests failed. $($_.Exception.Message)$([Environment]::NewLine)")
    }
    throw
} finally { Pop-Location }
