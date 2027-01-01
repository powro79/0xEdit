using EditorIntegration;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Globalization;

namespace ZeroXEdit
{
    internal static partial class Tests
    {
        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern uint GetGlyphIndicesW(IntPtr dc, string text, int length, [Out] ushort[] glyphs, uint flags);
        [DllImport("usp10.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int ScriptStringAnalyse(IntPtr dc, string text, int length, int glyphs, int charset,
            uint flags, int width, IntPtr control, IntPtr state, IntPtr dx, IntPtr tabs, IntPtr classes, out IntPtr analysis);
        [DllImport("usp10.dll")]
        private static extern int ScriptStringValidate(IntPtr analysis);
        [DllImport("usp10.dll")]
        private static extern int ScriptStringGetOrder(IntPtr analysis, [Out] int[] order);
        [DllImport("usp10.dll")]
        private static extern int ScriptStringFree(ref IntPtr analysis);

        private static void CheckScript(UiLocale locale)
        {
            scene = "shaping";
            var entries = Field<Dictionary<string, string>>(Ui.Text, locale == UiLocale.Reference ? "reference" : "translated");
            var guide = new UserGuide(locale);
            var texts = entries.Values.Concat(guide.Body.Split('\r', '\n')).Concat(new[] {locale.NativeName, guide.Title})
                               .Distinct().Where(t => t.Length > 0).ToArray();
            using (var bitmap = new Bitmap(1, 1))
            using (var graphics = Graphics.FromImage(bitmap))
            using (var font = Theme.Ui(9))
            {
                IntPtr handle = font.ToHfont(), dc = graphics.GetHdc(), previous = SelectObject(dc, handle);
                try
                {
                    CheckCoverage(dc, font, texts);
                    foreach (string value in texts) Shape(dc, value, locale.RightToLeft, null);
                    if (locale.RightToLeft)
                    {
                        foreach (var value in new[] {"0x00A1BC23", "49 44 ?? 00", "log-2026_12.bin", "AA 55 03", "SHA-256"})
                            Shape(dc, locale.NativeName + " " + Theme.Technical(value) + " " + Ui.Text["Hex.Offset"], true, value);
                    }
                }
                finally
                {
                    SelectObject(dc, previous);
                    graphics.ReleaseHdc(dc);
                    DeleteObject(handle);
                }
            }
        }

        private static void CheckCoverage(IntPtr dc, Font ui, string[] texts)
        {
            // Uniscribe validates script clusters, but does not detect every missing glyph.
            // Also check a physical font cmap for every printable character in the catalogs.
            string pending = new string(string.Concat(texts).Distinct()
                .Where(c => !char.IsWhiteSpace(c) && char.GetUnicodeCategory(c) != UnicodeCategory.Format).ToArray());
            foreach (string name in new[] {ui.Name, "Segoe UI", "Segoe UI Symbol", "Nirmala UI", "Myanmar Text",
                       "Leelawadee UI", "Microsoft YaHei UI", "Microsoft JhengHei UI", "Yu Gothic UI", "Malgun Gothic", "Tahoma"})
            {
                if (pending.Length == 0) break;
                using (var font = new Font(name, 9))
                {
                    if (font.Name != name) continue;
                    var glyphs = new ushort[pending.Length];
                    IntPtr handle = font.ToHfont(), previous = SelectObject(dc, handle);
                    try
                    {
                        if (GetGlyphIndicesW(dc, pending, pending.Length, glyphs, 1) == pending.Length)
                            pending = new string(pending.Where((c,i) => glyphs[i] == 0 || glyphs[i] == 0xffff).ToArray());
                    }
                    finally { SelectObject(dc, previous); DeleteObject(handle); }
                }
            }
            Verify(pending.Length == 0, "Missing glyph coverage " +
                string.Join(", ", pending.Select(c => "U+" + ((int)c).ToString("X4"))));
        }

        private static void Shape(IntPtr dc, string text, bool rtl, string technical)
        {
            IntPtr analysis;
            // SSA_GLYPHS, SSA_FALLBACK, SSA_LINK, SSA_BREAK (needed for Thai validation).
            int result = ScriptStringAnalyse(dc, text, text.Length, 0, -1, rtl ? 0x11e0u : 0x10e0u, 0,
                IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, out analysis);
            if (result != 0) { Verify(false, "Uniscribe " + result + " " + text); return; }
            try
            {
                int valid = ScriptStringValidate(analysis);
                Verify(valid == 0 && !text.Contains("\uFFFD"), "Glyph validation " + valid.ToString("X") + ": " + text);
                if (technical == null) return;
                int first = text.IndexOf(technical, StringComparison.Ordinal);
                int[] order = new int[text.Length];
                Verify(ScriptStringGetOrder(analysis, order) == 0 &&
                       Enumerable.Range(first + 1, technical.Length - 1).All(i => order[i] > order[i - 1]),
                       "Technical run reordered: " + technical);
            }
            finally { ScriptStringFree(ref analysis); }
        }
    }
}
