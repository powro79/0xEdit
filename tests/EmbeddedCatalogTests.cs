using EditorIntegration;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Resources;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace ZeroXEdit
{
    internal static partial class Tests
    {
        private static void EmbeddedCatalogs()
        {
            // Read the portable PE without running the editor. Compare lookups with the raw
            // values, so a silently missing translation cannot pass via English fallback.
            var app = Assembly.LoadFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "0xEdit.exe"));
            const string fallback = "localization/en-US.resources";
            var english = new LocalizedText(UiLocale.Reference, app.GetManifestResourceStream);
            using (var stream = app.GetManifestResourceStream("localization/locales.xml"))
            {
                foreach (var e in XElement.Load(stream).Elements("locale"))
                {
                    foreach (string alias in ((string)e.Attribute("aliases") ?? "").Split(new[] {' '}, StringSplitOptions.RemoveEmptyEntries))
                        Check(UiLocale.Resolve(null, alias).Tag == (string)e.Attribute("tag"), "Windows alias " + alias);
                }
            }

            var numbers = Enumerable.Range(0, 201).Select(n => (long)n).Concat(new[] {1000000L, long.MaxValue}).ToArray();
            var suffix = new Regex(@"\.(zero|one|two|few|many|other)$");
            foreach (var locale in UiLocale.All)
            {
                string tag = locale.Tag;
                var text = new LocalizedText(locale, app.GetManifestResourceStream);
                var missing = new LocalizedText(locale, path => path == fallback ? app.GetManifestResourceStream(path) : null);
                Check(missing["Menu.File"] == english["Menu.File"], tag + " missing catalog");
                var samples = numbers.GroupBy(n => Cardinals.Category(locale.PluralRule, n))
                                     .ToDictionary(g => g.Key, g => g.First());
                using (var reader = new ResourceReader(app.GetManifestResourceStream("localization/" + tag + ".resources")))
                {
                    var entries = reader.GetEnumerator();
                    while (entries.MoveNext())
                    {
                        string key = (string)entries.Key, value = (string)entries.Value;
                        string message = tag + "/" + key;
                        var form = suffix.Match(key);
                        if (!form.Success)
                        {
                            Check(text[key] == value, message);
                            if (value.Contains("{"))
                                Check(text.Format(key, 1, 2, 3) == string.Format(CultureInfo.CurrentCulture, value, 1, 2, 3), message);
                            continue;
                        }
                        string stem = key.Substring(0, form.Index);
                        long n = samples[form.Groups[1].Value];
                        Check(text.Count(stem, n) == string.Format(CultureInfo.CurrentCulture, value, n), message);
                        Check(missing.Count(stem, n) == english.Count(stem, n), message + " fallback");
                    }
                }
                using (var reader = new StreamReader(app.GetManifestResourceStream("help/" + tag + ".md")))
                    Check(reader.ReadLine() == "# " + new UserGuide(locale).Title, tag + " embedded guide");
            }

            // CLDR 49 changed Vietnamese. Lock down zero as well as one and the first exception.
            Check(Cardinals.Category(UiLocale.Resolve("vi").PluralRule, 0) == "one" &&
                  Cardinals.Category(UiLocale.Resolve("vi").PluralRule, 1) == "one" &&
                  Cardinals.Category(UiLocale.Resolve("vi").PluralRule, 2) == "other", "Vietnamese cardinal rule");
        }
    }
}
