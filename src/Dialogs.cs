using System;
using System.Drawing;
using System.Reflection;
using System.Security.Cryptography;
using System.Windows.Forms;

namespace ZeroXEdit
{
    internal sealed class AboutDialog : Form
    {
        internal AboutDialog(Icon icon)
        {
            const string website = "https://www.0xedit.com", email = "info@0xedit.com";
            Text = "About 0xEdit";
            Icon = icon;
            Font = Theme.Ui(9);
            BackColor = Theme.Paper;
            ForeColor = Theme.Ink;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = MinimizeBox = MaximizeBox = false;
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(Theme.D(350), Theme.D(212));
            var mark = new Panel { Bounds = Theme.Box(18, 19, 34, 34) };
            mark.Paint += (s, e) => e.Graphics.DrawIcon(icon, mark.ClientRectangle);
            string version = typeof(AboutDialog).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>().InformationalVersion;
            var title = new Label { Text = "0xEdit " + version, Font = Theme.Ui(14, true), Bounds = Theme.Box(62, 12, 265, 28) };
            var description = new Label { Text = "Hex editor for Windows", Bounds = Theme.Box(63, 41, 265, 22),
                                          ForeColor = Theme.Muted };
            var license = new Label { Text = "Released under the MIT License.", ForeColor = Theme.Muted,
                                      Bounds = Theme.Box(18, 139, 310, 24) };
            var close = new Button { Text = "Close", DialogResult = DialogResult.OK,
                                     Bounds = Theme.Box(252, 168, 80, 28) };
            AddLink("Website", website, website, 77);
            AddLink("Email", email, "mailto:" + email, 106);
            Controls.AddRange(new Control[] { mark, title, description, license, close });
            AcceptButton = CancelButton = close;
            Theme.StyleInputs(this);
        }

        private void AddLink(string label, string text, string target, int y)
        {
            var caption = new Label { Text = label, ForeColor = Theme.Muted, Bounds = Theme.Box(18, y, 65, 24) };
            var link = new LinkLabel { Text = text, AutoSize = true, Location = new Point(Theme.D(87), Theme.D(y)),
                                       LinkColor = Theme.Accent, ActiveLinkColor = Theme.Ink, VisitedLinkColor = Theme.Accent };
            link.Links.Add(0, text.Length, target);
            link.LinkClicked += (s, e) =>
            {
                try
                {
                    using (System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                        (string)e.Link.LinkData) { UseShellExecute = true })) { }
                }
                catch (System.ComponentModel.Win32Exception ex)
                {
                    MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
            Controls.Add(caption);
            Controls.Add(link);
        }
    }

