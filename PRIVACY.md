# 0xEdit privacy policy

Draft for the multilingual build, pending legal review. See the [published policy](https://powro79.github.io/privacy-policies/0xedit/) for the existing editions.

This policy covers the Microsoft Store and portable Windows editions of 0xEdit. You can use the editor without an account. 0xEdit has no advertising or built-in analytics and does not send your documents, recent file paths or preferences to the publisher.

## Files and editing

The editor reads the files you select for editing, comparison or analysis. Byte searches, comparisons and hash calculations run on your computer. When you choose **Edit with 0xEdit** in File Explorer, Windows passes the selected file paths to the editor on your computer.

You choose where to save files. The editor can write a temporary file beside the destination during a save. If you work in a network location or a synchronized folder, the file server or sync provider handles the data according to its own settings. Copying data puts it on the Windows clipboard, where other apps, clipboard history or sync may have access.

## Preferences and recent files

0xEdit saves your language preference, color theme and up to 20 recent file paths in your Windows user profile. Paths can contain personal details such as your username. The settings file is readable XML protected by Windows account and file permissions.

- The portable edition uses `%LOCALAPPDATA%\0xEdit\settings.xml`. It can import settings from a previous .NET user profile.
- The Store edition uses `%LOCALAPPDATA%\Packages\<package-family>\LocalState\settings.xml`. It can import the portable settings and recent file list once, then maintains its own copy.

You can review the list under **File → Recent files**. Choose **Clear history** to empty it. To reset preferences, close the editor and delete the relevant settings file. If you use both editions, manage each copy separately. These actions leave your documents in place.

## Other services and contact

Windows and the Microsoft Store handle their own updates and diagnostics under Microsoft's settings and [privacy statement](https://privacy.microsoft.com/privacystatement). Opening a website or email link from **Help → About** uses your browser or mail app.

For privacy questions or requests, contact [info@0xedit.com](mailto:info@0xedit.com). If you contact support, the recipient receives your email address and the information you choose to send. Please leave sensitive document contents out of your message.
