using EditorIntegration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace ZeroXEdit.Validation
{
    internal static partial class Validation
    {
        // Independent expectations for the supported languages and CLDR 49 integer forms.
        private static readonly Dictionary<string, string> Rules = Groups(
            "arabic ar", "croatian hr", "czech cs sk", "eastSlavic ru uk", "irish ga", "latvian lv",
            "lithuanian lt", "maltese mt", "polish pl", "romanian ro", "slovenian sl", "tagalog tl",
            "one bg da de el en-GB en-US et fi ha hu mr nl sv sw ta te tr ur uz-Cyrl uz-Latn",
            "oneMillion es-419 es-ES it pt-PT", "other id ja ko my th zh-Hans zh-Hant",
            "zeroOne bn fa hi pa-Arab pa-Guru vi", "zeroOneMillion fr pt-BR");
        private static readonly Dictionary<string, string> Scripts = Groups(
            "Arab ar fa pa-Arab ur", "Beng bn", "Cyrl bg ru uk uz-Cyrl", "Deva hi mr", "Grek el",
            "Guru pa-Guru", "Hans zh-Hans", "Hant zh-Hant", "Jpan ja", "Kore ko", "Mymr my",
            "Taml ta", "Telu te", "Thai th");

        private static Dictionary<string, string> Groups(params string[] rows)
        {
            var result = new Dictionary<string, string>();
            foreach (string row in rows)
            {
                string[] cells = row.Split(' ');
                foreach (string tag in cells.Skip(1)) result.Add(tag, cells[0]);
            }
            return result;
        }

        private static string StoreCode(string tag)
        {
            switch (tag)
            {
                case "my": return "Unlisted";
                case "pa-Guru": return "pa-IN";
                case "tl": return "fil-PH";
                case "fr": return "fr-FR";
                case "nl": return "nl-NL";
                case "de": return "de-DE";
                default: return tag;
            }
        }

        private static void Registry()
        {
            const string file = "localization/locales.xml";
            var root = Xml(file);
            Check(root.Name == "locales" && (string)root.Attribute("reference") == English &&
                  (string)root.Attribute("cldr") == "49", file, "Expected locales, reference en-US and CLDR 49.");
            SameSet(file, root.Elements().Select(l => (string)l.Attribute("tag")), Rules.Keys);
            var aliases = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var names = new HashSet<string>();
            var codes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var e in root.Elements())
            {
                string tag = (string)e.Attribute("tag") ?? "", where = file + "/" + tag;
                if (!Rules.ContainsKey(tag)) continue;
                string name = (string)e.Attribute("name") ?? "", script;
                if (!Scripts.TryGetValue(tag, out script)) script = "Latn";
                Plain(where, name);
                Check(names.Add(name), where, "Duplicate native name.");
                Check(e.Name == "locale" && !e.HasElements && (string)e.Attribute("script") == script &&
                      (string)e.Attribute("dir") == (script == "Arab" ? "rtl" : null), where, "Invalid script or direction.");
                Check((string)e.Attribute("plural") == Rules[tag], where, "Expected plural rule " + Rules[tag]);
                foreach (var a in e.Attributes())
                    Check("tag name script plural dir aliases listing store candidate".Split(' ').Contains(a.Name.ToString()),
                          where, "Unknown attribute " + a.Name);
                foreach (string alias in (tag + " " + (string)e.Attribute("aliases")).Split(new[] {' '}, StringSplitOptions.RemoveEmptyEntries))
                    Check(aliases.Add(alias) && (alias == "fil" && tag == "tl" || alias.Split('-')[0] == tag.Split('-')[0]) &&
                          Regex.IsMatch(alias, @"^[a-z]{2,3}(?:-([A-Z]{2,3}|\d{3}|[A-Z][a-z]{3}))?$"), where, "Invalid or duplicate alias " + alias);
                string expected = StoreCode(tag), status = (string)e.Attribute("store");
                string candidate = (string)e.Attribute("candidate"), code = (string)e.Attribute("listing");
                if (expected.Contains(" "))
                {
                    Check(status == "review" && candidate == expected.Split(' ')[1] && code == null,
                          where, "Keep candidate on hold: " + expected);
                    Warnings.Add(where + "  Store mapping pending: " + expected + ". Excluded from Store.");
                }
                else if (expected == "Unlisted")
                {
                    Check(status == "unlisted" && candidate == null && code == null, where, "No approved listing code.");
                    Warnings.Add(where + "  No documented Store code. Excluded from Store.");
                }
                else Check(status == null && candidate == null && (code ?? tag) == expected &&
                           codes.Add(expected), where, "Expected unique Store code " + expected);
            }
            Check(codes.Count == 52, file, "Expected 52 distinct Store codes.");
        }

        private static string[] Categories(string tag)
        {
            // Cover two full modulo-100 cycles plus the million rule and the largest file offset.
            return Enumerable.Range(0, 201).Select(n => (long)n).Concat(new[] { 1000000L, long.MaxValue })
                .Select(n => Cardinals.Category(Rules[tag], n)).Distinct().ToArray();
        }
    }
}