    internal sealed class OffsetDialog : Form
    {
        internal long Offset { get; private set; }
        internal long Count { get; private set; }
        internal OffsetDialog(long current, long length, long? selectionLength = null)
        {
            bool block = selectionLength.HasValue;
            int extra = block ? 67 : 0;
            Text = block ? "Select block" : "Go to offset";
            Font = Theme.Ui(9);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = MaximizeBox = false;
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(Theme.D(370), Theme.D(176 + extra));
            BackColor = Theme.Paper;
            var prompt = new Label { Text = block ? "Start offset" : "File offset", Font = Theme.Ui(10, true),
                                     Bounds = Theme.Box(18, 15, 220, 24) };
            var field = new TextBox { Text = current.ToString("X"), Font = Theme.Mono(11),
                                      Bounds = Theme.Box(18, 46, 185, 28), AccessibleName = "File offset" };
            var radix = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Bounds = Theme.Box(215, 46, 136, 28),
                                       AccessibleName = "Number base" };
            radix.Items.AddRange(new object[] { "Hexadecimal", "Decimal" });
            radix.SelectedIndex = 0;
            var size = new TextBox { Bounds = Theme.Box(18, 113, 185, 28), Font = Theme.Mono(11),
                                     AccessibleName = "Block length in bytes",
                                     Text = selectionLength.GetValueOrDefault().ToString("X") };
            if (block)
                Controls.AddRange(
                    new Control[] { new Label { Text = "Length in bytes", Bounds = Theme.Box(18, 82, 220, 26),
                                                Font = Theme.Ui(10, true) },
                                    size });
            var message = new Label { ForeColor = Theme.Muted, Bounds = Theme.Box(18, 82 + extra, 335, 34),
                                      Text = "End of file   0x" + length.ToString("X") };
            var go = new Button { Text = block ? "Select" : "Go to", Bounds = Theme.Box(267, 128 + extra, 84, 30) };
            var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel,
                                      Bounds = Theme.Box(177, 128 + extra, 84, 30) };
            radix.SelectedIndexChanged += delegate
            {
                try
                {
                    long n = ByteTools.ParseOffset(field.Text, radix.SelectedIndex != 0, length);
                    field.Text = n.ToString(radix.SelectedIndex == 0 ? "X" : "D");
                }
                catch (FormatException)
                {
                }
                if (block)
                    try
                    {
                        long n = ByteTools.ParseOffset(size.Text, radix.SelectedIndex != 0, length);
                        size.Text = n.ToString(radix.SelectedIndex == 0 ? "X" : "D");
                    }
                    catch (FormatException)
                    {
                    }
            };
            go.Click += delegate
            {
                try
                {
                    Offset = ByteTools.ParseOffset(field.Text, radix.SelectedIndex == 0, length);
                    if (block)
                    {
                        Count = ByteTools.ParseOffset(size.Text, radix.SelectedIndex == 0, length);
                        if (Count == 0 || Count > length - Offset)
                            throw new FormatException(
                                "The block must contain at least one byte and fit within the file.");
                    }
                    DialogResult = DialogResult.OK;
                }
                catch (FormatException ex)
                {
                    message.ForeColor = Theme.ErrorInk;
                    message.Text = ex.Message;
                    field.Focus();
                    field.SelectAll();
                }
            };
            Controls.AddRange(new Control[] { prompt, field, radix, message, go, cancel });
            ForeColor = Theme.Ink;
            Theme.StyleInputs(this);
            AcceptButton = go;
            CancelButton = cancel;
            Shown += delegate
            {
                field.Focus();
                field.SelectAll();
            };
            if (!block)
                size.Dispose();
        }
    }

    internal sealed class FillDialog : Form
    {
        private readonly Timer timer = new Timer { Interval = 15 };
        internal bool HasChanges { get; private set; }

        internal FillDialog(EditorTab tab)
        {
            long start = tab.Start, count = tab.Selected;
            Text = "Fill selection";
            Font = Theme.Ui(9);
            BackColor = Theme.Paper;
            ForeColor = Theme.Ink;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = MinimizeBox = MaximizeBox = false;
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(Theme.D(472), Theme.D(230));
            var range = new Label { Text = "Selection at 0x" + tab.OffsetText + "   ·   " +
                                    count.ToString("N0") + (count == 1 ? " byte" : " bytes"),
                                    Bounds = Theme.Box(18, 15, 436, 22), ForeColor = Theme.Muted };
            var prompt = new Label { Text = "Hex pattern", Font = Theme.Ui(10, true), Bounds = Theme.Box(18, 44, 436, 23) };
            var field = new TextBox { AccessibleName = "Hex pattern", Font = Theme.Mono(11),
                                      Bounds = Theme.Box(18, 70, 436, 28) };
            var message = new Label { Bounds = Theme.Box(18, 102, 436, 24) };
            var preview = new Label { Font = Theme.Mono(9), Bounds = Theme.Box(18, 132, 436, 34),
                                      BackColor = Theme.Surface, TextAlign = ContentAlignment.MiddleCenter };
            var fill = new Button { Text = "Fill", Bounds = Theme.Box(370, 182, 84, 30) };
            var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel,
                                      Bounds = Theme.Box(280, 182, 84, 30) };
            Controls.AddRange(new Control[] { range, prompt, field, message, preview, fill, cancel });
            Theme.StyleInputs(this);
            AcceptButton = fill;
            CancelButton = cancel;

            byte[] pattern = null;
            field.TextChanged += delegate
            {
                try
                {
                    pattern = ByteTools.ParseHex(field.Text);
                    if (pattern.Length == 0)
                        throw new FormatException("Enter at least one hex byte.");
                    var sample = new byte[Math.Min(count, 14)];
                    ByteTools.CopyPattern(pattern, 0, sample, 0, sample.Length);
                    preview.Text = "Preview   " + ByteTools.Hex(sample) + (count > sample.Length ? " …" : "");
                    message.ForeColor = Theme.Muted;
                    message.Text = "The pattern repeats to the end of the selection.";
                    long tail = count % pattern.Length;
                    if (tail != 0)
                        message.Text = "The last copy uses only " + tail.ToString("N0") + " of " +
                                       pattern.Length.ToString("N0") + " bytes.";
                    fill.Enabled = true;
                }
                catch (FormatException ex)
                {
                    preview.Text = "";
                    message.ForeColor = Theme.ErrorInk;
                    message.Text = ex.Message;
                    fill.Enabled = false;
                }
            };
            field.Text = "00";
            Shown += delegate { field.Focus(); field.SelectAll(); };

            BinaryDocument.FillOperation operation = null;
            Action advance = delegate
            {
                try
                {
                    if (!operation.Step(2 * 1024 * 1024))
                    {
                        message.Text = "Checking existing bytes…  " + (int)(100.0 * operation.Processed / count) + "%";
                        timer.Start();
                        return;
                    }
                    timer.Stop();
                    HasChanges = operation.HasChanges;
                    DialogResult = DialogResult.OK;
                }
                catch (Exception ex)
                {
                    timer.Stop();
                    field.Enabled = fill.Enabled = true;
                    message.ForeColor = Theme.ErrorInk;
                    message.Text = ex.Message;
                }
            };
            timer.Tick += delegate { advance(); };
            fill.Click += delegate
            {
                operation = new BinaryDocument.FillOperation(tab.Document, start, count, pattern);
                field.Enabled = fill.Enabled = false;
                advance();
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) timer.Dispose();
            base.Dispose(disposing);
        }
    }

    internal sealed class HashDialog : Form
    {
        private readonly Timer timer = new Timer();
        private readonly SHA256 hash = SHA256.Create();
        private readonly byte[] buffer = new byte[256 * 1024];
        internal HashDialog(EditorTab tab)
        {
            Text = "SHA-256";
            Font = Theme.Ui(9);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = MaximizeBox = false;
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(Theme.D(548), Theme.D(178));
            BackColor = Theme.Paper;
            long offset = tab.Selected == 0 ? 0 : tab.Start,
                 count = tab.Selected == 0 ? tab.Document.Length : tab.Selected, processed = 0;
            var title = new Label { Text = tab.Document.Name, Font = Theme.Ui(11, true),
                                    Bounds = Theme.Box(18, 12, 510, 25), AutoEllipsis = true };
            var range = new Label { Text = (tab.Selected == 0 ? "Entire file" : "Selection at 0x" + tab.OffsetText) +
                                           "   ·   " + count.ToString("N0") + " bytes",
                                    ForeColor = Theme.Muted, Bounds = Theme.Box(18, 45, 510, 24) };
            var digest = new TextBox { ReadOnly = true, Font = Theme.Mono(9), Bounds = Theme.Box(18, 80, 511, 28),
                                       AccessibleName = "SHA-256 digest" };
            var close =
                new Button { Text = "Close", DialogResult = DialogResult.Cancel, Bounds = Theme.Box(444, 127, 85, 30) };
            CancelButton = close;
            Controls.AddRange(new Control[] { title, range, digest, close });
            ForeColor = Theme.Ink;
            Theme.StyleInputs(this);
            timer.Interval = 15;
            timer.Tick += delegate
            {
                try
                {
                    for (int i = 0; i < 8 && processed < count; i++)
                    {
                        int n = tab.Document.Read(offset + processed, buffer, 0,
                                                  (int)Math.Min(count - processed, buffer.Length));
                        hash.TransformBlock(buffer, 0, n, buffer, 0);
                        processed += n;
                    }
                    if (processed < count)
                    {
                        digest.Text = "Calculating…  " + ((int)(100.0 * processed / count)) + "%";
                        return;
                    }
                    timer.Stop();
                    hash.TransformFinalBlock(new byte[0], 0, 0);
                    digest.Text = BitConverter.ToString(hash.Hash).Replace("-", "").ToLowerInvariant();
                    digest.Focus();
                    digest.SelectAll();
                }
                catch (Exception ex)
                {
                    timer.Stop();
                    digest.Text = ex.Message;
                }
            };
            Shown += delegate
            {
                timer.Start();
            };
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Dispose();
                hash.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
