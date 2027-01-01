using EditorIntegration;
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ZeroXEdit
{
    internal static partial class Tests
    {
        private static string Identify(Control c)
        {
            return c.GetType().Name + " " + (c.AccessibleName ?? c.Text).Split('\r', '\n')[0];
        }

        private static void Fits(string name, string text, Font font, int width, int height, bool wrap)
        {
            if (string.IsNullOrEmpty(text)) return;
            var flags = TextFormatFlags.NoPrefix | (wrap ? TextFormatFlags.WordBreak :
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            var need = TextRenderer.MeasureText(text, font,
                new Size(wrap ? Math.Max(1, width) : int.MaxValue, int.MaxValue), flags);
            Verify(need.Width <= width && need.Height <= height,
                string.Format("{0} needs {1}x{2}, has {3}x{4}: {5}", name, need.Width, need.Height, width, height, text));
        }

        private static void InspectLayout(Control panel)
        {
            var visible = panel.Controls.Cast<Control>().Where(c => c.Visible).ToArray();
            foreach (Control c in visible)
            {
                Verify(panel.DisplayRectangle.Contains(c.Bounds) && c.Width > 0 && c.Height > 0,
                       Identify(c) + " outside " + panel.GetType().Name + " " + c.Bounds + " vs " + panel.DisplayRectangle);
                foreach (Control peer in visible.TakeWhile(item => item != c))
                    Verify(!peer.Bounds.IntersectsWith(c.Bounds), "overlap " + Identify(c) + " and " + Identify(peer));
                var label = c as Label;
                if (label != null && !label.AutoSize)
                    Fits("label", label.Text, c.Font, c.ClientSize.Width, c.ClientSize.Height, !label.AutoEllipsis);
                if (c is ButtonBase && !(c is PaneCloseButton))
                    Fits("action", c.Text, c.Font, c.Width - Theme.D(c is CheckBox ? 18 : 10), c.Height, false);
                var combo = c as ComboBox;
                if (combo != null)
                {
                    int width = combo.Width - SystemInformation.VerticalScrollBarWidth - Theme.D(6);
                    foreach (var item in combo.Items)
                        Fits("selector", combo.GetItemText(item), combo.Font, width, combo.ItemHeight, false);
                }
                if (c is TextBox && !((TextBox)c).Multiline)
                    Verify(c.RightToLeft == RightToLeft.No, "Unexpected RTL data input");
                if (c.HasChildren) InspectLayout(c);
            }
        }

        private static void CheckMenus(ToolStrip strip)
        {
            Verify(strip.RightToLeft == (Ui.Language.RightToLeft ? RightToLeft.Yes : RightToLeft.No), "Menu direction");
            var size = strip.GetPreferredSize(Size.Empty);
            Verify(size.Width <= Screen.PrimaryScreen.WorkingArea.Width, "Menu exceeds the screen width");
            if (strip is MenuStrip)
                Verify(strip.Items.Count == 5 && strip.Items.Cast<ToolStripItem>().All(item =>
                    item.Visible && strip.ClientRectangle.Contains(item.Bounds)), "Hidden or clipped main menu");
            foreach (var item in strip.Items.OfType<ToolStripMenuItem>())
            {
                Verify(item.GetPreferredSize(Size.Empty).Width <= size.Width, "Menu item too wide: " + item.Text);
                if (item.HasDropDownItems) CheckMenus(item.DropDown);
            }
        }

        private static void InspectEditor(MainForm form, EditorTab tab)
        {
            var grid = Field<HexView>(form, "grid");
            var inspector = Field<Inspector>(form, "inspector");
            var status = Field<Panel>(form, "status");
            var columns = Field<ComboBox>(form, "columns");
            var rtl = Ui.Language.RightToLeft ? RightToLeft.Yes : RightToLeft.No;
            Verify(grid.RightToLeft == RightToLeft.No && Field<TabStrip>(form, "strip").RightToLeft == RightToLeft.No &&
                   columns.RightToLeft == rtl && Field<Label>(form, "findMessage").RightToLeft == rtl,
                   "Technical and localized directions");
            Verify(grid.Height > Theme.D(80) && tab.Start == 1 && tab.Selected == 3, "Byte viewport and selection");
            Verify((int)Invoke(grid, "HexX", 0) < (int)Invoke(grid, "HexX", 1) &&
                   (int)Invoke(grid, "HexX", 15) < (int)Invoke(grid, "AsciiX", 0), "Column order");
            Fits("view", Ui.Text["Hex.View"], Field<Font>(form, "heading"), columns.Left - Theme.D(45), Theme.D(36), false);
            var mono = Field<Font>(form, "monoStatus");
            int state = TextRenderer.MeasureText(status.AccessibleName, Field<Font>(form, "statusFont")).Width + Theme.D(8);
            int modes = TextRenderer.MeasureText(Field<string>(form, "statusModes"), mono, Size.Empty,
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
            bool stacked = status.Height > Theme.D(26);
            Fits("status", Field<string>(form, "statusMetrics"), mono,
                stacked ? status.Width - Theme.D(24) : status.Width - state - modes - Theme.D(58),
                stacked ? status.Height / 2 : status.Height, false);
            if (!inspector.Visible) return;
            int w = inspector.ClientSize.Width;
            Verify(Field<ComboBox>(inspector, "order").RightToLeft == rtl, "Byte order selector direction");
            var title = Field<Font>(inspector, "title");
            Fits("inspector", Ui.Text["Hex.Inspector"], title, w - Theme.D(52), Theme.D(36), false);
            Fits("chart", Ui.Text["Inspector.Distribution"], title, w - Theme.D(36), Theme.D(32), false);
            Fits("current", Ui.Text["Inspector.Current"], Field<Font>(inspector, "caption"), w - Theme.D(56), Theme.D(20), false);
            Fits("order", Ui.Text["Inspector.Order"], Field<Font>(inspector, "label"), w - Theme.D(36), Theme.D(23), false);
            Fits("total", Ui.Text.Count("Hex.Bytes", tab.Document.Length), Field<Font>(inspector, "label"), w - Theme.D(36), Theme.D(21), false);
            var order = Field<ComboBox>(inspector, "order");
            var before = Field<int[]>(inspector, "bins").ToArray();
            order.SelectedIndex = 1;
            Verify(inspector.BigEndian && Field<string[]>(inspector, "values")[2] == "20558" &&
                   Field<int[]>(inspector, "bins").SequenceEqual(before) && before.Sum() == tab.Document.Length,
                   "Big endian value and distribution");
            order.SelectedIndex = 0;
            Verify(Field<string[]>(inspector, "values")[2] == "20048", "Little endian value");
        }
    }
}
