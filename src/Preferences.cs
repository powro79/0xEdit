using EditorIntegration;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace ZeroXEdit
{
    internal static class Preferences
    {
        internal static UserSettingsFile Store = new UserSettingsFile("0xEdit", ReadLegacy);

        private static XElement ReadLegacy()
        {
            string current = null;
            try { current = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.PerUserRoamingAndLocal).FilePath; }
            catch (ConfigurationErrorsException) { } // Other installations may still have readable settings.
            string oldDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ZeroXEdit");
            return ReadLegacy(current, oldDirectory);
        }

        internal static XElement ReadLegacy(string current, string oldDirectory)
        {
            var settings = current == null ? null : ConvertLegacy(UserSettingsFile.ReadXml(current));
            if (settings != null || !Directory.Exists(oldDirectory)) return settings;

            // Moving the old executable gave it a different .NET settings directory.
            var candidates = new DirectoryInfo(oldDirectory).EnumerateDirectories("0xEdit.exe_Url_*")
                .SelectMany(app => app.EnumerateDirectories())
                .Select(version => new FileInfo(Path.Combine(version.FullName, "user.config")))
                .Where(file => file.Exists).OrderByDescending(file => file.LastWriteTimeUtc);
            foreach (var file in candidates)
            {
                settings = ConvertLegacy(UserSettingsFile.ReadXml(file.FullName));
                if (settings != null) return settings;
            }
            return null;
        }

        private static XElement ConvertLegacy(XElement config)
        {
            if (config == null) return null;
            var section = config.Elements("userSettings").Elements("ZeroXEdit.AppearanceSettings").FirstOrDefault();
            if (section == null) return null;
            Func<string, XElement> value = name => section.Elements("setting")
                .Where(s => (string)s.Attribute("name") == name).Elements("value").FirstOrDefault();
            string theme = (string)value("PaletteName");
            if (string.IsNullOrEmpty(theme))
                theme = string.Equals((string)value("Dark"), "true", StringComparison.OrdinalIgnoreCase) ? "Dark" : "Light";
            var recent = value("Recent");
            return new XElement("settings", new XElement("theme", theme), new XElement("recentFiles",
                recent == null ? null : recent.Descendants("string").Select(path => new XElement("file", path.Value))));
        }

        internal static string LoadLanguage()
        {
            var root = Store.Load();
            return root == null ? null : (string)root.Element("uiLanguage");
        }

        internal static void SaveLanguage(UiLocale language)
        {
            Store.Update(settings =>
            {
                var root = settings ?? new XElement("settings");
                root.SetElementValue("uiLanguage", language == null ? null : language.Tag);
                return root;
            });
        }

        internal static string LoadTheme()
        {
            var root = Store.Load();
            return root == null ? "Light" : (string)root.Element("theme") ?? "Light";
        }

        internal static void SaveTheme(string name)
        {
            Store.Update(settings =>
            {
                var root = settings ?? new XElement("settings");
                root.SetElementValue("theme", name);
                return root;
            });
        }

        private static IEnumerable<string> Paths(XElement root)
        {
            if (root == null) return Enumerable.Empty<string>();
            return root.Elements("recentFiles").Elements("file").Select(f => f.Value).Where(p => p.Length != 0)
                .Distinct(StringComparer.OrdinalIgnoreCase).Take(20);
        }

        internal static IEnumerable<string> RecentFiles() { return Paths(Store.Load()); }

        internal static void UpdateRecent(string path)
        {
            Store.Update(settings =>
            {
                var root = settings ?? new XElement("settings");
                var paths = path == null ? Enumerable.Empty<string>() :
                    new[] { path }.Concat(Paths(root)).Distinct(StringComparer.OrdinalIgnoreCase).Take(20);
                var recent = new XElement("recentFiles", paths.Select(p => new XElement("file", p)));
                root.Elements("recentFiles").Remove();
                root.Add(recent);
                return root;
            });
        }
    }
}
