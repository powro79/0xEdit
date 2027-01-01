using EditorIntegration;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace ZeroXEdit
{
    internal sealed class CompareDialog : Form
    {
        private readonly ComboBox left = new ComboBox(), right = new ComboBox();
        private readonly CheckBox aligned = new CheckBox { Text = Ui.Text["Compare.Align"], Checked = true,
            AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(12, 0, 0, 4) };
        private readonly ComparisonGrid grid = new ComparisonGrid { Dock = DockStyle.Fill };
        private readonly Label summary = new Label(), detail = new Label(), swatch = new Label();
        private readonly Button previous = new Button { Text = Ui.Text["Common.Previous"] }, next = new Button { Text = Ui.Text["Common.Next"] };
        private readonly Timer timer = new Timer { Interval = 15 };
        private readonly ToolTip tips = new ToolTip();
        private readonly List<BinaryDocument> diskFiles = new List<BinaryDocument>();
        private FileComparison comparison;
        private long range = -1;

        internal CompareDialog(IList<EditorTab> tabs, int active)
        {
            Text = Ui.Text["Compare.Title"] + " — 0xEdit";
            Font = Theme.Ui(9);
            BackColor = Theme.Paper;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimumSize = new Size(Theme.D(750), Theme.D(380));
            var area = Screen.PrimaryScreen.WorkingArea;
            Size = new Size(Math.Min(area.Width, Theme.D(1220)), Math.Min(area.Height, Theme.D(700)));

            var pickers = new TableLayoutPanel {
                Dock = DockStyle.Top, Height = Theme.D(66), ColumnCount = 2, RowCount = 1, BackColor = Theme.Paper
            };
            pickers.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            pickers.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            pickers.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            pickers.Controls.Add(Picker(Ui.Text["Compare.Left"], left), 0, 0);
            pickers.Controls.Add(Picker(Ui.Text["Compare.Right"], right), 1, 0);

            var footer = new Panel { Dock = DockStyle.Bottom, Height = Theme.D(56), BackColor = Theme.Surface };
            var close = new Button { Text = Ui.Text["Common.Close"], DialogResult = DialogResult.Cancel };
            CancelButton = close;
            summary.UseMnemonic = detail.UseMnemonic = false;
            detail.ForeColor = Theme.Muted;
            swatch.BackColor = ComparisonGrid.Pink;
            swatch.Bounds = Theme.Box(12, 14, 11, 11);
            tips.SetToolTip(swatch, Ui.Text["Compare.Difference"]);
            tips.SetToolTip(previous, Ui.Text["Compare.Previous"]);
            tips.SetToolTip(next, Ui.Text["Compare.Next"]);
            previous.Click += delegate { MoveRange(-1); };
            next.Click += delegate { MoveRange(1); };
            footer.Controls.AddRange(new Control[] { swatch, summary, detail, previous, next, close });
            EventHandler layout = delegate {
                int gap = Theme.D(6), h = Theme.D(30);
                int a = Theme.ButtonWidth(previous, 82), b = Theme.ButtonWidth(next, 68), c = Theme.ButtonWidth(close, 74);
                int x = ClientSize.Width - a - b - c - 2 * gap - Theme.D(21);
                int width = Math.Max(1, x - Theme.D(41));
                int line = Theme.D(20);
                Func<Label, int> height = label => Math.Max(line, TextRenderer.MeasureText(label.Text, label.Font,
                    new Size(width, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height);
                summary.SetBounds(Theme.D(31), Theme.D(8), width, height(summary));
                detail.SetBounds(summary.Left, summary.Bottom, width, height(detail));
                footer.Height = detail.Bottom + Theme.D(8);
                int y = (footer.Height - h) / 2;
                previous.SetBounds(x, y, a, h);
                next.SetBounds(previous.Right + gap, y, b, h);
                close.SetBounds(next.Right + Theme.D(15), y, c, h);
            };
            // Resize the docked row outside its own layout pass, including when
            // returning from a narrow window to a single line of detail.
            ClientSizeChanged += layout;
            summary.TextChanged += layout;
            detail.TextChanged += layout;
            Controls.Add(grid);
            Controls.Add(footer);
            Controls.Add(aligned);
            Controls.Add(pickers);
            layout(this, EventArgs.Empty);
            aligned.CheckedChanged += delegate { CompareSelection(); };

            foreach (var tab in tabs) AddChoice(tab.Document, false);
            if (active >= 0)
            {
                left.SelectedIndex = active;
                if (tabs.Count > 1) right.SelectedIndex = active == 0 ? 1 : active - 1;
            }
            left.SelectedIndexChanged += delegate { CompareSelection(); };
            right.SelectedIndexChanged += delegate { CompareSelection(); };
            grid.ReadError += ShowReadError;
            ForeColor = Theme.Ink;
            Theme.StyleInputs(this);
            timer.Tick += delegate { Scan(); };
            CompareSelection();
        }
        private Panel Picker(string name, ComboBox selector)
        {
            var panel = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
            var label = new Label { Text = name, ForeColor = Theme.Muted, Bounds = Theme.Box(12, 4, 150, 20) };
            selector.AccessibleName = name;
            selector.DropDownStyle = ComboBoxStyle.DropDownList;
            selector.DisplayMember = "Key";
            bool isLeft = selector == left;
            var browse = new Button { Text = Ui.Text["Common.Browse"],
                AccessibleName = Ui.Text[isLeft ? "Compare.LeftBrowse" : "Compare.RightBrowse"] };
            browse.Click += delegate {
                using (var dialog = new OpenFileDialog { Title = Ui.Text[isLeft ? "Compare.ChooseLeft" : "Compare.ChooseRight"],
                            Filter = Ui.Text["File.All"] + " (*.*)|*.*", RestoreDirectory = true })
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    try { OpenPath(selector, dialog.FileName); }
                    catch (Exception ex) { MessageBox.Show(this, ex.Message, Ui.Text["Compare.Open"], MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                }
            };
            panel.Controls.AddRange(new Control[] { label, selector, browse });
            panel.Resize += delegate {
                int margin = Theme.D(12), width = Theme.ButtonWidth(browse, 78);
                label.Width = Math.Max(1, panel.Width - 2 * margin);
                browse.SetBounds(panel.Width - margin - width, Theme.D(25), width, Theme.D(29));
                selector.SetBounds(margin, Theme.D(28), Math.Max(1, browse.Left - margin - Theme.D(7)), selector.PreferredHeight);
            };
            return panel;
        }
        private void AddChoice(BinaryDocument doc, bool disk)
        {
            string label = Ui.Text.Format(disk ? "Compare.Disk" : "Compare.Tab", Theme.Technical(doc.Name) + (doc.Dirty ? " *" : ""));
            if (doc.FilePath != null) label += "  —  " + Path.GetDirectoryName(doc.FilePath);
            var choice = new KeyValuePair<string, BinaryDocument>(label, doc);
            left.Items.Add(choice);
            right.Items.Add(choice);
        }
        private void OpenPath(ComboBox selector, string path)
        {
            string full = Path.GetFullPath(path);
            var doc = diskFiles.Find(d => string.Equals(d.FilePath, full, StringComparison.OrdinalIgnoreCase));
            if (doc == null)
            {
                doc = BinaryDocument.Open(full);
                diskFiles.Add(doc);
                AddChoice(doc, true);
            }
            for (int i = 0; i < selector.Items.Count; i++)
                if (((KeyValuePair<string, BinaryDocument>)selector.Items[i]).Value == doc)
                {
                    selector.SelectedIndex = i;
                    break;
                }
        }
        private static BinaryDocument SelectedFile(ComboBox selector)
        {
            return selector.SelectedIndex < 0 ? null : ((KeyValuePair<string, BinaryDocument>)selector.SelectedItem).Value;
        }
        private void CompareSelection()
        {
            timer.Stop();
            var a = SelectedFile(left);
            var b = SelectedFile(right);
            comparison = a == null || b == null ? null : aligned.Checked ? new AlignedComparison(a, b) : new FileComparison(a, b);
            range = -1;
            grid.Bind(comparison);
            tips.SetToolTip(left, a == null ? "" : (a.FilePath ?? a.Name) + "  ·  " + ByteTools.Size(a.Length));
            tips.SetToolTip(right, b == null ? "" : (b.FilePath ?? b.Name) + "  ·  " + ByteTools.Size(b.Length));
            UpdateStatus();
            if (comparison != null && !comparison.Complete) timer.Start();
        }
        private void Scan()
        {
            if (comparison == null) return;
            try
            {
                var elapsed = Stopwatch.StartNew();
                do { comparison.ScanBlock(); }
                while (!comparison.Complete && elapsed.ElapsedMilliseconds < 8);
                grid.UpdateScroll();
                if (comparison.Complete) timer.Stop();
                if (range < 0 && comparison.Ranges > 0)
                {
                    range = 0;
                    grid.Reveal(comparison.RangeStart(range));
                }
                UpdateStatus();
            }
            catch (IOException ex) { ShowReadError(ex); }
        }
        private void ShowReadError(IOException ex)
        {
            timer.Stop();
            comparison = null;
            grid.Bind(null);
            UpdateStatus();
            summary.Text = Ui.Text["Compare.Read"];
            detail.Text = ex.Message;
        }
        private void UpdateStatus()
        {
            swatch.Visible = comparison != null && comparison.DifferentBytes > 0;
            previous.Enabled = comparison != null && range >= 0 && (range > 0 || comparison.Complete);
            next.Enabled = comparison != null && range >= 0 && (range + 1 < comparison.Ranges || comparison.Complete);
            if (comparison == null) { summary.Text = detail.Text = ""; return; }
            long count = comparison.DifferentBytes;
            string difference = Ui.Text.Format("Compare.Count", count, comparison.Ranges);
            if (!comparison.Complete)
                summary.Text = comparison.ScanStatus + "  ·  " + difference;
            else
                summary.Text = count == 0 ? Ui.Text["Compare.Identical"] : difference;
            detail.Text = range < 0 ? "" : Ui.Text.Format("Compare.Range", range + 1,
                Theme.Technical(OffsetLabel(true)), Theme.Technical(OffsetLabel(false)));
            bool gap = range >= 0 && (comparison.FileOffset(grid.HighlightOffset, true) < 0 ||
                                      comparison.FileOffset(grid.HighlightOffset, false) < 0);
            if (gap || comparison.Left.Length != comparison.Right.Length)
                detail.Text += (range < 0 ? "" : "  ·  ") + Ui.Text["Compare.Gap"];
        }
        private string OffsetLabel(bool leftSide)
        {
            long offset = comparison.FileOffset(grid.HighlightOffset, leftSide);
            return offset < 0 ? "—" : "0x" + offset.ToString("X");
        }
        private void MoveRange(int delta)
        {
            if (comparison == null || comparison.Ranges == 0) return;
            long target = range + delta;
            if (target < 0) target = comparison.Complete ? comparison.Ranges - 1 : 0;
            if (target >= comparison.Ranges) target = comparison.Complete ? 0 : comparison.Ranges - 1;
            try
            {
                grid.Reveal(comparison.RangeStart(target));
                range = target;
                UpdateStatus();
                grid.Focus();
            }
            catch (IOException ex) { ShowReadError(ex); }
        }
        protected override bool ProcessCmdKey(ref Message msg, Keys key)
        {
            if (key == Keys.F7 || key == (Keys.Shift | Keys.F7))
            {
                MoveRange(key == Keys.F7 ? 1 : -1);
                return true;
            }
            return base.ProcessCmdKey(ref msg, key);
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Dispose();
                tips.Dispose();
                foreach (var doc in diskFiles) doc.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
