using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace ZeroXEdit
{
    internal sealed class TabStrip : Control
    {
        private readonly IList<EditorTab> tabs;
        private readonly Font tabFont = Theme.Ui(9, true);
        private readonly ToolTip tip = new ToolTip();
        private int first, current;
        private Point pointer = new Point(-1, -1);
        internal event Action<int> ActivateTab, CloseTab;
        internal event Action NewTab;
        internal TabStrip(IList<EditorTab> tabs)
        {
            this.tabs = tabs;
            Height = Theme.D(30);
            DoubleBuffered = true;
            BackColor = Theme.Tabs;
            AccessibleName = "Open files";
            Cursor = Cursors.Hand;
        }
        private int TabWidth
        {
            get {
                return Theme.D(152);
            }
        }
        private int Slots
        {
            get {
                int room = NewButton.Left - StartX;
                if (tabs.Count * (long)TabWidth > room) room -= Theme.D(28);
                return Math.Max(1, room / TabWidth);
            }
        }
        internal void RefreshTabs(int active)
        {
            current = active;
            first = Math.Max(0, Math.Min(first, tabs.Count - Slots));
            if (current < first)
                first = current;
            if (current >= first + Slots)
                first = current - Slots + 1;
            first = Math.Max(0, first);
            Invalidate();
        }
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (tabs != null)
                RefreshTabs(current);
        }
        private int VisibleCount
        {
            get {
                return Math.Min(Slots, tabs.Count - first);
            }
        }
        private int StartX
        {
            get {
                return Theme.D(4);
            }
        }
        private Rectangle NewButton { get { return new Rectangle(Width - Theme.D(32), 0, Theme.D(28), Height); } }
        private Rectangle MoreButton { get { return new Rectangle(NewButton.Left - Theme.D(28), 0, Theme.D(28), Height); } }
        private Rectangle CloseButton(int x)
        {
            return new Rectangle(x + TabWidth - Theme.D(27), 0, Theme.D(24), Height);
        }
        private void DrawButton(Graphics g, string glyph, Rectangle hit, int size)
        {
            if (hit.Contains(pointer))
                Theme.Round(g, Theme.Line, Rectangle.Inflate(hit, -Theme.D(1), -Theme.D(4)), Theme.D(3));
            int side = Theme.D(size);
            Theme.Glyph(g, glyph, Theme.Muted, new Rectangle(hit.X + (hit.Width - side) / 2, (Height - side) / 2, side, side));
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            Theme.Rule(g, Theme.Line, 0, Height - 1, Width, Height - 1);
            for (int i = 0; i < VisibleCount; i++)
            {
                int index = first + i, x = StartX + i * TabWidth;
                bool active = index == current;
                var area = new Rectangle(x, 0, TabWidth, Height - 1);
                if (active || area.Contains(pointer))
                {
                    Theme.Fill(g, active ? Theme.Paper : Theme.Surface, area);
                    if (active) Theme.Fill(g, Theme.Accent, new Rectangle(x, 0, TabWidth, Theme.D(3)));
                }
                Theme.Rule(g, Theme.Line, x + TabWidth - 1, 0, x + TabWidth - 1, Height - 1);
                Theme.Glyph(g, "file", active ? Theme.Accent : Theme.Muted,
                            new Rectangle(x + Theme.D(8), (Height - Theme.D(17)) / 2, Theme.D(17), Theme.D(17)));
                var doc = tabs[index].Document;
                Theme.Text(g, doc.Name, tabFont, active ? Theme.Ink : Theme.Muted,
                           new Rectangle(x + Theme.D(29), 1, TabWidth - Theme.D(72), Height - 1));
                if (doc.Dirty)
                {
                    using (var brush = new SolidBrush(Theme.Accent))
                        g.FillEllipse(brush, x + TabWidth - Theme.D(38), (Height - Theme.D(7)) / 2, Theme.D(7), Theme.D(7));
                }
                DrawButton(g, "close", CloseButton(x), 17);
            }
            DrawButton(g, "plus", NewButton, 18);
            if (tabs.Count > Slots)
                DrawButton(g, "down", MoreButton, 18);
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            pointer = e.Location;
            int local = e.X - StartX;
            int index = first + Math.Max(0, local) / TabWidth;
            string text = "";
            if (local >= 0 && index < first + VisibleCount)
                text = CloseButton(StartX + (index - first) * TabWidth).Contains(pointer)
                           ? "Close tab"
                           : tabs[index].Document.FilePath ?? tabs[index].Document.Name;
            else if (NewButton.Contains(pointer))
                text = "New file";
            else if (tabs.Count > Slots && MoreButton.Contains(pointer))
                text = "All open files";
            if (tip.GetToolTip(this) != text)
                tip.SetToolTip(this, text);
            Cursor = text.Length == 0 ? Cursors.Default : Cursors.Hand;
            Invalidate();
        }
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            pointer = new Point(-1, -1);
            Invalidate();
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int local = e.X - StartX;
            if (local < 0)
                return;
            int index = first + local / TabWidth;
            if (index < first + VisibleCount)
            {
                if (e.Button == MouseButtons.Middle ||
                    (e.Button == MouseButtons.Left && CloseButton(StartX + (index - first) * TabWidth).Contains(e.Location)))
                    CloseTab(index);
                else if (e.Button == MouseButtons.Left)
                    ActivateTab(index);
            }
            else if (e.Button == MouseButtons.Left && NewButton.Contains(e.Location))
                NewTab();
            else if (e.Button == MouseButtons.Left && tabs.Count > Slots && MoreButton.Contains(e.Location))
            {
                var menu = new ContextMenuStrip();
                for (int i = 0; i < tabs.Count; i++)
                {
                    int selected = i;
                    var entry = menu.Items.Add(tabs[i].Document.Name, null, delegate { ActivateTab(selected); });
                    ((ToolStripMenuItem)entry).Checked = i == current;
                }
                Theme.StyleMenu(menu);
                menu.Closed += delegate
                {
                    menu.Dispose();
                };
                menu.Show(this, new Point(e.X, Height));
            }
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                tip.Dispose();
                tabFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
