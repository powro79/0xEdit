using EditorIntegration;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace ZeroXEdit.Validation
{
    internal static partial class Validation
    {
        private static readonly HashSet<string> used = new HashSet<string>(), counted = new HashSet<string>();
        private static readonly Regex Lookups = new Regex(
            @"\bUi\.Text\s*(?:\[(?<argument>[^\]]+)\]|\.(?<method>Format|Count)\s*\((?<argument>[^,]+),)");
        private static readonly Regex Comments = new Regex(
            @"""(?:[^""\\]|\\.)*""|//[^\n]*|/\*[\s\S]*?\*/");
        // Heuristic only. Report candidates at common WinForms sinks rather than every string constant.
        private static readonly Regex Visible = new Regex(
            @"(?:\b(?:Text|Title|AccessibleName|AccessibleDescription|ToolTipText|HeaderText|Caption|Filter)\s*(?:\+?=)(?!=)" +
            @"|\b(?:MessageBox\.Show|new\s+(?:ToolStripMenuItem|PaneCloseButton|FormatException|IOException|InvalidOperationException)|" +
            @"(?:\w+\.)?(?:DropDownItems|Items)\.Add|AddMenu|Error)\s*\(\s*(?:this\s*,\s*)?" +
            @"|(?:Theme\.Text|DrawString|DrawText|SetToolTip|Ui\.Access|SHStrDupW)\s*\(\s*(?:[\w.]+\s*,\s*)?L?" +
            @"|\bItem\s*\(\s*\w+\s*,\s*""[^""]+""\s*,)\s*[@$]?""(?<literal>[^""\n]+)""");
        private static readonly Regex Technical = new Regex(
            @"^(?:0xEdit|SHA-256|ASCII|HEX|FF|0x|[0-9]+|(?:Ctrl\+|Shift\+|Alt\+)+\w+|F\d+)$");

        private static string Code(string source)
        {
            return Comments.Replace(source, m => m.Value.StartsWith("/", StringComparison.Ordinal)
                ? Regex.Replace(m.Value, @"[^\n]", " ") : m.Value);
        }

        private static void Scan(string path, string code)
        {
            foreach (Match m in Lookups.Matches(code))
            {
                foreach (Match literal in Regex.Matches(m.Groups["argument"].Value, @"""([^""]+)"""))
                {
                    string key = literal.Groups[1].Value;
                    used.Add(key);
                    if (m.Groups["method"].Value == "Count") counted.Add(key);
                }
            }
            foreach (Match m in Visible.Matches(code))
            {
                string literal = m.Groups["literal"].Value.Trim();
                if (Path.GetFileName(path) == "Cardinals.cs" && literal == "Unknown plural rule:") continue;
                if (Technical.IsMatch(literal) || !Regex.IsMatch(literal, @"\p{L}")) continue;
                int line = code.Take(m.Index).Count(c => c == '\n') + 1;
                Warnings.Add(path + ":" + line + "  Possible hard-coded UI text: " + literal);
            }
        }

        private static void Sources()
        {
            foreach (string file in Directory.GetFiles("src", "*.cs", SearchOption.AllDirectories))
                Scan(file, Code(Read(file)));
            Scan("store/ExplorerCommand.cpp", Code(Read("store/ExplorerCommand.cpp")));
            foreach (string name in Palette.All.SelectMany(p => new[] {p.Group, p.Name}).Concat(new[] {"Dark", "Light"}))
                used.Add("Theme." + name.Replace(" ", "").Replace("&", ""));
            // This public example is also a fallback fixture exercised by the embedded tests.
            if (Read("tests/LocalizationTests.cs").Contains(".Count(\"Search.Matches\",") &&
                Read("docs/localization.md").Contains(".Count(\"Search.Matches\","))
            {
                used.Add("Search.Matches");
                counted.Add("Search.Matches");
            }
        }
    }
}
