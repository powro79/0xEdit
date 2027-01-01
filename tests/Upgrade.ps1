# Windows PowerShell 5.1. Load only trusted, locally built 0xEdit packages.
# Exercise the shipped profile and document code without registering either package.
param(
    [string]$Previous = "$PSScriptRoot\..\bin\Store\Submission\0xEdit-1.7.0.0-x64-Submission.msix",
    [string]$Candidate = "$PSScriptRoot\..\bin\Store\Submission\0xEdit-1.7.1.0-x64-Submission.msix"
)
$ErrorActionPreference = 'Stop'
if ($PSVersionTable.PSEdition -ne 'Desktop') { throw 'Run this .NET Framework test with powershell.exe.' }
Add-Type -AssemblyName System.IO.Compression.FileSystem, System.Xml.Linq
$root = Split-Path -Parent $PSScriptRoot
$static = [Reflection.BindingFlags]'Static,NonPublic'
$instance = [Reflection.BindingFlags]'Instance,NonPublic'

function Read-TestBuild($path,$version) {
    $package = [IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $path).Path)
    try {
        $reader = [IO.StreamReader]::new($package.GetEntry('AppxManifest.xml').Open())
        try { $xml = [xml]$reader.ReadToEnd() } finally { $reader.Dispose() }
        $app = $xml.Package.Applications.Application
        if ($app.Executable -cne '0xEdit.exe' -or $xml.Package.Identity.Version -cne "$version.0") {
            throw "Unexpected MSIX for $version"
        }
        $stream = $package.GetEntry($app.Executable).Open()
        $buffer = [IO.MemoryStream]::new()
        try { $stream.CopyTo($buffer); $exe = $buffer.ToArray() }
        finally { $stream.Dispose(); $buffer.Dispose() }
    } finally { $package.Dispose() }
    $asm = [Reflection.Assembly]::Load($exe)
    if ($asm.GetName().Name -cne '0xEdit' -or
        $asm.GetCustomAttributes([Reflection.AssemblyInformationalVersionAttribute],$false)[0].InformationalVersion -cne $version) {
        throw "Unexpected executable for $version"
    }
    @{ Package=$xml.Package; Bytes=$exe; Assembly=$asm; Preferences=$asm.GetType('ZeroXEdit.Preferences',$true) }
}

