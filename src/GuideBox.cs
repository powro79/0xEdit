using System;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace ZeroXEdit
{
    internal sealed class GuideBox : TextBox
    {
        internal static readonly Regex TechnicalRun = new Regex(@"Ctrl\+(?:Shift\+)?[A-Z]|Shift\+F7|SHA-256|49 44 \?\? 00");

        internal static string Display(string body)
        {
            // The native EDIT control may wrap at + and reorder the remainder in
            // an RTL paragraph. It supports the zero-width no-break space here.
            return TechnicalRun.Replace(body, m => m.Value.Replace("+", "\uFEFF+\uFEFF")
                .Replace("-", "\uFEFF-\uFEFF").Replace(" ", "\u00A0"));
        }

        internal static string PlainText(string text)
        {
            return text.Replace("\uFEFF", "").Replace("\u202A", "").Replace("\u202C", "").Replace('\u00A0', ' ');
        }

        private void CopySelection()
        {
            string text = PlainText(SelectedText);
            if (text.Length == 0) return;
            try { Clipboard.SetText(text); }
            catch (ExternalException) { System.Media.SystemSounds.Beep.Play(); }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keys)
        {
            if (keys != (Keys.Control | Keys.C) && keys != (Keys.Control | Keys.Insert))
                return base.ProcessCmdKey(ref msg, keys);
            CopySelection();
            return true;
        }

        protected override void WndProc(ref Message msg)
        {
            const int WM_COPY = 0x0301;
            if (msg.Msg == WM_COPY) CopySelection();
            else base.WndProc(ref msg);
        }
    }
}
