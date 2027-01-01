using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace ZeroXEdit.Validation
{
    internal static partial class Validation
    {
        private const string Repo = "https://github.com/powro79/0xEdit";
        private const string Policy = "https://powro79.github.io/privacy-policies/0xedit/";
        private static readonly string[] Scenes = "header compare fill search digest dark".Split(' ');
        private static readonly HashSet<string> versions = new HashSet<string> { "unreleased" };
        private static string current;
        private static readonly Dictionary<string, string> shares = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> menuKeys = new Dictionary<string, string> {
            { "explorer", "Explorer.EditWith" }, { "recent", "Menu.File File.Recent" },
            { "clear", "File.ClearHistory" }, { "about", "Menu.Help Common.About" }
        };

        private static void Url(XElement obj, string field, string expected)
        {
            string value = Value(obj, field);
            Check(Uri.IsWellFormedUriString(value, UriKind.Absolute) && value == expected,
                  Key(obj) + "/" + field, "Expected HTTPS destination " + expected);
        }

        private static void Product()
        {
            var p = ParseJson(Read("store/product.json"));
            Expect(p, "name", "0xEdit");
            Expect(p, "support", "info@0xedit.com");
            Expect(p, "registry", "../localization/locales.xml");
            Expect(p, "locales", "locales/{tag}.json");
            Expect(p, "guide", "../docs/help/{tag}.md");
            Expect(p, "resources", "../localization/strings/{tag}.resx");
            Expect(p, "subtitle", "About.Description");
            Expect(p, "license", "../LICENSE");
            Expect(p, "fallback", English);
            Check(Read("LICENSE").Length > 0, "license", "Missing license text.");
            current = Value(p, "release");
            Check(current == "unreleased" || Regex.IsMatch(current, @"^\d+\.\d+\.\d+$"), "release", "Invalid version.");
            versions.Add(current);

            var ms = Field(p, "microsoftStore");
            Expect(ms, "productId", "9N6KD8P8LC35");
            Url(ms, "url", "https://apps.microsoft.com/detail/9n6kd8p8lc35");
            Expect(ms, "tile", "media/icon.png");
            Expect(ms, "delivery", "MSIX");
            Expect(ms, "device", "Windows.Desktop");
            Expect(ms, "architecture", "x64");
            Plain("category", Value(ms, "category"));
            Expect(Field(ms, "language"), "overrideAttribute", "listing");
            Expect(Field(ms, "language"), "defaultAttribute", "tag");
            SameSet("excluded codes", Items(ms, "excludeStoreStatus"), new[] { "review", "unlisted" });
            Expect(Field(ms, "history"), "snapshot", "releases/store-1.5.0.json");
            var fields = Field(ms, "fields");
            Fields(fields, "Title Description ShortDescription Feature{n} SearchTerm{n} ReleaseNotes DesktopScreenshot{n} DesktopScreenshotCaption{n}");
            Expect(fields, "Title", "name");
            Expect(fields, "Description", "description");
            Expect(fields, "ShortDescription", "shortDescription");
            Expect(fields, "Feature{n}", "features");
            Expect(fields, "SearchTerm{n}", "keywords");
            Expect(fields, "ReleaseNotes", "releases[version]");
            Expect(fields, "DesktopScreenshot{n}", "desktop.images[scene]");
            Expect(fields, "DesktopScreenshotCaption{n}", "captions[scene]");

            var site = Field(p, "website");
            Url(site, "url", "https://www.0xedit.com/");
            Expect(site, "language", "tag");
            Expect(site, "navigation", "site");
            SameSet("website content", Items(site, "content"),
                    "name subtitle shortDescription description features captions releases guide support privacy".Split(' '));
            Expect(Field(site, "support"), "guide", "guide");
            Expect(Field(site, "support"), "label", "site.contact");
            Expect(Field(site, "support"), "email", "support");
            Expect(Field(site, "artwork"), "poster", "media/poster.png");
            Expect(Field(site, "artwork"), "square", "media/square.png");
            var gh = Field(p, "github");
            Url(gh, "url", Repo);
            Url(gh, "releases", Repo + "/releases");
            Expect(gh, "originals", "releases/github.json");
            Expect(gh, "tag", "v{version}");
            Expect(gh, "asset", "0xEdit.exe");
            Expect(gh, "body", "releases[version]");

            var policy = Field(p, "privacy");
            Url(policy, "publicUrl", Policy);
            Url(policy, "microsoft", "https://privacy.microsoft.com/privacystatement");
            Expect(policy, "anchorFallback", "en");
            var anchors = Field(policy, "anchors");
            SameSet("Privacy anchors", anchors.Elements().Select(Key), Rules.Keys);
            foreach (var a in anchors.Elements()) Expect(anchors, Key(a), Key(a));
            Expect(Field(policy, "productTokens"), "support", "support");
            var menu = Field(policy, "menuTokens");
            SameSet("menu tokens", menu.Elements().Select(Key), menuKeys.Keys);
            foreach (var entry in menuKeys)
                Check(string.Join(" ", Items(menu, entry.Key)) == entry.Value, entry.Key, "Privacy menu path mismatch.");
            Check(string.Join(" ", Items(policy, "blocks")) == "scope files preferences editions control services microsoft",
                "privacy", "Invalid policy block order.");
            Check(Read("PRIVACY.md").Contains("](" + Policy + ")"), "PRIVACY.md", "Missing public privacy link.");
            string about = Read("src/Dialogs.cs");
            Check(about.Contains(Value(p, "support")) && about.Contains(Value(site, "url").TrimEnd('/')),
                  "About", "Support or site differs from product.");

            var manifest = Xml("store/AppxManifest.xml");
            Func<string, XElement> element = key => manifest.Descendants().Single(e => e.Name.LocalName == key);
            Check(element("DisplayName").Value == Value(p, "name") && element("PublisherDisplayName").Value == Value(p, "publisher") &&
                  (string)element("Identity").Attribute("ProcessorArchitecture") == Value(ms, "architecture") &&
                  (string)element("TargetDeviceFamily").Attribute("MinVersion") == Value(ms, "minimumOS") &&
                  (string)element("Resource").Attribute("Language") == English &&
                  (string)element("Application").Attribute("Executable") == Value(gh, "asset"),
                  "store/AppxManifest.xml", "Product and manifest disagree.");
            var desktop = Field(p, "desktop");
            Expect(desktop, "format", "PNG");
            Expect(desktop, "images", "media/desktop/{tag}/{scene}.png");
            Check(Field(desktop, "width", "number").Value == "1550" && Field(desktop, "height", "number").Value == "1000",
                  "desktop", "Expected 1550 x 1000.");
            SameSet("desktop order", Items(desktop, "order"), Scenes);
            var order = Field(ms, "orderOverrides");
            foreach (var item in order.Elements())
            {
                Check(Rules.ContainsKey(Key(item)), "orderOverrides", "Unknown locale " + Key(item));
                SameSet(Key(item) + " screenshot order", Items(order, Key(item)), Scenes);
            }
            Check(string.Join(" ", Items(order, English)) == "header compare fill search dark digest",
                  "en-US", "Preserve the historical screenshot order.");
            foreach (var group in Field(desktop, "samePixelsAs").Elements())
            {
                string tag = Key(group);
                Check(Rules.ContainsKey(tag) && group.HasElements, "samePixelsAs", "Unknown or empty group " + tag);
                foreach (var e in group.Elements())
                {
                    string target = StringItem(e);
                    if (!Rules.ContainsKey(target) || target == tag || target.Split('-')[0] != tag.Split('-')[0] ||
                        (Key(e) != "*" && !Scenes.Contains(Key(e))))
                    {
                        Errors.Add("Invalid screenshot mapping " + tag + "/" + Key(e));
                        continue;
                    }
                    foreach (string scene in Scenes.Where(s => Key(e) == "*" || Key(e) == s))
                        shares.Add(tag + "/" + scene, target);
                }
            }
        }

        private static void History()
        {
            var archive = ParseJson(Read("store/releases/github.json"));
            var tags = new HashSet<string>();
            foreach (var row in archive.Elements())
            {
                string tag = Value(row, "tag");
                Check(Regex.IsMatch(tag, @"^v\d+\.\d+\.\d+$") && tags.Add(tag), "GitHub", "Invalid or duplicate tag " + tag);
                Expect(row, "asset", "0xEdit.exe");
                Url(row, "url", Repo + "/releases/tag/" + tag);
                Check(!string.IsNullOrWhiteSpace(Value(row, "body")) && Value(row, "name").Contains(tag.Substring(1)),
                      tag, "Missing release notes or wrong version.");
                versions.Add(tag.Substring(1));
            }
            for (int i = 0; i <= 6; i++)
                Check(tags.Contains("v1." + i + ".0"), "GitHub", "Missing historical release 1." + i + ".0");
            string program = Read("src/Program.cs");
            string build = Regex.Match(program, "AssemblyInformationalVersion\\(\"([^\"]+)\"").Groups[1].Value;
            Check(versions.Contains(build), "src/Program.cs", "No release record for build " + build);
            Check(current == "unreleased" || current == build, "store/product.json", "Release and build differ.");
            string fileVersion = build + ".0";
            Check(program.Contains("AssemblyFileVersion(\"" + fileVersion + "\")"),
                  "src/Program.cs", "File version must be " + fileVersion);
            foreach (var manifest in new[] { "app.manifest", "store/AppxManifest.xml" })
            {
                bool desktop = manifest == "app.manifest";
                var identity = Xml(manifest).Elements().Single(e => e.Name.LocalName == (desktop ? "assemblyIdentity" : "Identity"));
                Check((string)identity.Attribute(desktop ? "version" : "Version") == fileVersion,
                      manifest, "Manifest version must be " + fileVersion);
            }
            var snapshot = ParseJson(Read("store/releases/store-1.5.0.json"));
            Fields(snapshot, "en-US fr-FR nl-NL de-DE");
            foreach (var row in snapshot.Elements())
            {
                Expect(row, "Title", "0xEdit");
                Check(Value(row, "ReleaseNotes").Contains("1.5.0") && Value(row, "Description").Length > 0,
                      Key(row), "Missing historical Store notes or description.");
            }
        }
    }
}
