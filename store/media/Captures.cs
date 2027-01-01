using EditorIntegration;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace ZeroXEdit
{
    // Compiled into the isolated desktop test host only. Never read a user's files or screen.
    internal static partial class Tests
    {
        private static void CaptureGallery(string[] tags)
        {
            var gallery = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\Store\Gallery"));
            var locales = tags.Length == 0 ? UiLocale.All.ToArray() :
                tags.Select(t => UiLocale.All.Single(l => l.Tag == t)).ToArray();
            foreach (var locale in locales)
            {
                string dir = Directory.CreateDirectory(Path.Combine(gallery, locale.Tag)).FullName;
                Ui.Initialize(locale.Tag);
                Theme.Initialize();
                Theme.Select("Light");
                using (var form = new MainForm(new string[0]))
                {
                    form.ShowInTaskbar = false;
                    form.StartPosition = FormStartPosition.Manual;
                    form.Location = new Point(-12000, -10000);
                    form.ClientSize = new Size(Math.Max(1440, Theme.D(1240)), Math.Max(900, Theme.D(800)));
                    form.Show();
                    Application.DoEvents();
                    var commands = Field<Dictionary<string, ToolStripMenuItem>>(form, "commands");
                    commands["example"].PerformClick();
                    var tab = Field<List<EditorTab>>(form, "tabs").Single();
                    var grid = Field<HexView>(form, "grid");
                    Check(tab.Document.IsExample && form.ClientSize.Width >= 1366 && form.ClientSize.Height >= 768,
                          "Expected the bundled PNG and a desktop capture size");
                    grid.SelectRange(0, 8);
                    Application.DoEvents();
                    CaptureWindow(form, Path.Combine(dir, "header.png"));
                    commands["dark"].PerformClick();
                    grid.SelectRange(16, 20);
                    Application.DoEvents();
                    CaptureWindow(form, Path.Combine(dir, "dark.png"));
                    grid.SelectRange(0, 0);
                    commands["light"].PerformClick();
                    CaptureComparison(form, tab, Path.Combine(dir, "compare.png"), form.ClientSize);
                    commands["Midnight"].PerformClick();
                    grid.SelectRange(0x100, 0x160);
                    CapturePanel(form, new FillDialog(tab), Path.Combine(dir, "fill.png"), "AA 55");
                    commands["Winter"].PerformClick();
                    grid.SelectRange(0, 0);
                    Key(form, Keys.Control | Keys.F);
                    Field<TextBox>(form, "query").Text = "41 75 72 6F 72 61";
                    Key(form, Keys.F3);
                    Application.DoEvents();
                    Check(tab.Selected == 6, "Expected Aurora in the PNG");
                    CaptureWindow(form, Path.Combine(dir, "search.png"));
                    Key(form, Keys.Escape);
                    commands["light"].PerformClick();
                    grid.SelectRange(0, 0);
                    CapturePanel(form, new HashDialog(tab), Path.Combine(dir, "digest.png"), null);
                    Console.WriteLine("{0}: six scenes, {1} x {2}", locale.Tag, form.ClientSize.Width, form.ClientSize.Height);
                }
            }
        }

        private static void CapturePanel(Form owner, Form dialog, string file, string pattern)
        {
            using (dialog)
            {
                dialog.ShowInTaskbar = false;
                dialog.StartPosition = FormStartPosition.Manual;
                dialog.Location = owner.Location;
                dialog.Show(owner);
                var field = dialog.Controls.OfType<TextBox>().Single();
                if (pattern != null) field.Text = pattern;
                else
                {
                    var clock = System.Diagnostics.Stopwatch.StartNew();
                    while (field.TextLength != 64 && clock.ElapsedMilliseconds < 3000)
                    {
                        Application.DoEvents();
                        System.Threading.Thread.Sleep(10);
                    }
                    Check(field.TextLength == 64, "Incomplete SHA-256");
                }
                Application.DoEvents();
                // Match the selection shown by FillDialog.Shown even when another
                // window takes focus while the off-screen form is being painted.
                if (pattern != null)
                {
                    field.HideSelection = false;
                    field.SelectAll();
                }
                else field.Select(0, 0);
                using (var image = new Bitmap(owner.ClientSize.Width, owner.ClientSize.Height))
                using (var panel = new Bitmap(dialog.Width, dialog.Height))
                using (var graphics = Graphics.FromImage(image))
                {
                    foreach (Control c in owner.Controls) if (c.Visible) c.DrawToBitmap(image, c.Bounds);
                    dialog.DrawToBitmap(panel, new Rectangle(Point.Empty, panel.Size));
                    graphics.DrawImageUnscaled(panel, (image.Width - panel.Width) / 2, (image.Height - panel.Height) / 2);
                    image.Save(file, ImageFormat.Png);
                }
            }
        }
    }
}
