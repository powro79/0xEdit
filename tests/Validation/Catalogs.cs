using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace ZeroXEdit.Validation
{
    internal static partial class Validation
    {
        private static int values, guides;
        private static Dictionary<string, string> reference;
        private static string[] englishGuide;
        private static readonly Regex Suffix = new Regex(@"\.(zero|one|two|few|many|other)$");
        private static readonly Regex Argument = new Regex(@"\{\{|\}\}|\{\d+(?:,-?\d+)?(?::[^{}]+)?\}");
        private static readonly Regex Protected = new Regex(
            @"0xEdit|Windows|Microsoft Store|16 MiB|KiB|ASCII|SHA-256|49 44 \?\? 00|AA 55|\?\?|--|Ctrl\+(?:Shift\+)?[A-Z]|(?:Shift\+)?F7|Esc(?![A-Za-z])|\|");

        private static string Signature(Regex pattern, string text)
        {
            return string.Join(" ", pattern.Matches(text).Cast<Match>().Select(m => m.Value).OrderBy(s => s, StringComparer.Ordinal));
        }

        private static void Format(string where, string text, string original)
        {
            Check(!Regex.IsMatch(Argument.Replace(text, ""), @"[{}]") &&
                  Signature(Argument, text) == Signature(Argument, original), where,
                  "Invalid composite format. Expected arguments: " + Signature(Argument, original));
            Check(Signature(Protected, text) == Signature(Protected, original), where,
                  "Changed shortcut, byte sample, unit or technical identifier.");
            Check(!text.Contains("\n") && !text.Contains("|"), where, "Unexpected line break or file-filter separator.");
        }

        private static bool GuideTokens(string value, string source)
        {
            // Some guides repeat ?? when explaining that replacements must be literal.
            string actual = Signature(Protected, value);
            return actual == Signature(Protected, source) || (source.Contains("49 44 ?? 00") &&
                   actual == Signature(Protected, source + " ??"));
        }

        // Reviewed, key-specific cognates and technical loans. English variants share wording.
        private static readonly Dictionary<string, string> Shared = new Dictionary<string, string> {
            {"Theme.Halloween","cs da de es-419 es-ES et fi fr ha hu id it mt nl pl ro sk sv sw tl vi"},
            {"Theme.Sepia","da de es-419 es-ES ha id nl pl ro sv"}, {"Theme.Winter","de nl"},
            {"Theme.Air","fr"}, {"Theme.Water","nl"}, {"Compare.Disk","da hr id sk sl sv tl tr"},
            {"Hex.Bytes","da el es-419 es-ES it nl pt-BR pt-PT sv tl vi"},
            {"Hex.Decimal","da es-419 es-ES pt-BR pt-PT"}, {"Hex.Hexadecimal","da es-419 es-ES pt-BR pt-PT tl"},
            {"Search.Find","da"}, {"Common.Website","de nl tl"}, {"Common.Email","id it mt tl vi"},
            {"Hex.Header","de id it mt nl tl"}, {"Hex.Offset","de id it mt nl tl"},
            {"Inspector.Big","de es-419 es-ES id nl pt-BR pt-PT tl"}, {"Inspector.Little","de es-419 es-ES id nl pt-BR pt-PT tl"},
            {"Menu.Edit","id"}, {"Menu.File","it tl"}, {"Menu.Help","nl"}, {"Clipboard.Title","mt ro tl"},
            {"Hex.Preview","tl"}, {"Hex.View","tl"}, {"site.contact","fr nl ro"}, {"site.source","tl"}
        };

        private static void Translation(string tag, string where, string key, string text, string original)
        {
            if (tag.StartsWith("en-", StringComparison.Ordinal)) return;
            if (!string.Equals(text, original, StringComparison.OrdinalIgnoreCase))
            {
                if (original.Length >= 50 && text.Length < original.Length * 0.15)
                    Warnings.Add(where + "  Unusually short. Check for an incomplete translation.");
                if (original.Length >= 30 && Regex.Split(original, @"(?<=[.!?])\s+")
                    .Any(part => part.Length >= 30 && text.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0))
                    Warnings.Add(where + "  Contains an English sentence. Check for a partially translated paragraph.");
                return;
            }
            string allowed;
            if (Shared.TryGetValue(key, out allowed) && allowed.Split(' ').Contains(tag)) return;
            if (text.Length >= 18 || Regex.Matches(text, @"\p{L}+").Count >= 3)
                Errors.Add(where + "  Untranslated English text.");
            else Warnings.Add(where + "  Identical to English. Check short label or loanword.");
        }

        private static Dictionary<string, string> Strings(XElement root, string file)
        {
            Check(root.Name == "root" && root.Elements().All(x => x.Name == "data" || x.Name == "resheader"),
                  file, "Expected string-only ResX.");
            SameSet(file + "/resheader", root.Elements("resheader").Select(h => (string)h.Attribute("name")),
                new[] { "resmimetype", "version", "reader", "writer" });
            foreach (var header in root.Elements("resheader"))
            {
                string key = (string)header.Attribute("name"), value = (string)header.Element("value") ?? "";
                Check(header.Elements().Count() == 1 && !header.Descendants("value").Elements().Any() &&
                      (key == "version" ? value == "2.0" : key == "resmimetype" ? value == "text/microsoft-resx" :
                       value.StartsWith(key == "reader" ? "System.Resources.ResXResourceReader," :
                                        "System.Resources.ResXResourceWriter,", StringComparison.Ordinal)),
                      file, "Malformed ResX header " + key);
            }
            var data = new Dictionary<string, string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var e in root.Elements("data"))
            {
                string key = (string)e.Attribute("name") ?? "", where = file + "/" + key;
                if (!seen.Add(key)) { Errors.Add(where + "  Duplicate resource key."); continue; }
                Check(Regex.IsMatch(key, @"^[A-Za-z]\w*(\.[A-Za-z]\w*)+$") &&
                      (string)e.Attribute(XNamespace.Xml + "space") == "preserve" && e.Attributes().Count() == 2 &&
                      e.Elements("value").Count() == 1 && e.Elements("comment").Count() <= 1 &&
                      e.Elements().All(x => (x.Name == "value" || x.Name == "comment") && !x.HasElements && !x.HasAttributes),
                      where, "Malformed string resource, unexpected tag or attribute.");
                string value = (string)e.Element("value") ?? "";
                Plain(where, value);
                data.Add(key, value);
            }
            return data;
        }

        private static void Catalog(string tag, string file)
        {
            var data = Strings(Xml(file), file);
            values += data.Count;
            if (tag == English)
            {
                reference = data;
                SameSet(file + " vs application", data.Keys.Select(k => Suffix.Replace(k, "")).Distinct(), used);
                foreach (string key in counted)
                    Check(data.ContainsKey(key + ".other") && !data.ContainsKey(key), file, "Expected count forms for " + key);
            }
            if (reference == null) { Check(false, file, "Reference unavailable."); return; }
            foreach (string key in menuKeys.Values.SelectMany(path => path.Split(' ')))
            {
                string label;
                Check(data.TryGetValue(key, out label) && !Regex.IsMatch(label.Replace("{0}", "0xEdit"), @"[{}]"),
                      file, "Cannot resolve privacy menu token via " + key);
            }
            var forms = Categories(tag);
            var expected = reference.Keys.Where(k => !Suffix.IsMatch(k))
                .Concat(counted.SelectMany(key => forms.Select(form => key + "." + form)));
            SameSet(file, data.Keys, expected);
            foreach (var pair in data)
            {
                string key = pair.Key, stem = Suffix.Replace(key, ""), where = file + "/" + key;
                string original;
                if (!reference.TryGetValue(key == stem ? key : stem + ".other", out original)) continue;
                Format(where, pair.Value, original);
                Check(Regex.IsMatch(Argument.Replace(pair.Value, ""), @"\p{L}"), where, "Missing text around arguments.");
                if (key != stem) Check(pair.Value.Contains("{0:N0}"), where, "Expected formatted count.");
                if (key == "Explorer.EditWith") Check(pair.Value.Contains("{0}"), where, "Expected product placeholder.");
                if (key == "File.All") Check(!pair.Value.Contains("*"), where, "File pattern is appended by the editor.");
                if (key != stem && reference.ContainsKey(key)) original = reference[key];
                Translation(tag, where, stem, pair.Value, original);
            }
        }

        private static void Guide(string tag, string file)
        {
            string[] blocks = Read(file).TrimEnd('\n').Split(new[] { "\n\n" }, StringSplitOptions.None);
            Check(blocks.Length == 8 && blocks[0].StartsWith("# ", StringComparison.Ordinal), file,
                "Expected heading, summary and six paragraphs separated by blank lines.");
            if (tag == English) englishGuide = blocks;
            for (int i = 0; i < blocks.Length; i++)
            {
                string section = file + "/section " + (i + 1), value = blocks[i];
                Plain(section, value);
                Check(!Regex.IsMatch(value, @"[\n{}]|\]\("), section, "Expected a plain-text paragraph.");
                if (englishGuide == null || i >= englishGuide.Length) continue;
                string source = englishGuide[i];
                Translation(tag, section, "guide", value, source);
                Check(GuideTokens(value, source), section,
                      "Check shortcuts, byte samples or technical terms.");
                foreach (string literal in new[] { "Tab", "Insert" })
                    if (source.Contains(literal)) Check(value.Contains(literal), section, "Missing " + literal);
            }
            guides++;
        }
    }
}
