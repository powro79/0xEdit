using EditorIntegration;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace ZeroXEdit
{
    internal static partial class Tests
    {
        private static readonly List<string> failures = new List<string>();
        private static string scene, captureDir;

        private static void Verify(bool ok, string reason)
        {
            if (!ok) failures.Add(scene + "  " + reason);
        }

        private static void ShowOffScreen(Form window, Form owner)
        {
            window.StartPosition = FormStartPosition.Manual;
            window.ShowInTaskbar = false;
            window.Location = new Point(-12000, -10000);
            window.Show(owner);
            Application.DoEvents();
        }

        private static int VisualRun(string[] filter, string profile)
        {
            string root = Directory.CreateDirectory(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\Visual")).FullName;
            string[] targets = filter.Length == 0 ? UiLocale.All.Select(l => l.Tag).Concat(new[] {"pseudo"}).ToArray() : filter;
            var region = CultureInfo.CurrentCulture;
            int failed = 0;
            using (var report = new StreamWriter(Path.Combine(root, "report.txt"), false, new UTF8Encoding(false)))
            {
                report.AutoFlush = true;
                report.WriteLine("0xEdit | Windows Forms | {0:u} | {1}% | {2}", DateTime.UtcNow, Theme.D(100), Screen.PrimaryScreen.Bounds);
                foreach (string tag in targets)
                {
                    bool pseudo = tag == "pseudo";
                    var locale = pseudo ? UiLocale.Reference : UiLocale.All.Single(l => l.Tag == tag);
                    captureDir = Directory.CreateDirectory(Path.Combine(root, tag)).FullName;
                    failures.Clear();
                    scene = "startup";
                    try
                    {
                        var testRegion = CultureInfo.CreateSpecificCulture(locale.Tag);
                        // Some Framework versions return the invariant culture for bare tl.
                        Thread.CurrentThread.CurrentCulture = testRegion.Name.Length == 0 ? new CultureInfo("fr-BE") : testRegion;
                        Ui.Initialize(locale.Tag);
                        Theme.Initialize();
                        Theme.Select("Light");
                        if (pseudo) ExpandCatalog();
                        else CheckScript(locale);
                        DesktopLocale(locale, profile, pseudo);
                    }
                    catch (Exception ex) { failures.Add(scene + "  " + ex.GetBaseException()); }
                    string result = string.Format("{0}  {1}  region={2}  {3} findings",
                        failures.Count == 0 ? "PASS" : "FAIL", tag, CultureInfo.CurrentCulture.Name, failures.Distinct().Count());
                    Console.WriteLine(result);
                    report.WriteLine(result);
                    foreach (string issue in failures.Distinct()) report.WriteLine("  " + issue);
                    failed += failures.Count == 0 ? 0 : 1;
                    Thread.CurrentThread.CurrentCulture = region;
                    Ui.Initialize(EnglishTag);
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                }
                report.WriteLine("Completed {0} runs. Failed {1}.", targets.Length, failed);
            }
            return failed == 0 ? 0 : 1;
        }

        private const string EnglishTag = "en-US";

        // Only this test process sees expanded English. Leave shortcuts and composite arguments intact.
        private static void ExpandCatalog()
        {
            var data = Field<Dictionary<string, string>>(Ui.Text, "reference");
            foreach (var key in data.Keys.ToArray())
            {
                string text = data[key];
                data[key] = "[" + text + " " + new string('é', Math.Max(1, text.Length / 3)) + "]";
            }
        }

        private static void Snapshot(Form form, string name)
        {
            CaptureWindow(form, Path.Combine(captureDir, name + ".png"));
        }

        private static void DesktopLocale(UiLocale locale, string profile, bool pseudo)
        {
            var culture = CultureInfo.CurrentCulture;
            using (var form = new MainForm(new string[0]))
            {
                form.Size = form.MinimumSize;
                ShowOffScreen(form, null);
                InspectLayout(form);
                var commands = Field<Dictionary<string, ToolStripMenuItem>>(form, "commands");
                commands["example"].PerformClick();
                var tab = Field<List<EditorTab>>(form, "tabs").Single();
                var grid = Field<HexView>(form, "grid");
                var query = Field<TextBox>(form, "query");
                var replace = Field<TextBox>(form, "replacement");
                var hint = Field<Label>(form, "findMessage");
                Key(form, Keys.Control | Keys.H);
                query.Text = "50 ?? 47";
                Key(form, Keys.F3);
                Check(tab.Start == 1 && tab.Selected == 3, "Wildcard search");
                if (!pseudo)
                {
                    scene = "switch";
                    form.ChangeLanguage(locale == UiLocale.Reference ? UiLocale.Resolve("ar") : UiLocale.Reference);
                    form.ChangeLanguage(locale);
                    Application.DoEvents();
                    string saved = Preferences.LoadLanguage();
                    Check(saved == locale.Tag && UiLocale.Resolve(saved, "xx") == locale &&
                          commands["guide"].Text == new UserGuide(locale).Title && query.Text == "50 ?? 47" &&
                          tab.Start == 1 && tab.Selected == 3, "Restored language, tab and live search");
                }
                Check(CultureInfo.CurrentCulture.Equals(culture) &&
                      ByteTools.Size(1536) == 1.5.ToString("0.##", culture) + " KiB" &&
                      Ui.Text.Count("Hex.Bytes", 1234567).Contains(1234567.ToString("N0", culture)) &&
                      ByteTools.Hex(new byte[] {0, 0xAF}) == "00 AF", "Regional counts and invariant byte order");
                CheckMenus(form.MainMenuStrip);
                CheckMenus(grid.ContextMenuStrip);
                foreach (string size in new[] { "narrow", "threshold", "wide" })
                {
                    scene = size;
                    if (size == "threshold") form.ClientSize = new Size(Theme.D(1090), Theme.D(560));
                    if (size == "wide") form.ClientSize = new Size(Theme.D(1240), Theme.D(800));
                    Application.DoEvents();
                    Invoke(form, "ResetFind");
                    InspectLayout(form);
                    InspectEditor(form, tab);
                    Snapshot(form, size);
                    query.Text = "GG";
                    Key(form, Keys.F3);
                    Check(hint.Text == Ui.Text["Hex.Digits"], "Invalid query feedback: " + hint.Text);
                    InspectLayout(hint.Parent);
                    query.Text = "50 ?? 47";
                }
                scene = "replace";
                replace.Text = "61 62 63";
                replace.Parent.Controls.OfType<Button>().Single(b => b.Text == Ui.Text["Search.Replace"]).PerformClick();
                Check(ByteTools.Hex(tab.Document.ReadBytes(1, 3)) == "61 62 63", "Replace a match");
                Key(form, Keys.Escape);
                Key(form, Keys.Control | Keys.Z);
                Check(ByteTools.Hex(tab.Document.ReadBytes(1, 3)) == "50 4E 47", "Undo replacement");
                grid.SelectRange(1, 18);
                InspectDialogs(form, tab);
                CheckComparison(form);
                scene = "save";
                Key(form, Keys.Control | Keys.N);
                var fresh = Field<List<EditorTab>>(form, "tabs").Last();
                byte[] sample = Encoding.UTF8.GetBytes(locale.NativeName + " 0xCAFE");
                grid.Put(sample);
                string file = Path.Combine(profile, locale.Tag + "-é.bin");
                fresh.Document.Save(file);
                using (var read = BinaryDocument.Open(file)) Equal(sample, read);
                Key(form, Keys.Control | Keys.Tab);
                Check(Field<int>(form, "active") == 0, "Tab cycling");
            }
        }

        private static void InspectDialogs(MainForm owner, EditorTab tab)
        {
            scene = "guide";
            var guide = new UserGuide(Ui.Language);
            using (var dialog = owner.CreateGuide(guide))
            {
                ShowOffScreen(dialog, owner);
                var body = dialog.Controls.OfType<TextBox>().Single();
                InspectLayout(dialog);
                Snapshot(dialog, scene);
                var runs = System.Text.RegularExpressions.Regex.Matches(body.Text,
                    @"Ctrl(?:\uFEFF\+\uFEFFShift)?\uFEFF\+\uFEFF[A-Z]|Shift\uFEFF\+\uFEFFF7|SHA\uFEFF-\uFEFF256|49\u00A044\u00A0\?\?\u00A000");
                Check(runs.Count == GuideBox.TechnicalRun.Matches(guide.Body).Count, "Guide technical tokens");
                foreach (int width in new[] {660, 572, 480, 404, 340})
                {
                    dialog.Width = Theme.D(width);
                    InspectLayout(dialog);
                    foreach (System.Text.RegularExpressions.Match run in runs)
                        Verify(body.GetLineFromCharIndex(run.Index) == body.GetLineFromCharIndex(run.Index + run.Length - 1),
                               "Split " + run.Value + " at width " + width);
                }
                dialog.Size = dialog.MinimumSize;
                body.Select(body.TextLength, 0);
                body.ScrollToCaret();
                Check(GuideBox.PlainText(body.Text) == GuideBox.PlainText(guide.Body) && body.WordWrap && body.ScrollBars == ScrollBars.Vertical &&
                      body.RightToLeft == (Ui.Language.RightToLeft ? RightToLeft.Yes : RightToLeft.No) &&
                      body.GetPositionFromCharIndex(body.TextLength - 1).Y < body.Height, "Read guide to end");
            }
            scene = "about";
            using (var about = new AboutDialog(owner.Icon))
            {
                ShowOffScreen(about, owner);
                InspectLayout(about);
                Snapshot(about, scene);
            }
            foreach (bool block in new[] { false, true })
            using (var offset = new OffsetDialog(0x10, tab.Document.Length, block ? (long?)3 : null))
            {
                scene = block ? "block" : "offset";
                ShowOffScreen(offset, owner);
                InspectLayout(offset);
                var input = offset.Controls.OfType<TextBox>().Single(t => t.AccessibleName == Ui.Text["Hex.FileOffset"]);
                offset.Controls.OfType<ComboBox>().Single().SelectedIndex = 1;
                Check(input.Text == "16", "Decimal conversion");
                input.Text = "999999999";
                ((Button)offset.AcceptButton).PerformClick();
                Check(offset.DialogResult == DialogResult.None, "Invalid offset accepted");
                InspectLayout(offset);
                Snapshot(offset, scene);
                input.Text = "16";
                ((Button)offset.AcceptButton).PerformClick();
                Check(offset.Offset == 16 && (!block || offset.Count == 3), "Offset or selection length");
            }
            scene = "fill";
            using (var fill = new FillDialog(tab))
            {
                ShowOffScreen(fill, owner);
                var field = fill.Controls.OfType<TextBox>().Single();
                field.Text = "??";
                Check(!((Button)fill.AcceptButton).Enabled, "Invalid fill accepted");
                InspectLayout(fill);
                field.Text = "AA 55";
                Check(fill.Controls.OfType<Label>().Any(l => l.Text.Contains("AA 55 AA 55")), "Fill byte order");
                InspectLayout(fill);
                Snapshot(fill, scene);
            }
            scene = "digest";
            using (var hash = new HashDialog(tab))
            {
                ShowOffScreen(hash, owner);
                var box = hash.Controls.OfType<TextBox>().Single();
                var clock = System.Diagnostics.Stopwatch.StartNew();
                while (box.Text.Length != 64 && clock.ElapsedMilliseconds < 3000)
                {
                    Application.DoEvents();
                    Thread.Sleep(2);
                }
                using (var sha = System.Security.Cryptography.SHA256.Create())
                    Check(box.Text == BitConverter.ToString(sha.ComputeHash(tab.Document.ReadBytes(tab.Start, (int)tab.Selected)))
                        .Replace("-", "").ToLowerInvariant() && box.RightToLeft == RightToLeft.No, "Digest and reading order");
                InspectLayout(hash);
                Snapshot(hash, scene);
            }
        }

        private static void CheckComparison(MainForm form)
        {
            byte[] data = Enumerable.Range(0, 128).Select(n => (byte)n).ToArray();
            using (var a = BinaryDocument.Create("left.bin", data, false))
            using (var b = BinaryDocument.Create("right.bin", data.Skip(2).ToArray(), false))
            using (var compare = new CompareDialog(new[] { new EditorTab(a), new EditorTab(b) }, 0))
            {
                scene = "compare-small";
                compare.Size = compare.MinimumSize;
                ShowOffScreen(compare, form);
                Invoke(compare, "Scan");
                Check(Field<FileComparison>(compare, "comparison").DifferentBytes > 0, "Compare files with a gap");
                Field<Button>(compare, "next").PerformClick();
                foreach (string size in new[] {"compare-small", "compare-large"})
                {
                    scene = size;
                    if (size == "compare-large") compare.ClientSize = form.ClientSize;
                    Application.DoEvents();
                    InspectLayout(compare);
                    var view = Field<ComparisonGrid>(compare, "grid");
                    Verify(view.RightToLeft == RightToLeft.No && view.HighlightOffset == 0 &&
                           Field<Label>(compare, "detail").Text.Contains("--") &&
                           Field<Label>(compare, "detail").RightToLeft == (Ui.Language.RightToLeft ? RightToLeft.Yes : RightToLeft.No),
                           "Comparison gap, text direction or navigation");
                    Snapshot(compare, size);
                }
            }
        }
    }
}
