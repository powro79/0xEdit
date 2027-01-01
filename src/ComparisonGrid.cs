using EditorIntegration;
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace ZeroXEdit
{
    // One viewport keeps the file offsets aligned, including past the end of the shorter file.
    internal sealed class ComparisonGrid : Control
    {
        internal static Color Pink { get { return Theme.Difference; } }
        private readonly Font mono = Theme.Mono(10), small = Theme.Mono(9), header = Theme.Ui(8, true);
        private readonly VScrollBar scroll = new VScrollBar { Dock = DockStyle.Right, TabStop = false };
        private FileComparison comparison;
        private readonly int headerWidth;
        private int columns = 8;
        private long topRow;
        private bool syncing;
        internal long HighlightOffset { get; private set; }
        internal event Action<IOException> ReadError;

        internal ComparisonGrid()
        {
            SetStyle(ControlStyles.Selectable | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer, true);
            TabStop = true;
            BackColor = Theme.Paper;
            AccessibleName = Ui.Text["Compare.Accessible"];
            headerWidth = Theme.CaptionWidth(Ui.Text["Hex.Header"], header) + Theme.D(8);
            Controls.Add(scroll);
            scroll.ValueChanged += delegate {
                if (syncing) return;
                long max = MaxTopRow;
                topRow = max <= ScrollLimit ? scroll.Value : (long)Math.Round((decimal)scroll.Value * max / ScrollLimit);
                Invalidate();
            };
        }
        private const int ScrollLimit = 1000000000;
        private int Gutter
        {
            get { return Math.Max(headerWidth, Theme.D(comparison != null && comparison.Length > uint.MaxValue ? 153 : 91)); }
        }
        private int RowHeight { get { return Math.Max(Theme.D(24), mono.Height + Theme.D(3)); } }
        private int HeaderHeight { get { return Theme.D(33); } }
        private int Half { get { return (ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 2 * Gutter) / 2; } }
        private int PageRows { get { return Math.Max(1, (ClientSize.Height - HeaderHeight) / RowHeight); } }
        private long MaxTopRow
        {
            get { return comparison == null || comparison.DisplayLength == 0 ? 0 :
                Math.Max(0, (comparison.DisplayLength - 1) / columns + 1 - PageRows); }
        }
        internal void Bind(FileComparison value)
        {
            comparison = value;
            topRow = 0;
            HighlightOffset = -1;
            UpdateScroll();
        }
        internal void Reveal(long offset)
        {
            HighlightOffset = offset;
            long row = offset / columns;
            if (row < topRow || row >= topRow + PageRows)
                topRow = Math.Max(0, row - PageRows / 3);
            UpdateScroll();
        }
        internal void UpdateScroll()
        {
            long first = topRow * columns;
            columns = Half >= Theme.D(537) ? 16 : 8;
            topRow = Math.Min(MaxTopRow, first / columns);
            syncing = true;
            try
            {
                long max = MaxTopRow;
                scroll.Visible = max > 0;
                scroll.Maximum = (int)Math.Min(ScrollLimit, max) + PageRows - 1;
                scroll.LargeChange = PageRows;
                scroll.Value = max <= ScrollLimit ? (int)topRow : (int)Math.Round((decimal)topRow * ScrollLimit / max);
            }
            finally { syncing = false; }
            Invalidate();
        }
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (scroll != null && mono != null) UpdateScroll();
        }
        private void ScrollRows(long row)
        {
            topRow = Math.Max(0, Math.Min(MaxTopRow, row));
            UpdateScroll();
        }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); Focus(); }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            int lines = SystemInformation.MouseWheelScrollLines;
            ScrollRows(topRow - (long)Math.Sign(e.Delta) * Math.Max(1, Math.Abs(e.Delta) / 120) * (lines < 0 ? PageRows : lines));
        }
        protected override bool ProcessCmdKey(ref Message msg, Keys key)
        {
            switch (key)
            {
                case Keys.Up: ScrollRows(topRow - 1); break;
                case Keys.Down: ScrollRows(topRow + 1); break;
                case Keys.PageUp: ScrollRows(topRow - PageRows); break;
                case Keys.PageDown: ScrollRows(topRow + PageRows); break;
                case Keys.Home: case Keys.Control | Keys.Home: ScrollRows(0); break;
                case Keys.End: case Keys.Control | Keys.End: ScrollRows(MaxTopRow); break;
                default: return base.ProcessCmdKey(ref msg, key);
            }
            return true;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.Clear(BackColor);
            if (comparison == null)
            {
                Theme.Text(g, Ui.Text["Compare.Choose"], Font, Theme.Muted, ClientRectangle, TextFormatFlags.HorizontalCenter);
                return;
            }
            int rows = Math.Max(0, (Height - HeaderHeight + RowHeight - 1) / RowHeight);
            long first = topRow * columns;
            short[] a, b;
            try
            {
                a = comparison.ReadCells(first, rows * columns, true);
                b = comparison.ReadCells(first, rows * columns, false);
            }
            catch (IOException ex) { if (ReadError != null) ReadError(ex); return; }

            Theme.Fill(g, Theme.Surface, new Rectangle(0, 0, Width, HeaderHeight));
            DrawOffsets(g, 0, first, a, true);
            DrawOffsets(g, Half + Gutter, first, b, false);
            DrawSide(g, Gutter, a, b, first);
            DrawSide(g, Half + 2 * Gutter, b, a, first);
            Theme.Rule(g, Theme.Line, 0, HeaderHeight - 1, Width, HeaderHeight - 1);
            Theme.Rule(g, Theme.Line, Gutter, 0, Gutter, Height);
            Theme.Rule(g, Theme.Line, Gutter + Half, 0, Gutter + Half, Height);
        }
        private void DrawOffsets(Graphics g, int x, long first, short[] cells, bool leftSide)
        {
            Theme.Fill(g, Theme.Surface, new Rectangle(x, 0, Gutter, Height));
            Theme.Text(g, Ui.Text["Hex.Header"], header, Theme.Muted,
                new Rectangle(x + Theme.D(6), 0, Gutter - Theme.D(8), HeaderHeight));
            for (int i = 0; i < cells.Length; i += columns)
            {
                int j = i;
                int end = Math.Min(i + columns, cells.Length);
                while (j < end && cells[j] < 0) j++;
                string label = j == end ? "—" : comparison.FileOffset(first + j, leftSide)
                    .ToString(comparison.Length > uint.MaxValue ? "X16" : "X8");
                Theme.Text(g, label, small, Theme.Muted, new Rectangle(x + Theme.D(6),
                    HeaderHeight + i / columns * RowHeight, Gutter - Theme.D(8), RowHeight));
            }
        }

        private void DrawSide(Graphics g, int origin, short[] data, short[] other, long first)
        {
            int asciiPitch = Theme.D(9), asciiX = origin + Half - Theme.D(7) - columns * asciiPitch;
            int hexX = origin + Theme.D(9), pitch = Math.Min(Theme.D(32), (asciiX - Theme.D(8) - hexX) / columns);
            for (int c = 0; c < columns; c++)
                Theme.Text(g, c.ToString("X2"), small, Theme.Muted, new Rectangle(hexX + c * pitch, 0, pitch, HeaderHeight));
            Theme.Text(g, "ASCII", header, Theme.Teal, new Rectangle(asciiX, 0, columns * asciiPitch, HeaderHeight));
            int count = Math.Max(data.Length, other.Length);
            for (int i = 0; i < count; i++)
            {
                int col = i % columns, y = HeaderHeight + i / columns * RowHeight;
                var hex = new Rectangle(hexX + col * pitch, y, pitch, RowHeight);
                var ascii = new Rectangle(asciiX + col * asciiPitch, y, asciiPitch, RowHeight);
                bool missing = data[i] < 0;
                bool changed = missing || data[i] != other[i];
                if (changed)
                {
                    Theme.Fill(g, Pink, new Rectangle(hex.X - 2, y + 1, pitch, RowHeight - 2));
                    Theme.Fill(g, Pink, new Rectangle(ascii.X, y + 1, asciiPitch, RowHeight - 2));
                    if (first + i == HighlightOffset)
                    {
                        Theme.Fill(g, Theme.DifferenceInk, new Rectangle(hex.X - 2, hex.Bottom - Theme.D(3), pitch, Theme.D(2)));
                        Theme.Fill(g, Theme.DifferenceInk, new Rectangle(ascii.X, ascii.Bottom - Theme.D(3), asciiPitch, Theme.D(2)));
                    }
                }
                byte value = missing ? (byte)0 : (byte)data[i];
                bool printable = value >= 32 && value <= 126;
                Theme.Text(g, missing ? "--" : value.ToString("X2"), mono, changed ? Theme.DifferenceInk : Theme.Ink, hex);
                Theme.Text(g, missing ? "–" : printable ? ((char)value).ToString() : "·", mono,
                           changed ? Theme.DifferenceInk : printable ? Theme.Teal : Theme.Faint, ascii);
            }
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing) { mono.Dispose(); small.Dispose(); header.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
