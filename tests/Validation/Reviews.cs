using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Xml.Linq;

namespace ZeroXEdit.Validation
{
    internal static partial class Validation
    {
        private const string Ledger = "localization/reviewed.tsv";
        private const string QueueFile = "bin/translation-review.tsv";
        private const string ReviewHeader = "Locale\tKey\tReferenceSHA256\tLocalSHA256";
        private static int reviewCount = -1;

        private static string Digest(string text)
        {
            using (var hash = SHA256.Create()) return Convert.ToBase64String(hash.ComputeHash(Utf8.GetBytes(text)));
        }

        // Separate sentences and array items unambiguously. Plurals are one decision
        // per logical key. Keyword lists have different lengths across markets.
        private static Dictionary<string, string> ReviewUnits(string tag, XElement locale, XElement product, XElement headings)
        {
            var units = new Dictionary<string, string>(StringComparer.Ordinal);
            var catalog = Xml("localization/strings/" + tag + ".resx").Elements("data");
            foreach (var group in catalog.GroupBy(d => Suffix.Replace((string)d.Attribute("name"), "")))
            {
                var parts = group.OrderBy(d => (string)d.Attribute("name"), StringComparer.Ordinal)
                    .Select(d => d.Attribute("name").Value + "\0" + d.Element("value").Value + "\0" + (string)d.Element("comment"));
                units.Add("ui." + group.Key, string.Join("\0", parts));
            }
            int section = 0;
            foreach (string block in Read("docs/help/" + tag + ".md").TrimEnd('\n').Split(new[] { "\n\n" }, StringSplitOptions.None))
                units.Add("guide." + (++section), block);

            var copy = ParseJson(Read("store/locales/" + tag + ".json"));
            foreach (string key in new[] { "description", "shortDescription" })
                units.Add("listing." + key, Value(copy, key));
            // The Philippine listing uses its own short description alongside Tagalog.
            if (tag == "tl")
            {
                var market = ParseJson(Read("store/platforms/fil-PH.json"));
                SameSet("fil-PH", market.Elements().Select(Key), new[] { "shortDescription" });
                string shortText = Value(market, "shortDescription");
                Plain("fil-PH/shortDescription", shortText, 1000);
                units["listing.shortDescription"] += "\0" + shortText;
            }
            var labels = Field(headings, tag);
            SameSet("policy-text/" + tag, labels.Elements().Select(Key),
                    "date files preferences services hosting".Split(' '));
            foreach (var label in labels.Elements())
            {
                string key = "listing.privacy.web." + Key(label);
                string text = StringItem(label);
                Plain(tag + "/" + key, text);
                units.Add(key, text);
            }
            int feature = 0;
            foreach (string text in Items(copy, "features"))
                units.Add("listing.features." + (++feature), text);
            units.Add("listing.keywords", string.Join("\0", Items(copy, "keywords")));
            foreach (string group in new[] { "captions", "site", "releases", "privacy" })
                foreach (var field in Field(copy, group).Elements())
                {
                    string text = StringItem(field);
                    if (group == "releases" && Key(field) == "unreleased" && text.Length == 0) continue;
                    if (group == "privacy")
                    {
                        foreach (var menu in menuKeys.OrderBy(m => m.Key, StringComparer.Ordinal))
                            if (text.Contains("{" + menu.Key + "}"))
                                foreach (var key in menu.Value.Split(' '))
                                {
                                    string label;
                                    units.TryGetValue("ui." + key, out label);
                                    text += "\0" + label;
                                }
                        if (text.Contains("{support}")) text += "\0" + Value(product, "support");
                    }
                    units.Add("listing." + group + "." + Key(field), text);
                }

            // Context local to this edition. A new picture invalidates its own
            // caption and any declared identical copies, never all 53 catalogs.
            foreach (string scene in Scenes)
            {
                string target, image, caption;
                if (!shares.TryGetValue(tag + "/" + scene, out target)) target = tag;
                imageHashes.TryGetValue("store/media/desktop/" + target + "/" + scene + ".png", out image);
                units.TryGetValue("listing.captions." + scene, out caption);
                units.Add("image." + scene, image + "\0" + caption);
            }
            var order = Field(Field(product, "microsoftStore"), "orderOverrides").Elements().SingleOrDefault(e => Key(e) == tag);
            units.Add("mapping", string.Join("\0", locale.Attributes().OrderBy(a => a.Name.LocalName, StringComparer.Ordinal)
                .Select(a => a.Name + "=" + a.Value)) + "\0" + string.Join("\0",
                    order == null ? Items(Field(product, "desktop"), "order") : order.Elements().Select(StringItem)));
            return units;
        }

        private static string Destinations(string key, string tag)
        {
            string code = StoreCode(tag);
            bool store = code != "Unlisted" && !code.StartsWith("Review ", StringComparison.Ordinal);
            string listing = store ? "Store+Website" : "Website";
            if (key == "mapping") return "App+Website+GitHub+Store mapping";
            if (key.StartsWith("ui.", StringComparison.Ordinal))
            {
                string name = key.Substring(3);
                string usage = name == "Explorer.EditWith" ? "App+Explorer" : "App";
                if (menuKeys.Values.Any(path => path.Split(' ').Contains(name))) usage += "+Privacy+Website";
                if (name == "About.Description") usage += "+Website";
                return usage;
            }
            if (key.StartsWith("guide.", StringComparison.Ordinal)) return "Help+Website" + (key == "guide.2" ? "+MSIX" : "");
            if (key.StartsWith("listing.releases.", StringComparison.Ordinal)) return listing + "+GitHub";
            if (key == "listing.site.privacy" || key.StartsWith("listing.privacy.", StringComparison.Ordinal))
                return "Privacy+Website";
            if (key.StartsWith("listing.site.", StringComparison.Ordinal)) return "Website";
            return listing;
        }

