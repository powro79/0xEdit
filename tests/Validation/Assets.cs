using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace ZeroXEdit.Validation
{
    internal static partial class Validation
    {
        private static int slots, links;
        private static readonly HashSet<string> pictures = new HashSet<string>();
        private static readonly Dictionary<string, string> fingerprints = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> imageHashes = new Dictionary<string, string>();

        private static uint BigEndian(byte[] b, int i)
        {
            return (uint)(b[i] << 24 | b[i+1] << 16 | b[i+2] << 8 | b[i+3]);
        }

        private static uint[] CrcTable()
        {
            var result = new uint[256];
            for (uint i = 0; i < result.Length; i++)
            {
                uint c = i;
                for (int j = 0; j < 8; j++) c = (c >> 1) ^ ((c & 1) == 1 ? 0xedb88320u : 0u);
                result[i] = c;
            }
            return result;
        }

        private static readonly uint[] crc = CrcTable();

        private static void Png(byte[] bytes, int width, int height)
        {
            if (bytes.Length < 45 || !bytes.Take(8).SequenceEqual(new byte[] {137,80,78,71,13,10,26,10}) ||
                BigEndian(bytes, 8) != 13 || BigEndian(bytes, 12) != 0x49484452 ||
                BigEndian(bytes, 16) != width || BigEndian(bytes, 20) != height)
                throw new InvalidDataException("Expected " + width + " x " + height + " PNG.");
            int pos = 8;
            bool end = false;
            while (!end && bytes.Length - pos >= 12)
            {
                uint n = BigEndian(bytes, pos);
                if (n > bytes.Length - pos - 12) throw new InvalidDataException("Truncated PNG chunk.");
                end = BigEndian(bytes, pos + 4) == 0x49454E44;
                int stop = pos + 8 + (int)n;
                uint sum = uint.MaxValue;
                for (int k = pos + 4; k < stop; k++) sum = crc[(sum ^ bytes[k]) & 255] ^ (sum >> 8);
                if (~sum != BigEndian(bytes, stop)) throw new InvalidDataException("Bad PNG chunk CRC.");
                pos = stop + 4;
            }
            if (!end || pos != bytes.Length) throw new InvalidDataException("Missing IEND or trailing PNG data.");
            using (var stream = new MemoryStream(bytes))
            using (var image = Image.FromStream(stream, false, true))
                if (image.RawFormat.Guid != ImageFormat.Png.Guid || image.Width != width || image.Height != height)
                    throw new InvalidDataException("PNG decoding failed.");
        }

        private static void ImageFile(string file, int width, int height)
        {
            Inspect(file, () => {
                if (new FileInfo(file).Length > 50000000) throw new InvalidDataException("PNG exceeds 50 MB.");
                var bytes = File.ReadAllBytes(file);
                Png(bytes, width, height);
                using (var hash = SHA256.Create())
                {
                    string key = Convert.ToBase64String(hash.ComputeHash(bytes)), other;
                    imageHashes[file] = key;
                    if (fingerprints.TryGetValue(key, out other))
                        Warnings.Add(file + "  Image identical to " + other + ". Verify language and sharing.");
                    else fingerprints.Add(key, file);
                }
            });
        }

        private static string IndexRow(string tag)
        {
            string marker = "](locales/" + tag + ".json)";
            string[] rows = Read("store/Languages.md").Split('\n').Where(s => s.Contains(marker)).ToArray();
            Check(rows.Length == 1, "store/Languages.md", "Expected one listing link for " + tag);
            return rows.FirstOrDefault() ?? "";
        }

        private static void Gallery(string tag)
        {
            string row = IndexRow(tag), code = StoreCode(tag);
            string quote = ((char)96).ToString();
            if (code != "Unlisted" && !code.Contains(" ")) code = quote + code + quote;
            Check(row.Contains("| " + quote + tag + quote + " | " + code + " |") &&
                  row.Contains("](../docs/help/" + tag + ".md)") && Read("docs/user-guides.md").Contains("](help/" + tag + ".md)"),
                  tag, "Index has missing guide, app tag or incorrect Store mapping.");
            foreach (string scene in Scenes)
            {
                string target;
                if (!shares.TryGetValue(tag + "/" + scene, out target)) target = tag;
                Check(!shares.ContainsKey(target + "/" + scene), tag, "Chained or circular alias for " + scene);
                string file = "media/desktop/" + target + "/" + scene + ".png";
                Check(row.Contains("[" + scene + "](" + file + ")"), tag, "Index does not point to " + file);
                if (pictures.Add("store/" + file)) ImageFile("store/" + file, 1550, 1000);
                slots++;
            }
        }

        private static void Artwork()
        {
            ImageFile("store/media/icon.png", 300, 300);
            ImageFile("store/media/square.png", 1080, 1080);
            ImageFile("store/media/poster.png", 720, 1080);
            Check(slots == Rules.Count * Scenes.Length, "media", "Missing desktop slots.");
            SameSet("store/media/desktop", Directory.GetFiles("store/media/desktop", "*", SearchOption.AllDirectories)
                    .Select(p => p.Replace('\\', '/')), pictures);
        }

        private static void Links()
        {
            var files = new[] { "README.md", "PRIVACY.md" }.Concat(new[] { "docs", "store", "localization" }
                        .SelectMany(d => Directory.GetFiles(d, "*.md")));
            string root = Path.GetFullPath(".").TrimEnd('\\') + "\\";
            foreach (string file in files)
                foreach (Match m in Regex.Matches(Read(file), @"\]\(([^)]+)\)"))
                {
                    string link = m.Groups[1].Value;
                    if (link.StartsWith("https://", StringComparison.Ordinal) || link.StartsWith("mailto:", StringComparison.Ordinal))
                    {
                        Check(Uri.IsWellFormedUriString(link, UriKind.Absolute), file, "Malformed external link " + link);
                        continue;
                    }
                    string[] parts = link.Split('#');
                    if (Path.IsPathRooted(parts[0]) || parts[0].Contains(":"))
                    {
                        Errors.Add(file + "  Invalid link " + link);
                        continue;
                    }
                    string path = Path.GetFullPath(parts[0] == "" ? file : Path.Combine(Path.GetDirectoryName(file), parts[0]));
                    if (!path.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !(File.Exists(path) || Directory.Exists(path)))
                        Errors.Add(file + "  Broken local link " + link);
                    else if (parts.Length > 1)
                        Check(Read(path).Split('\n').Where(s => s.StartsWith("#", StringComparison.Ordinal))
                              .Any(s => Regex.Replace(s.TrimStart('#', ' ').ToLowerInvariant(), @"[^\w -]", "").Replace(' ', '-') == parts[1]),
                              file, "Missing local heading " + link);
                    links++;
                }
        }
    }
}
