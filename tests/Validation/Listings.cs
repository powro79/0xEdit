using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace ZeroXEdit.Validation
{
    internal static partial class Validation
    {
        private static int listings;
        private static bool draftEmpty;
        private static readonly Dictionary<string, string> originals = new Dictionary<string, string>();
        private static readonly Regex Token = new Regex(@"\{[a-z]+\}");

        private static void Copy(string tag, string field, string text, int limit, string tokens = "")
        {
            string where = "store/locales/" + tag + ".json/" + field;
            Plain(where, text, limit);
            Check(Signature(Token, text) == tokens && !Regex.IsMatch(Token.Replace(text, ""), @"[{}]"),
                  where, "Invalid variables. Expected: " + tokens);
            Check(!Regex.IsMatch(text, @"https?://|www\.|\S+@\S+|\x60{3}|\]\(", RegexOptions.IgnoreCase),
                  where, "Unexpected link, contact address or markup.");
            if (field == "shortDescription" && text.Length >= 270)
                Warnings.Add(where + "  Below the Store limit but over the 269-unit editorial target.");
            if (tag == English) originals.Add(field, text);
            else
            {
                string original;
                if (originals.TryGetValue(field, out original)) Translation(tag, where, field, text, original);
            }
        }

        private static void Listing(string tag, string file)
        {
            XElement obj = ParseJson(Read(file));
            SameSet(file, obj.Elements().Select(Key),
                    "locale site shortDescription description features keywords captions releases privacy".Split(' '));
            Check(Value(obj, "locale") == tag, file, "Locale differs from filename.");
            Copy(tag, "shortDescription", Value(obj, "shortDescription"), 1000);
            string description = Value(obj, "description");
            Copy(tag, "description", description, 10000);
            Check(description.Contains("\n\n"), file, "Use paragraphs in the long description.");
            var site = Field(obj, "site");
            SameSet(file + "/site", site.Elements().Select(Key),
                    "slogan download features news source contact privacy explore free".Split(' '));
            foreach (var e in site.Elements()) Copy(tag, "site." + Key(e), StringItem(e), int.MaxValue);

            string[] features = Items(obj, "features"), keywords = Items(obj, "keywords");
            Check(features.Length == 6 && features.Distinct(StringComparer.OrdinalIgnoreCase).Count() == features.Length,
                  file, "Expected six distinct product features.");
            for (int i = 0; i < features.Length; i++) Copy(tag, "features." + (i + 1), features[i], 200);
            Check(keywords.Length >= 1 && keywords.Length <= 7 && keywords.Distinct(StringComparer.OrdinalIgnoreCase).Count() == keywords.Length
                  && keywords.Sum(s => Regex.Matches(s, @"\S+").Count) <= 21, file, "Expected 1-7 distinct search phrases, at most 21 words.");
            for (int i = 0; i < keywords.Length; i++)
            {
                string where = file + "/keywords." + (i + 1);
                Plain(where, keywords[i], 40);
                Check(!Regex.IsMatch(keywords[i], @"[{}\n]|https?://"), where, "Unexpected variable, break or URL.");
            }
            // Technical search terms may be English. A copied set merits review.
            string terms = string.Join("|", keywords.OrderBy(k => k, StringComparer.Ordinal));
            if (tag == English) originals.Add("keywords", terms);
            else if (tag != "en-GB" && originals.ContainsKey("keywords") && originals["keywords"] == terms)
                Warnings.Add(file + "  Entire keyword set matches English.");
            var captions = Field(obj, "captions");
            SameSet(file + "/captions", captions.Elements().Select(Key), Scenes);
            foreach (var e in captions.Elements()) Copy(tag, "captions." + Key(e), StringItem(e), 200);
            Check(Value(captions, "digest").Contains("SHA-256"), file, "Missing digest algorithm.");
            var releases = Field(obj, "releases");
            SameSet(file + "/releases", releases.Elements().Select(Key), versions);
            // After numbering a release the next draft is dormant in every locale.
            if (tag == English) draftEmpty = current != "unreleased" && Value(releases, "unreleased") == "";
            foreach (var e in releases.Elements())
            {
                if (Key(e) == "unreleased" && draftEmpty)
                    Check(StringItem(e) == "", file, "Draft notes without an English reference.");
                else Copy(tag, "releases." + Key(e), StringItem(e), 1500);
            }
            Check(Value(releases, "1.0.0").Contains("SHA-256") && Value(releases, "1.3.0").Contains("??")
                  && Value(releases, "1.5.0").Contains("Ctrl+Shift+F"), file, "Missing protected release tokens.");

            var privacy = Field(obj, "privacy");
            SameSet(file + "/privacy", privacy.Elements().Select(Key), "scope files preferences control services".Split(' '));
            foreach (var e in privacy.Elements())
            {
                string required = "";
                if (Key(e) == "control") required = "{clear} {recent}";
                if (Key(e) == "services") required = "{about} {support}";
                if (Key(e) == "files" && (new[] { "en-US", "en-GB", "de", "fr", "nl" }.Contains(tag) || e.Value.Contains("{explorer}")))
                    required = "{explorer}";
                Copy(tag, "privacy." + Key(e), StringItem(e), int.MaxValue, required);
            }
            listings++;
        }
    }
}
