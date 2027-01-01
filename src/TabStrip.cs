using EditorIntegration;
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
        private readonly Timer edgeScroll = new Timer { Interval = 300 };
        private int first, current, wheelRemainder;
        private Point pointer = new Point(-1, -1);
        private EditorTab pressed;
        private Point origin;
        private bool dragging;
        private int insertion = -1, direction;
        internal event Action<int> ActivateTab, CloseTab;
        internal event Action<int, int> MoveTab;
        internal event Action NewTab;
        internal TabStrip(IList<EditorTab> tabs)
        {
            this.tabs = tabs;
            edgeScroll.Tick += delegate { ScrollTabs(direction, pointer); };
            SetStyle(ControlStyles.Selectable, false);
            Height = Theme.D(30);
            DoubleBuffered = true;
            BackColor = Theme.Tabs;
            AccessibleName = Ui.Text["Tabs.Open"];
            Cursor = Cursors.Hand;
        }
        private int TabWidth
        {
            get {
                return Theme.D(152);
            }
        }
        private bool Overflow { get { return tabs.Count * (long)TabWidth > NewButton.Left - StartX; } }
        private int Slots
        {
            get {
                int room = (Overflow ? LeftButton.Left : NewButton.Left) - StartX;
                return Math.Max(1, room / TabWidth);
            }
        }
        internal void RefreshTabs(int active, int? reveal = null)
        {
            CancelDrag();
            current = active;
            int visible = reveal ?? active;
            wheelRemainder = 0;
            first = Math.Max(0, Math.Min(first, tabs.Count - Slots));
            if (visible < first)
                first = visible;
            if (visible >= first + Slots)
                first = visible - Slots + 1;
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
        private Rectangle RightButton { get { return new Rectangle(MoreButton.Left - Theme.D(28), 0, Theme.D(28), Height); } }
        private Rectangle LeftButton { get { return new Rectangle(RightButton.Left - Theme.D(28), 0, Theme.D(28), Height); } }
        private bool CanScrollLeft { get { return first > 0; } }
        private bool CanScrollRight { get { return first + VisibleCount < tabs.Count; } }
        private Rectangle CloseButton(int x)
        {
            return new Rectangle(x + TabWidth - Theme.D(27), 0, Theme.D(24), Height);
        }
        private void DrawButton(Graphics g, string glyph, Rectangle hit, int size, bool enabled = true)
        {
            if (enabled && hit.Contains(pointer))
                Theme.Round(g, Theme.Line, Rectangle.Inflate(hit, -Theme.D(1), -Theme.D(4)), Theme.D(3));
            int side = Theme.D(size);
            Theme.Glyph(g, glyph, enabled ? Theme.Muted : Color.FromArgb(96, Theme.Muted),
                        new Rectangle(hit.X + (hit.Width - side) / 2, (Height - side) / 2, side, side));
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
                if (dragging && tabs[index] == pressed)
                    Theme.Fill(g, Color.FromArgb(110, BackColor), area);
            }
            if (insertion >= 0)
            {
                int x = StartX + (insertion - first) * TabWidth;
                Theme.Fill(g, Theme.Accent, new Rectangle(x - Theme.D(1), Theme.D(2), Theme.D(3), Height - Theme.D(4)));
            }
            DrawButton(g, "plus", NewButton, 18);
            if (Overflow)
            {
                DrawButton(g, "left", LeftButton, 18, CanScrollLeft);
                DrawButton(g, "right", RightButton, 18, CanScrollRight);
                DrawButton(g, "down", MoreButton, 18);
            }
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            UpdatePointer(e.Location);
        }
        private void UpdatePointer(Point location)
        {
            pointer = location;
            if (pressed != null && !dragging)
            {
                Size threshold = SystemInformation.DragSize;
                dragging = Math.Abs(pointer.X - origin.X) * 2 >= threshold.Width ||
                           Math.Abs(pointer.Y - origin.Y) * 2 >= threshold.Height;
            }
            if (dragging)
            {
                UpdateDrop();
                return;
            }
            int local = pointer.X - StartX;
            int index = first + Math.Max(0, local) / TabWidth;
            string text = "";
            if (local >= 0 && index < first + VisibleCount)
                text = CloseButton(StartX + (index - first) * TabWidth).Contains(pointer)
                           ? Ui.Text["Tabs.Close"]
                           : tabs[index].Document.FilePath ?? tabs[index].Document.Name;
            else if (NewButton.Contains(pointer))
                text = Ui.Text["Tabs.New"];
            else if (Overflow && LeftButton.Contains(pointer) && CanScrollLeft)
                text = Ui.Text["Tabs.Left"];
            else if (Overflow && RightButton.Contains(pointer) && CanScrollRight)
                text = Ui.Text["Tabs.Right"];
            else if (Overflow && MoreButton.Contains(pointer))
                text = Ui.Text["Tabs.All"];
            if (tip.GetToolTip(this) != text)
                tip.SetToolTip(this, text);
            Cursor = text.Length == 0 ? Cursors.Default : Cursors.Hand;
            Invalidate();
        }
        private void UpdateDrop()
        {
            insertion = -1;
            direction = 0;
            if (ClientRectangle.Contains(pointer) && pointer.X < (Overflow ? LeftButton.Left : NewButton.Left))
            {
                int x = Math.Max(0, pointer.X - StartX);
                insertion = first + Math.Min(VisibleCount, (x + TabWidth / 2) / TabWidth);
                if (x < Theme.D(20) && CanScrollLeft) direction = -1;
                if (x > VisibleCount * TabWidth - Theme.D(20) && CanScrollRight) direction = 1;
            }
            edgeScroll.Enabled = direction != 0;
            Cursor = insertion < 0 ? Cursors.No : Cursors.SizeWE;
            tip.SetToolTip(this, "");
            Invalidate();
        }
        internal bool CancelDrag()
        {
            if (pressed == null) return false;
            pressed = null;
            dragging = false;
            insertion = -1;
            edgeScroll.Stop();
            if (Capture) Capture = false;
            UpdatePointer(pointer);
            return true;
        }
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture) CancelDrag();
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (pressed == null || e.Button != MouseButtons.Left) return;
            UpdatePointer(e.Location);
            int from = tabs.IndexOf(pressed), gap = insertion;
            bool click = !dragging && ClientRectangle.Contains(e.Location);
            CancelDrag();
            if (from < 0) return;
            if (click) ActivateTab(from);
            else if (gap >= 0)
            {
                // Removing the source shifts all later insertion gaps one place left.
                int to = gap > from ? gap - 1 : gap;
                if (from != to) MoveTab(from, to);
                UpdatePointer(e.Location);
            }
        }
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            wheelRemainder = 0;
            pointer = new Point(-1, -1);
            if (dragging) UpdateDrop();
            Invalidate();
        }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (ScrollWheel(e.Location, e.Delta) && e is HandledMouseEventArgs)
                ((HandledMouseEventArgs)e).Handled = true;
            base.OnMouseWheel(e);
        }
        internal bool ScrollWheel(Point location, int delta)
        {
            if (!ClientRectangle.Contains(location))
                return false;
            if (!Overflow)
                return true;
            if (Math.Sign(delta) != Math.Sign(wheelRemainder))
                wheelRemainder = 0;
            wheelRemainder += delta;
            int steps = wheelRemainder / SystemInformation.MouseWheelScrollDelta;
            wheelRemainder %= SystemInformation.MouseWheelScrollDelta;
            if (steps != 0)
                ScrollTabs(-steps, location);
            return true;
        }
        private void ScrollTabs(int count, Point location)
        {
            first = Math.Max(0, Math.Min(first + count, tabs.Count - Slots));
            UpdatePointer(location);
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
                {
                    pressed = tabs[index];
                    origin = e.Location;
                    Capture = true;
                }
            }
            else if (e.Button == MouseButtons.Left && NewButton.Contains(e.Location))
                NewTab();
            else if (e.Button == MouseButtons.Left && Overflow && LeftButton.Contains(e.Location) && CanScrollLeft)
                ScrollTabs(-1, e.Location);
            else if (e.Button == MouseButtons.Left && Overflow && RightButton.Contains(e.Location) && CanScrollRight)
                ScrollTabs(1, e.Location);
            else if (e.Button == MouseButtons.Left && Overflow && MoreButton.Contains(e.Location))
            {
                var menu = CreateOpenFilesMenu();
                menu.Closed += delegate { menu.Dispose(); };
                menu.Show(this, new Point(e.X, Height));
            }
        }
        private ContextMenuStrip CreateOpenFilesMenu()
        {
            var menu = new ContextMenuStrip { ShowItemToolTips = true };
            for (int i = 0; i < tabs.Count; i++)
            {
                int selected = i;
                var doc = tabs[i].Document;
                var entry = new ToolStripMenuItem(doc.Name.Replace("&", "&&"), null, delegate { ActivateTab(selected); })
                {
                    Checked = i == current,
                    AutoToolTip = false,
                    ToolTipText = doc.FilePath ?? ""
                };
                menu.Items.Add(entry);
            }
            Theme.StyleMenu(menu);
            return menu;
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                edgeScroll.Dispose();
                tip.Dispose();
                tabFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
