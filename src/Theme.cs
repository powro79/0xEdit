using EditorIntegration;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace ZeroXEdit
{
    internal static class Theme
    {
        internal static bool Dark;
        internal static Palette Current;
        internal static void Select(string name)
        {
            Current = Palette.Find(name);
            Dark = Current == null ? name == "Dark" : Current.Dark;
        }
        private static Color Rgb(int rgb) { return Color.FromArgb(unchecked((int)0xFF000000) | rgb); }
        private static Color Tone(int light, int dark)
        {
            return Color.FromArgb(unchecked((int)0xFF000000) | (Dark ? dark : light));
        }
        internal static Color Ink { get { return Current != null ? Rgb(Current.Ink) : Tone(0x302E3B, 0xF2EDF5); } }
        internal static Color Muted { get { return Current != null ? Rgb(Current.Muted) : Tone(0x61596B, 0xC8BDCE); } }
        internal static Color Faint { get { return Current != null ? Rgb(Current.Muted) : Tone(0x736A7B, 0xAC9EB8); } }
        internal static Color Line { get { return Current != null ? Rgb(Current.Outline) : Tone(0xD9CFDE, 0x554C61); } }
        internal static Color Paper { get { return Current != null ? Rgb(Current.Paper) : Tone(0xFFFCF6, 0x25232D); } }
        internal static Color Surface { get { return Current != null ? Rgb(Current.Surface) : Tone(0xF5F0F7, 0x2E2B37); } }
        internal static Color Tabs { get { return Current != null ? Rgb(Current.Tabs) : Tone(0xEBE2F3, 0x383141); } }
        internal static Color Accent { get { return Current != null ? Rgb(Current.Accent) : Tone(0x70538D, 0xD5BEEB); } }
        internal static Color AccentSoft { get { return Current != null ? Rgb(Current.Surface) : Tone(0xEBE1F4, 0x493D59); } }
        internal static Color Selection { get { return Current != null ? Rgb(Current.Selection) : Tone(0xD3BEE9, 0xB8A0D1); } }
        internal static Color SelectionInk { get { return Current != null ? Rgb(Current.SelectionInk) : Tone(0x392B49, 0x2B2038); } }
        internal static Color CurrentLine { get { return Current != null ? Rgb(Palette.Blend(Current.Paper, Current.Accent, 10)) : Tone(0xFBF0DF, 0x34303A); } }
        internal static Color Teal { get { return Current != null ? Rgb(Current.Accent) : Tone(0x31665E, 0xAADCCC); } }
        internal static Color StatusBar { get { return Current != null ? Rgb(Current.Rail) : Tone(0xDAEBE3, 0x2B3938); } }
        internal static Color StatusInk { get { return Current != null ? Rgb(Current.RailInk) : Tone(0x345448, 0xD3EBDD); } }
        internal static Color SavedDot { get { return Tone(0x46816A, 0x9CD4B6); } }
        internal static Color ModifiedDot { get { return Tone(0xA05E38, 0xF0B995); } }
        internal static Color Difference { get { return Tone(0xF4D6DF, 0x593E4D); } }
        internal static Color DifferenceInk { get { return Tone(0x753748, 0xF4CCD7); } }
        internal static Color ErrorInk { get { return Tone(0x893E48, 0xF9B8C2); } }
        internal static Color InspectorCard { get { return Current != null ? Rgb(Current.Surface) : Tone(0xE8DFF3, 0x40364E); } }
        internal static Color Chart { get { return Current != null ? Rgb(Current.Accent) : Tone(0xA992C3, 0xB7A1CA); } }
        internal static readonly Color Brand = Color.FromArgb(195, 181, 229), BrandInk = Color.FromArgb(71, 55, 95);
        internal static readonly ToolStripRenderer MenuRenderer = new ToolStripProfessionalRenderer(new MenuColors());
        private sealed class MenuColors : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground { get { return Paper; } }
            public override Color MenuStripGradientBegin { get { return Paper; } }
            public override Color MenuStripGradientEnd { get { return Paper; } }
            public override Color MenuItemSelected { get { return AccentSoft; } }
            public override Color MenuItemSelectedGradientBegin { get { return AccentSoft; } }
            public override Color MenuItemSelectedGradientEnd { get { return AccentSoft; } }
            public override Color MenuItemPressedGradientBegin { get { return Tabs; } }
            public override Color MenuItemPressedGradientMiddle { get { return Tabs; } }
            public override Color MenuItemPressedGradientEnd { get { return Tabs; } }
            public override Color MenuBorder { get { return Line; } }
            public override Color MenuItemBorder { get { return Line; } }
            public override Color CheckBackground { get { return AccentSoft; } }
            public override Color CheckSelectedBackground { get { return AccentSoft; } }
            public override Color ImageMarginGradientBegin { get { return Surface; } }
            public override Color ImageMarginGradientMiddle { get { return Surface; } }
            public override Color ImageMarginGradientEnd { get { return Surface; } }
        }
        internal static void StyleMenu(ToolStrip menu)
        {
            menu.RightToLeft = EditorIntegration.Ui.Language.RightToLeft ? RightToLeft.Yes : RightToLeft.No;
            menu.Renderer = MenuRenderer;
            menu.ForeColor = Ink;
            menu.BackColor = Paper;
            foreach (ToolStripMenuItem item in menu.Items.OfType<ToolStripMenuItem>())
            {
                item.ForeColor = Ink;
                if (item.HasDropDownItems) StyleMenu(item.DropDown);
            }
        }
        // Measure with the same GDI renderer as the Windows Forms controls.
        internal static int CaptionWidth(string text, Font font)
        {
            return TextRenderer.MeasureText(text, font, Size.Empty,
                TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine).Width;
        }

        internal static int ButtonWidth(Button button, int minimum)
        {
            return Math.Max(D(minimum), CaptionWidth(button.Text, button.Font) + D(20));
        }

        internal static void AlignActions(Form dialog, params Button[] buttons)
        {
            int gap = D(6), margin = D(18);
            foreach (var button in buttons)
                button.Width = Math.Max(button.Width, ButtonWidth(button, 80));
            int row = buttons.Sum(b => b.Width) + (buttons.Length - 1) * gap;
            if (dialog.ClientSize.Width < row + 2 * margin)
                dialog.ClientSize = new Size(row + 2 * margin, dialog.ClientSize.Height);
            int left = dialog.ClientSize.Width - row - margin;
            foreach (var button in buttons)
            {
                button.Left = left;
                left += button.Width + gap;
            }
        }

        internal static void StyleInputs(Control parent)
        {
            foreach (Control child in parent.Controls)
            {
                if (child is Label || child is ButtonBase || child is ComboBox)
                    child.RightToLeft = EditorIntegration.Ui.Language.RightToLeft ? RightToLeft.Yes : RightToLeft.No;
                if (child is TextBoxBase || child is ComboBox)
                {
                    child.BackColor = Paper;
                    child.ForeColor = Ink;
                    var list = child as ComboBox;
                    if (list != null && list.DropDownStyle == ComboBoxStyle.DropDownList)
                    {
                        list.DrawItem -= DrawChoice;
                        list.DrawMode = DrawMode.OwnerDrawFixed;
                        list.DrawItem += DrawChoice;
                    }
                }
                else if (child is Button && !(child is PaneCloseButton))
                {
                    var button = (Button)child;
                    button.FlatStyle = FlatStyle.Flat;
                    button.FlatAppearance.BorderColor = Line;
                    button.BackColor = Tabs;
                    button.ForeColor = Ink;
                }
                if (child.HasChildren) StyleInputs(child);
            }
        }
        private static void DrawChoice(object sender, DrawItemEventArgs e)
        {
            var list = (ComboBox)sender;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            Fill(e.Graphics, selected ? AccentSoft : Paper, e.Bounds);
            if (e.Index >= 0)
            {
                var bounds = e.Bounds;
                bounds.Inflate(-D(2), 0);
                var flags = list.RightToLeft == RightToLeft.Yes
                    ? TextFormatFlags.Right | TextFormatFlags.RightToLeft : TextFormatFlags.Left;
                Text(e.Graphics, list.GetItemText(list.Items[e.Index]), list.Font, Ink, bounds, flags);
            }
            if ((e.State & DrawItemState.Focus) != 0) e.DrawFocusRectangle();
        }
        private static float scale = 1;
        private static string uiFamily = "Segoe UI", monoFamily = "Consolas";
        internal static void Initialize()
        {
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96f;
            uiFamily = EditorIntegration.Ui.Language.Script == "Latn" ? AvailableFamily("Inter", uiFamily) : "Segoe UI";
            monoFamily = AvailableFamily("IBM Plex Mono", monoFamily);
        }
        private static string AvailableFamily(string preferred, string fallback)
        {
            using (var probe = new Font(preferred, 9))
                return string.Equals(probe.Name, preferred, StringComparison.OrdinalIgnoreCase) ? preferred : fallback;
        }
        internal static int D(float value)
        {
            return (int)Math.Round(value * scale);
        }
        // GDI can display the Unicode isolate marks as boxes. Use a scoped
        // LTR embedding for technical runs in native labels and dialogs.
        internal static string Technical(string value)
        {
            return EditorIntegration.Ui.Language.RightToLeft ? "\u202A" + value + "\u202C" : value;
        }
        internal static Font Ui(float size, bool bold = false)
        {
            return new Font(uiFamily, size, bold ? FontStyle.Bold : FontStyle.Regular);
        }
        internal static Font Mono(float size, bool bold = false)
        {
            return new Font(monoFamily, size, bold ? FontStyle.Bold : FontStyle.Regular);
        }
        internal static Rectangle Box(int x, int y, int w, int h)
        {
            return new Rectangle(D(x), D(y), D(w), D(h));
        }
        internal static void Text(Graphics g, string text, Font font, Color color, Rectangle rect,
                                  TextFormatFlags align = TextFormatFlags.Left)
        {
            TextRenderer.DrawText(g, text, font, rect, color,
                                  align | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix |
                                      TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                                      TextFormatFlags.EndEllipsis | TextFormatFlags.PreserveGraphicsClipping);
        }
        internal static void Fill(Graphics g, Color color, Rectangle r)
        {
            using (var brush = new SolidBrush(color)) g.FillRectangle(brush, r);
        }
        internal static void Rule(Graphics g, Color color, int x1, int y1, int x2, int y2)
        {
            using (var pen = new Pen(color)) g.DrawLine(pen, x1, y1, x2, y2);
        }
        internal static void Round(Graphics g, Color color, Rectangle rect, int radius)
        {
            int d = Math.Min(Math.Min(rect.Width, rect.Height), 2 * radius);
            if (d < 2)
            {
                Fill(g, color, rect);
                return;
            }
            using (var path = new GraphicsPath()) using (var brush = new SolidBrush(color))
            {
                path.AddArc(rect.Left, rect.Top, d, d, 180, 90);
                path.AddArc(rect.Right - d, rect.Top, d, d, 270, 90);
                path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
                path.AddArc(rect.Left, rect.Bottom - d, d, d, 90, 90);
                path.CloseFigure();
                g.FillPath(brush, path);
            }
        }
        internal static void Glyph(Graphics g, string name, Color color, Rectangle rect)
        {
            var state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(rect.X, rect.Y);
            g.ScaleTransform(rect.Width / 24f, rect.Height / 24f);
            using (var p = new Pen(color, 1.65f) { StartCap = LineCap.Round, EndCap = LineCap.Round,
                                                   LineJoin = LineJoin.Round })
            {
                Action<int, int, int, int> line = (x, y, a, b) => g.DrawLine(p, x, y, a, b);
                switch (name)
                {
                case "brand":
                    line(7, 6, 4, 12);
                    line(4, 12, 7, 18);
                    line(17, 6, 20, 12);
                    line(20, 12, 17, 18);
                    line(10, 17, 14, 7);
                    break;
                case "file":
                    g.DrawPolygon(p, new[] { new Point(5, 3), new Point(14, 3), new Point(19, 8), new Point(19, 21),
                                             new Point(5, 21) });
                    line(14, 3, 14, 8);
                    line(14, 8, 19, 8);
                    line(8, 13, 15, 13);
                    line(8, 16, 13, 16);
                    break;
                case "grid":
                    g.DrawRectangle(p, 3, 4, 18, 16);
                    line(3, 10, 21, 10);
                    line(10, 4, 10, 20);
                    break;
                case "close":
                    line(6, 6, 18, 18);
                    line(18, 6, 6, 18);
                    break;
                case "plus":
                    line(5, 12, 19, 12);
                    line(12, 5, 12, 19);
                    break;
                case "down":
                    line(6, 9, 12, 15);
                    line(12, 15, 18, 9);
                    break;
                case "left":
                    line(15, 6, 9, 12);
                    line(9, 12, 15, 18);
                    break;
                case "right":
                    line(9, 6, 15, 12);
                    line(15, 12, 9, 18);
                    break;
                }
            }
            g.Restore(state);
        }
    }

    internal sealed class PaneCloseButton : Button
    {
        private bool hover;
        internal PaneCloseButton(string name)
        {
            AccessibleName = name;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }
        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hover = true;
            Invalidate();
        }
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hover = false;
            Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent.BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (hover || Focused)
                Theme.Round(g, Theme.Tabs, ClientRectangle, Theme.D(5));
            int size = Theme.D(18);
            Theme.Glyph(g, "close", Enabled ? Theme.Ink : Theme.Faint,
                        new Rectangle((Width - size) / 2, (Height - size) / 2, size, size));
            if (Focused && ShowFocusCues)
                ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -2, -2), Theme.Ink, Theme.Surface);
        }
    }
}