        private static string ReviewState(string before, string source, string local)
        {
            if (source == null) return local == null ? "removed" : "obsolete";
            if (local == null) return "missing";
            if (before == null) return "new";
            if (before == source + "\t" + local) return null;
            var prior = before.Split('\t');
            if (prior[0] == source) return "local-edit";
            return prior[1] == local ? "stale" : "revised";
        }

        private static void ReviewChanges(string[] args)
        {
            var previous = new SortedDictionary<string, string>(StringComparer.Ordinal);
            // A Windows checkout may use CRLF. Recording one review must leave the other rows intact.
            string ledger = Read(Ledger, preserveNewlines: true);
            string newline = ledger.StartsWith(ReviewHeader + "\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
            var lines = ledger.TrimEnd('\r', '\n').Split(new[] { newline }, StringSplitOptions.None);
            if (lines[0] != ReviewHeader) throw new InvalidDataException("Invalid translation ledger header.");
            foreach (string line in lines.Skip(1))
            {
                var fields = line.Split('\t');
                if (fields.Length != 4 || Convert.FromBase64String(fields[2]).Length != 32 ||
                    Convert.FromBase64String(fields[3]).Length != 32)
                    throw new InvalidDataException("Invalid translation ledger entry.");
                previous.Add(fields[0] + "\t" + fields[1], fields[2] + "\t" + fields[3]);
            }
            var current = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
            var product = ParseJson(Read("store/product.json"));
            var headings = ParseJson(Read("store/policy-text.json"));
            SameSet("store/policy-text.json", headings.Elements().Select(Key), Rules.Keys);
            foreach (var locale in Xml("localization/locales.xml").Elements("locale"))
            {
                string tag = (string)locale.Attribute("tag");
                if (Rules.ContainsKey(tag))
                    current.Add(tag, ReviewUnits(tag, locale, product, headings).ToDictionary(p => p.Key, p => Digest(p.Value)));
            }
            var english = current[English];
            var pending = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (string tag in current.Keys)
            {
                var units = current[tag];
                var old = previous.Keys.Where(k => k.StartsWith(tag + "\t", StringComparison.Ordinal))
                    .Select(k => k.Substring(tag.Length + 1));
                foreach (string key in english.Keys.Union(units.Keys).Union(old))
                {
                    string id = tag + "\t" + key, before, source, local;
                    previous.TryGetValue(id, out before);
                    english.TryGetValue(key, out source);
                    units.TryGetValue(key, out local);
                    bool localOnly = key == "mapping" || key.StartsWith("image.", StringComparison.Ordinal);
                    if (localOnly) source = local;
                    string state = ReviewState(before, source, local);
                    if (state == null) continue;
                    if (localOnly && state == "revised") state = "local-edit";
                    else if (tag == English && state == "revised") state = "reference-edit";
                    pending.Add(id, state + "\t" + Destinations(key, tag) + "\t" + source + "\t" + local);
                }
            }
            string header = "Locale\tKey\tState\tAffected\tReferenceSHA256\tLocalSHA256\n";
            Func<string> report = () => header + string.Concat(pending.Select(p => p.Key + "\t" + p.Value + "\n"));
            reviewCount = pending.Count;
            File.WriteAllText(QueueFile, report(), Utf8);
            if (args.Length == 0 || Errors.Count != 0) return;
            if (args.Length != 4 || args[0] != "--review" ||
                BitConverter.ToString(Convert.FromBase64String(Digest(report()))).Replace("-", "") != args[3])
                throw new InvalidDataException("Unexpected arguments or review queue changed while testing.");
            var tags = args[1].Split(',');
            var keys = args[2].Split(',');
            foreach (string tag in tags)
                if (!current.ContainsKey(tag)) throw new InvalidDataException("Unknown locale " + tag);
            foreach (string key in keys)
                if (!tags.Any(tag => pending.ContainsKey(tag + "\t" + key)))
                    throw new InvalidDataException("No pending review in this selection for " + key);

            foreach (string tag in tags)
                foreach (string key in keys)
                {
                    string id = tag + "\t" + key, row;
                    if (!pending.TryGetValue(id, out row)) continue;
                    var columns = row.Split('\t');
                    if (columns[0] == "removed") previous.Remove(id);
                    else if (columns[0] == "missing" || columns[0] == "obsolete")
                        throw new InvalidDataException("Resolve first: " + id);
                    else previous[id] = columns[2] + "\t" + columns[3];
                    pending.Remove(id);
                }
            // Replace only the review ledger. No translation or publication input is written.
            string temp = Ledger + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temp, ReviewHeader + newline +
                    string.Concat(previous.Select(p => p.Key + "\t" + p.Value + newline)), Utf8);
                File.Replace(temp, Ledger, null);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
            Console.WriteLine("Recorded {0} reviewed items.", reviewCount - pending.Count);
            reviewCount = pending.Count;
            File.WriteAllText(QueueFile, report(), Utf8);
        }
    }
}
