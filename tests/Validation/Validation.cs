using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

// Standalone source checks. Run before ResourceWriter so even malformed inputs get a report.
// The second stage exercises the real embedded catalogs in 0xEdit.Tests.exe.
namespace ZeroXEdit.Validation
{
    internal static partial class Validation
    {
        private const string English = "en-US";
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        private static readonly List<string> Errors = new List<string>(), Warnings = new List<string>();
        private static readonly List<string> Coverage = new List<string>();

        private static void Check(bool ok, string where, string message)
        {
            if (!ok) Errors.Add(where + "  " + message);
        }

        private static void Inspect(string file, Action action)
        {
            try { action(); }
            catch (Exception ex) { Errors.Add(file + "  " + ex.GetType().Name + ": " + ex.Message); }
        }

        private static string Read(string path, bool preserveNewlines = false)
        {
            string value = Utf8.GetString(File.ReadAllBytes(path));
            if (value.StartsWith("\uFEFF", StringComparison.Ordinal)) value = value.Substring(1);
            if (value.Contains("\uFFFD") || value.Contains("\0")) throw new InvalidDataException("Invalid Unicode or NUL.");
            return preserveNewlines ? value : value.Replace("\r\n", "\n");
        }

        private static XElement Xml(string path)
        {
            using (var reader = XmlReader.Create(new StringReader(Read(path)),
                       new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }))
            {
                var document = XDocument.Load(reader, LoadOptions.PreserveWhitespace);
                var decl = document.Declaration;
                Check(decl == null || decl.Encoding == null || string.Equals(decl.Encoding, "utf-8",
                      StringComparison.OrdinalIgnoreCase), path, "Expected UTF-8 declaration.");
                return document.Root;
            }
        }

        private static void SameSet(string where, IEnumerable<string> actual, IEnumerable<string> expected)
        {
            var a = actual.ToArray();
            var e = expected.ToArray();
            foreach (var k in a.GroupBy(x => x).Where(g => g.Count() > 1)) Errors.Add(where + "  duplicate " + k.Key);
            foreach (string k in e.Except(a)) Errors.Add(where + "  missing " + k);
            foreach (string k in a.Except(e)) Errors.Add(where + "  unknown or obsolete " + k);
        }

        private static readonly Regex Invalid = new Regex(
            @"[\x00-\x09\x0b-\x1f\x7f-\x9f\u200b\u200f\u202a-\u202e\u2066-\u2069\ufeff\ufffd<>]|\u200e(?!\.NET)|" +
            @"\b(?-i:TODO)\b|^\s*todo\s*[:!]|\b(TBD|FIXME|UNTRANSLATED|TRANSLATE_ME|PLACEHOLDER)\b|\?{3,}|^\s*(?:[-.?!…]+|N/A)\s*$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static void Plain(string where, string text, int limit = int.MaxValue)
        {
            Check(!string.IsNullOrWhiteSpace(text) && text.Trim() == text && Regex.IsMatch(text, @"[\p{L}\d]"),
                  where, "Empty, padded or incomplete text.");
            Check(!Invalid.IsMatch(text), where, "Unfinished translation, markup or unexpected control character.");
            Check(text.Length <= limit, where, "Length " + text.Length + " exceeds " + limit + " UTF-16 units.");
            if (!text.IsNormalized() || Regex.IsMatch(text, @"[ÃÂ][\u0080-\u00bf]|â€|ðŸ"))
                Warnings.Add(where + "  Check Unicode normalization or damaged encoding.");
        }

        private static void Inventory(string directory, string extension)
        {
            Inspect(directory, () => SameSet(directory, Directory.GetFiles(directory, "*" + extension)
                    .Select(Path.GetFileName), Rules.Keys.Select(tag => tag + extension)));
        }

        private static void All()
        {
            SelfTests();
            Inspect("localization/locales.xml", Registry);
            Inventory("localization/strings", ".resx");
            Inventory("docs/help", ".md");
            Inventory("store/locales", ".json");
            Inspect("store/product.json", Product);
            Inspect("store/releases", History);
            Inspect("source scan", Sources);
            foreach (string tag in Rules.Keys.OrderBy(t => t != English).ThenBy(t => t, StringComparer.Ordinal))
            {
                string resx = "localization/strings/" + tag + ".resx", guide = "docs/help/" + tag + ".md";
                string listing = "store/locales/" + tag + ".json";
                int before = Errors.Count;
                Inspect(resx, () => Catalog(tag, resx));
                bool ui = before == Errors.Count;
                int afterUi = Errors.Count;
                Inspect(guide, () => Guide(tag, guide));
                bool help = afterUi == Errors.Count;
                int afterGuide = Errors.Count;
                Inspect(listing, () => Listing(tag, listing));
                bool copy = afterGuide == Errors.Count;
                int afterText = Errors.Count;
                Inspect("desktop/" + tag, () => Gallery(tag));
                string code = StoreCode(tag);
                bool held = code == "Unlisted" || code.StartsWith("Review ", StringComparison.Ordinal);
                Coverage.Add(string.Format("{0,-9} {1,-6} {2,-6} {3,-10} {4,-8} {5,-8} {6}",
                    tag, ui ? "OK" : "FAIL", help ? "OK" : "FAIL", copy ? "OK" : "FAIL",
                    Errors.Count == afterText ? "OK" : "FAIL", held ? "HELD" :
                    (copy && ui && help && Errors.Count == afterText ? "OK" : "FAIL"), code));
            }
            Inspect("store/media", Artwork);
            Inspect("local links", Links);
        }

        private static int Main(string[] args)
        {
            File.WriteAllText(QueueFile, "INCOMPLETE\n", Utf8);
            Inspect("validation", All);
            Inspect("translation review", () => ReviewChanges(args));
            var lines = new List<string> {
                "0xEdit | Localization and publication sources | " + DateTime.UtcNow.ToString("u"),
                "Offline. External URL identity and syntax only. No dashboard or live HTTP checks.",
                "Channel targets: 53 app, guide, website and GitHub summaries. 50 Store codes, 3 held.",
                "Read " + values + " UI values, " + guides + " guides, " + listings + " publication records.",
                "Checked " + slots + " desktop slots, " + pictures.Count + " distinct paths and " + links + " local links.",
                reviewCount < 0 ? "Translation review incomplete. Fix source errors and retry." :
                    "Translation review: " + reviewCount + " pending. See bin/translation-review.tsv.",
                "Blocking source errors: " + Errors.Count + " | Warnings: " + Warnings.Count
            };
            lines.AddRange(Errors.Select(s => "ERROR  " + s));
            lines.AddRange(Warnings.Select(s => "WARN   " + s));
            foreach (var line in lines) Console.WriteLine(line);
            lines.Add("");
            lines.Add("Per-file results. Global errors above block the entire run.");
            lines.Add("Tag       UI     Guide  Site/GH    Media    Store    Expected mapping");
            lines.AddRange(Coverage);
            lines.Add("");
            lines.Add(Errors.Count == 0 ? "PASS   Source checks" : "FAIL   Source checks. Runtime tests skipped.");
            File.WriteAllLines("bin/localization-report.txt", lines, Utf8);
            return Errors.Count != 0 ? 1 : reviewCount == 0 ? 0 : 2;
        }
    }
}
