# 0xEdit for the Microsoft Store

There are two release outputs. For GitHub, run `.\build.ps1` and distribute just `bin\Release\0xEdit.exe`. The Store package contains that executable, the native Explorer command and Windows assets. Windows installs the package per user and owns the [Explorer registration](https://learn.microsoft.com/en-us/windows/apps/desktop/modernize/integrate-packaged-app-with-file-explorer).

## Build a local test package

Use 64-bit PowerShell from the repository root. Start with the [desktop build prerequisites](../README.md#build-and-test) and install Visual Studio's Desktop development with C++ workload, x64 MSVC tools, and a Windows SDK with MakePri and MakeAppx. The default target is x64 Windows 10 version 2004 or later. The modern menu requires Windows 11.

```powershell
.\store\Build.ps1 -LocalTest -Test
```

This runs the core tests and compiles the Explorer handler. An isolated test host creates real Shell selections and checks the title, icon and arguments received by a stand-in editor. The SDK builds and validates the unsigned MSIX in `bin\Store\LocalTest`. This command leaves the installed apps, registry and certificate store alone.

## Check migration from 1.7.0 to 1.7.1

Keep the original 1.7.0 x64 submission package. Build the [1.7.1 submission package](#build-for-partner-center) locally and run the [upgrade test](../tests/Upgrade.ps1) before another compilation replaces the matching portable executable.

```powershell
powershell.exe -NoProfile -File .\tests\Upgrade.ps1
```

The test uses Windows PowerShell 5.1 and loads both editors from the trusted local MSIX files in `bin\Store\Submission`. It checks package identity, compares the new executable with the portable file, and runs both versions against temporary portable and packaged profiles. It verifies the theme, file history, automatic language selection, all 53 preferences and a binary file round trip. It leaves registered packages and real user profiles untouched. Windows installation and updating still need a separate deployment test.

## Check the installed experience

Use a Windows 11 x64 test account or VM with Developer Mode enabled. In a Visual Studio Developer PowerShell where `MakeAppx.exe` is on PATH, unpack the local test MSIX into a fresh folder and [register the unpacked manifest](https://learn.microsoft.com/en-us/powershell/module/appx/add-appxpackage?view=windows-11#-register). Keep the folder in place while registered.

```powershell
$version = (Get-Item '.\bin\Release\0xEdit.exe').VersionInfo.FileVersion
$msix = ".\bin\Store\LocalTest\0xEdit-$version-x64-LocalTest.msix"
$layout = Join-Path $env:LOCALAPPDATA ("0xEdit-test-" + [guid]::NewGuid())
MakeAppx.exe unpack /p $msix /d $layout
if ($LASTEXITCODE) { throw 'MSIX unpack failed.' }
Add-AppxPackage -Register (Join-Path $layout 'AppxManifest.xml')
```

1. Launch 0xEdit from Start. Check **Help → About** and confirm the portable registry controls are absent from **File**. Use **File → Open example**, edit a byte and save a copy.
2. In Explorer, right-click one file, then several files including names with spaces and non-ASCII characters. Choose **Edit with 0xEdit** in the main menu. Check that the selected files open once each, including when 0xEdit is already running. If the menu is cached, sign out and back in.
3. With the portable edition running too, confirm the modern command opens files in the packaged edition. Check that first launch imports existing portable preferences and subsequent changes stay separate.
4. Close the test app. Unregister it with the command below and check that only its packaged command disappears. You can now delete the test layout. Remove the test package before installing the Store version because both use the same Explorer class ID.

```powershell
Get-AppxPackage -Name 'LocalTest.ZeroXEdit' | Remove-AppxPackage
```

## Prepare the privacy policy

Check the [current public notice](https://powro79.github.io/privacy-policies/0xedit/) while signed out. Keep the existing URL until the [policy draft](../PRIVACY.md) and [localized notices](Listing.md#privacy-and-licensing) have received legal and publication approval. [Microsoft Store policy 10.5](https://learn.microsoft.com/en-us/windows/apps/publish/store-policies#105-personal-information) requires a policy for desktop apps.

## Build for Partner Center

[AppxManifest.xml](AppxManifest.xml) contains the reserved identity `36682AndrePowroznik.0xEdit` for Andre Powroznik. Run this command from the repository root to build the submission package locally.

```powershell
.\store\Build.ps1 -Submission -Test
```

For a different product or publisher, replace `-Submission` with all three arguments below using **Product identity** in [Partner Center](https://partner.microsoft.com/dashboard).

| Script argument | Product identity field |
| --- | --- |
| `-IdentityName` | `Package/Identity/Name` |
| `-Publisher` | `Package/Identity/Publisher`, including `CN=` |
| `-PublisherDisplayName` | `Package/Properties/PublisherDisplayName` |

```powershell
.\store\Build.ps1 -IdentityName '<package name>' -Publisher 'CN=<publisher ID>' -PublisherDisplayName '<publisher display name>' -Test
```

If the reserved name differs from **0xEdit**, also pass `-DisplayName '<reserved name>'`. The script sets the version from the executable's four-part file version. Increase it for each Store update and keep the last component zero. The same build can target ARM64 with `-Architecture arm64` and the ARM64 MSVC tools. Omit `-Test` when cross-compiling and test on ARM64 before distributing it.

Follow the [review and authorization procedure](Publication.md) before changing any online listing. Only after explicit authorization, upload the matching `*-Submission.msix` from `bin\Store\Submission`. Keep `LocalTest` for development only. Microsoft signs the Store package. A separate setup executable and a paid signing certificate are unnecessary for this channel.

Use the [publication sources and certification notes](Listing.md) and [locale index](Languages.md). The editor and Explorer retain all 53 translations. Local packages declare 53 languages. Store packages declare 52, with regional codes for German, French, Dutch, Gurmukhi Punjabi and Filipino. Only Burmese has no listing. Review pricing, markets, age ratings, support and privacy disclosures in Partner Center. Run the Windows App Certification Kit against the installed build and review [Microsoft's readiness checklist](https://learn.microsoft.com/en-us/windows/apps/publish/store-readiness-checklist) before submitting.