function Set-TestProfile($build,$family) {
    $type = $build.Assembly.GetType('EditorIntegration.UserSettingsFile',$true)
    $ctor = $type.GetConstructors($instance) | Where-Object { $_.GetParameters().Length -eq 4 }
    $empty = [Func[System.Xml.Linq.XElement]]{ return $null }
    $profile = $ctor.Invoke(@('0xEdit',$empty,$work,$family))
    $build.Preferences.GetField('Store',$static).SetValue($null,$profile)
    $file = $type.GetField('FileName',$instance).GetValue($profile)
    if (!$file.StartsWith("$work\",[StringComparison]::OrdinalIgnoreCase)) { throw 'Unexpected profile path' }
    return $file
}

function Assert-Profile($build,$theme,$recent) {
    $prefs=$build.Preferences
    $saved=$prefs.GetMethod('RecentFiles',$static).Invoke($null,$null)
    if ($prefs.GetMethod('LoadTheme',$static).Invoke($null,$null) -cne $theme -or
        ($saved -join '|') -cne ($recent -join '|')) { throw "Theme or history mismatch for $theme" }
}

$old = Read-TestBuild $Previous '1.7.0'
$new = Read-TestBuild $Candidate '1.7.1'
foreach ($field in 'Name','Publisher','ProcessorArchitecture') {
    if ($old.Package.Identity.$field -cne $new.Package.Identity.$field) { throw "Identity changed at $field" }
}
if ($old.Package.Applications.Application.Id -cne $new.Package.Applications.Application.Id) { throw 'Application ID changed' }
$portable=[IO.File]::ReadAllBytes("$root\bin\Release\0xEdit.exe")
if ([Convert]::ToBase64String($portable) -cne [Convert]::ToBase64String($new.Bytes)) { throw 'Portable file differs from MSIX' }
Write-Host 'PASS  1.7.0 to 1.7.1 package identity, versions and portable payload'

$base=[IO.Directory]::CreateDirectory("$root\obj").FullName
$name='upgrade-'+[guid]::NewGuid().ToString('N')
$work=[IO.Directory]::CreateDirectory((Join-Path $base $name)).FullName
try {
    $inputFile=[IO.Path]::Combine($work,("test " + [char]0xE9 + [char]0x6F22 + '.bin'))
    $bytes=[byte[]](0..255)
    $doc=$old.Assembly.GetType('ZeroXEdit.BinaryDocument',$true)
    $sample=$doc.GetMethod('Create',$static).Invoke($null,@('test',$bytes,$false,0))
    try { $doc.GetMethod('Save',$instance).Invoke($sample,@($inputFile)) }
    finally { $sample.Dispose() }

    $family='LocalTest.ZeroXEdit_Upgrade'
    $portableProfile=Set-TestProfile $old $null
    $old.Preferences.GetMethod('SaveTheme',$static).Invoke($null,@('Sepia'))
    $old.Preferences.GetMethod('UpdateRecent',$static).Invoke($null,@($inputFile))
    $packagedProfile=Set-TestProfile $old $family
    Assert-Profile $old 'Sepia' @($inputFile)
    $old.Preferences.GetMethod('SaveTheme',$static).Invoke($null,@('Dark'))
    $second=[IO.Path]::Combine($work,'another.bin')
    $old.Preferences.GetMethod('UpdateRecent',$static).Invoke($null,@($second))

    $locale=$new.Assembly.GetType('EditorIntegration.UiLocale',$true)
    $ui=$new.Assembly.GetType('EditorIntegration.Ui',$true)
    $langs=$locale.GetField('All',$static).GetValue($null)
    if ($langs.Count -ne 53) { throw 'Missing languages' }
    $prefs=$new.Preferences
    foreach ($edition in 'Portable','Packaged') {
        $packaged=$edition -eq 'Packaged'
        if ($packaged) { $id=$family; $expected=$packagedProfile; $theme='Dark'; $recent=@($second,$inputFile) }
        else { $id=$null; $expected=$portableProfile; $theme='Sepia'; $recent=@($inputFile) }
        $file=Set-TestProfile $new $id
        if ($file -cne $expected) { throw 'Profile moved' }
        $before=(Get-FileHash -LiteralPath $file).Hash
        Assert-Profile $new $theme $recent
        if ($null -ne $prefs.GetMethod('LoadLanguage',$static).Invoke($null,$null) -or
            $before -cne (Get-FileHash -LiteralPath $file).Hash) { throw 'First load changed the 1.7.0 profile' }
        foreach ($lang in $langs) {
            $prefs.GetMethod('SaveLanguage',$static).Invoke($null,@($lang))
            $saved=$prefs.GetMethod('LoadLanguage',$static).Invoke($null,$null)
            $ui.GetMethod('Start',$static).Invoke($null,@($saved))
            if ($ui.GetProperty('Language',$static).GetValue($null) -ne $lang) { throw "Failed to reload $saved" }
            Assert-Profile $new $theme $recent
        }
        $prefs.GetMethod('SaveLanguage',$static).Invoke($null,(,$null))
        if ($null -ne $prefs.GetMethod('LoadLanguage',$static).Invoke($null,$null)) { throw 'Language reset failed' }
        Assert-Profile $new $theme $recent
        Write-Host "PASS  $edition profile: automatic language, 53 preferences, reset, theme and recent files"
    }

    $doc=$new.Assembly.GetType('ZeroXEdit.BinaryDocument',$true)
    $sample=$doc.GetMethod('Open',$static).Invoke($null,@($inputFile))
    $copy=[IO.Path]::Combine($work,'roundtrip.bin')
    try {
        $read=$doc.GetMethod('ReadBytes',$instance).Invoke($sample,@([long]0,$bytes.Length))
        if ([Convert]::ToBase64String($read) -cne [Convert]::ToBase64String($bytes)) { throw 'Bytes changed on read' }
        $doc.GetMethod('Save',$instance).Invoke($sample,@($copy))
    } finally { $sample.Dispose() }
    if ((Get-FileHash $copy).Hash -cne (Get-FileHash $inputFile).Hash) { throw 'Saved bytes differ' }
    Write-Host 'PASS  File written by 1.7.0, opened and saved by 1.7.1, all 256 byte values preserved'
} finally {
    $resolved=(Resolve-Path -LiteralPath $work).Path
    if ($resolved -eq (Join-Path "$root\obj" $name) -and (Split-Path -Parent $resolved) -eq $base -and
        !((Get-Item -LiteralPath $resolved).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
