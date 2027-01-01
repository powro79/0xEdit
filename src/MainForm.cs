using EditorIntegration;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

namespace ZeroXEdit
{
    internal sealed class MainForm : Form, IMessageFilter
    {
        private readonly List<EditorTab> tabs = new List<EditorTab>();
        private readonly Queue<string[]> externalFiles = new Queue<string[]>();
        private readonly HexView grid = new HexView();
        private readonly Inspector inspector = new Inspector();
        private readonly TabStrip strip;
        private readonly Panel brand = new Panel(), workspace = new Panel(),
                               editor = new Panel(), viewHeader = new Panel(), findBar = new Panel(),
                               status = new Panel();
        private readonly MenuStrip menu = new MenuStrip();
        private readonly ToolTip tips = new ToolTip();
        private readonly Font wordmark = Theme.Ui(12, true), heading = Theme.Ui(10, true), statusFont = Theme.Ui(9),
                              monoStatus = Theme.Mono(9);
        private readonly TextBox query = new TextBox(), replacement = new TextBox();
        private readonly CheckBox replaceMode = new CheckBox();
        private readonly ComboBox findType = new ComboBox(), columns = new ComboBox();
        private readonly Label findMessage = new Label(), emptyHint = new Label();
        private readonly Timer searchTimer = new Timer();
        private readonly Dictionary<string, ToolStripMenuItem> commands = new Dictionary<string, ToolStripMenuItem>();
        private string statusMetrics, statusModes;
        private int active = -1, untitled, patternLength;
        private bool showInspector = true;
        private bool modal, openingExternalFiles;
        private PatternSearch search;
        private byte[] pendingReplacement;
        private BinaryDocument.ReplaceAllOperation bulkReplace;
        private enum SearchAction { FindNext, FindPrevious, ReplaceNext, ReplaceAll }
        private EditorTab Tab
        {
            get {
                return active < 0 ? null : tabs[active];
            }
        }

        internal MainForm(string[] paths)
        {
            AutoScaleMode = AutoScaleMode.None;
            Font = Theme.Ui(9);
            BackColor = Theme.Paper;
            Text = "0xEdit";
            StartPosition = FormStartPosition.CenterScreen;
            DoubleBuffered = true;
            MinimumSize = new Size(Theme.D(720), Theme.D(480));
            var screen = Screen.PrimaryScreen.WorkingArea;
            Size = new Size(Math.Min(screen.Width, Theme.D(1240)), Math.Min(screen.Height, Theme.D(832)));
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            AllowDrop = true;
            strip = new TabStrip(tabs);
            strip.NewTab += NewFile;
            strip.CloseTab += CloseTab;
            strip.ActivateTab += Activate;
            strip.MoveTab += MoveTab;
            Deactivate += delegate { strip.CancelDrag(); };
            BuildMenus();
            BuildWorkspace();
            BuildFind();
            BuildStatus();
            RefreshLabels();
            brand.Dock = strip.Dock = DockStyle.Top;
            status.Dock = DockStyle.Bottom;
            workspace.Dock = DockStyle.Fill;
            Controls.Add(workspace);
            Controls.Add(status);
            Controls.Add(strip);
            Controls.Add(brand);
            ApplyPalette();
            grid.ViewChanged += RefreshUI;
            grid.BytesChanged += delegate
            {
                ResetFind();
                inspector.RefreshDocument(Tab);
            };
            searchTimer.Interval = 15;
            searchTimer.Tick += delegate
            {
                SearchTick();
            };
            Application.EnterThreadModal += PauseSearch;
            Application.LeaveThreadModal += ResumeSearch;
            Application.AddMessageFilter(this);
            DragEnter += delegate(object sender, DragEventArgs e)
            {
                if (e.Data.GetDataPresent(DataFormats.FileDrop))
                    e.Effect = DragDropEffects.Copy;
            };
            DragDrop += delegate(object sender, DragEventArgs e)
            {
                OpenPaths((string[])e.Data.GetData(DataFormats.FileDrop));
            };
            UpdateDocumentAvailability();
            OpenPaths(paths);
            Shown += delegate
            {
                LayoutInspector();
                if (Tab != null)
                    grid.Focus();
            };
        }
        private void BuildMenus()
        {
            brand.Height = Theme.D(32);
            brand.BackColor = Theme.Paper;
            brand.Paint += delegate(object s, PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Theme.Round(g, Theme.Brand, Theme.Box(9, 5, 21, 21), Theme.D(4));
                Theme.Glyph(g, "brand", Theme.BrandInk, Theme.Box(10, 6, 19, 19));
                Theme.Text(g, "0xEdit", wordmark, Theme.Ink, Theme.Box(36, 0, 55, 32));
                Theme.Rule(g, Theme.Line, Theme.D(93), Theme.D(8), Theme.D(93), Theme.D(24));
                Theme.Rule(g, Theme.Line, 0, brand.Height - 1, brand.Width, brand.Height - 1);
            };
            menu.Dock = DockStyle.None;
            menu.AutoSize = true;
            menu.Padding = Padding.Empty;
            menu.Font = Theme.Ui(9);
            menu.BackColor = Theme.Paper;
            menu.ForeColor = Theme.Ink;
            menu.RenderMode = ToolStripRenderMode.System;
            brand.Controls.Add(menu);
            brand.Layout += delegate { menu.Location = new Point(Theme.D(98), (brand.Height - menu.Height) / 2); };
            MainMenuStrip = menu;
            PopulateMenus();
        }

        private void PopulateMenus()
        {
            menu.RightToLeft = Ui.Language.RightToLeft ? RightToLeft.Yes : RightToLeft.No;
            var file = AddMenu(Ui.Access(Ui.Text["Menu.File"], 'F', '&'));
            var edit = AddMenu(Ui.Access(Ui.Text["Menu.Edit"], 'E', '&'));
            var searchMenu = AddMenu(Ui.Access(Ui.Text["Menu.Search"], 'S', '&'));
            var view = AddMenu(Ui.Access(Ui.Text["Menu.View"], 'V', '&'));
            var help = AddMenu(Ui.Access(Ui.Text["Menu.Help"], 'H', '&'));
            Item(file, "new", Ui.Access(Ui.Text["File.New"], 'N', '&'), "Ctrl+N", NewFile);
            Item(file, "open", Ui.Access(Ui.Text["File.Open"], 'O', '&'), "Ctrl+O", OpenDialog);
            var recent = new ToolStripMenuItem(Ui.Text["File.Recent"]);
            file.DropDownItems.Add(recent);
            recent.DropDownItems.Add(Ui.Text["File.ClearHistory"]);
            recent.DropDownOpening += delegate { PopulateRecent(recent); };
            if (PackageIdentity.Family == null)
            {
                var explorer = new ToolStripMenuItem(Ui.Text["File.Explorer"]);
                file.DropDownItems.Add(explorer);
                var integration = new ExplorerCommand("0xEdit");
                Item(explorer, "register", Ui.Text["Explorer.Add"], "", () => SetExplorer(integration, true));
                Item(explorer, "unregister", Ui.Text["Explorer.Remove"], "", () => SetExplorer(integration, false));
                explorer.DropDownOpening += delegate {
                    commands["register"].Enabled = !integration.PointsHere;
                    commands["unregister"].Enabled = integration.Registered;
                };
            }
            Item(file, "compare", Ui.Access(Ui.Text["Compare.Title"] + "…", 'm', '&'), "Ctrl+Shift+C", CompareFiles);
            Item(file, "example", Ui.Access(Ui.Text["File.Example"], 'e', '&'), "", OpenExample);
            Sep(file);
            Item(file, "save", Ui.Access(Ui.Text["File.Save"], 'S', '&'), "Ctrl+S", () => Save(Tab, false));
            Item(file, "saveas", Ui.Access(Ui.Text["File.SaveAs"], 'a', '&'), "Ctrl+Shift+S", () => Save(Tab, true));
            Item(file, "export", Ui.Access(Ui.Text["File.SaveSelectionAs"], 'l', '&'), "", ExportSelection);
            Sep(file);
            Item(file, "close", Ui.Access(Ui.Text["Tabs.Close"], 'C', '&'), "Ctrl+W", () => CloseTab(active));
            Item(file, "exit", Ui.Access(Ui.Text["File.Exit"], 'x', '&'), "Alt+F4", Close);
            Item(edit, "undo", Ui.Access(Ui.Text["Edit.Undo"], 'U', '&'), "Ctrl+Z", () => grid.History(false));
            Item(edit, "redo", Ui.Access(Ui.Text["Edit.Redo"], 'R', '&'), "Ctrl+Y", () => grid.History(true));
            Sep(edit);
            Item(edit, "cut", Ui.Access(Ui.Text["Edit.Cut"], 't', '&'), "Ctrl+X", () => Copy(true));
            Item(edit, "copy", Ui.Access(Ui.Text["Edit.Copy"], 'C', '&'), "Ctrl+C", () => Copy(false));
            Item(edit, "paste", Ui.Access(Ui.Text["Edit.Paste"], 'P', '&'), "Ctrl+V", Paste);
            Item(edit, "delete", Ui.Access(Ui.Text["Edit.Delete"], 'D', '&'), "Del", () => grid.Delete(false));
            Sep(edit);
            Item(edit, "all", Ui.Access(Ui.Text["Edit.SelectAll"], 'a', '&'), "Ctrl+A", () => grid.SelectRange(0, Tab.Document.Length));
            Item(edit, "block", Ui.Access(Ui.Text["Hex.Block"] + "…", 'b', '&'), "Ctrl+E", SelectBlock);
            Item(edit, "fill", Ui.Access(Ui.Text["Hex.Fill"] + "…", 'F', '&'), "Ctrl+Shift+F", FillSelection);
            Item(edit, "mode", Ui.Access(Ui.Text["Edit.InsertMode"], 'I', '&'), "Ins", () => { grid.ToggleInsert(); grid.Focus(); });
            Item(searchMenu, "find", Ui.Access(Ui.Text["Search.Find"] + "…", 'F', '&'), "Ctrl+F", () => ShowFind(false));
            Item(searchMenu, "replace", Ui.Access(Ui.Text["Search.Replace"] + "…", 'R', '&'), "Ctrl+H", () => ShowFind(true));
            Item(searchMenu, "next", Ui.Access(Ui.Text["Search.Next"], 'n', '&'), "F3", () => RunSearch(SearchAction.FindNext));
            Item(searchMenu, "prev", Ui.Access(Ui.Text["Search.Previous"], 'p', '&'), "Shift+F3", () => RunSearch(SearchAction.FindPrevious));
            Sep(searchMenu);
            Item(searchMenu, "goto", Ui.Access(Ui.Text["Hex.GoTo"] + "…", 'G', '&'), "Ctrl+G", GoTo);
            Item(view, "hash", Ui.Access(Ui.Text["Hex.Calculate"], '2', '&'), "",
                 () =>
                 { using (var dialog = new HashDialog(Tab)) dialog.ShowDialog(this); });
            Sep(view);
            Item(view, "inspector", Ui.Access(Ui.Text["Hex.Inspector"], 'i', '&'), "", ToggleInspector);
            var language = new ToolStripMenuItem(Ui.Text["Language.Menu"]);
            view.DropDownItems.Add(language);
            AddLanguage(language, null);
            Sep(language);
            foreach (var locale in UiLocale.All) AddLanguage(language, locale);
            var themes = new ToolStripMenuItem(Ui.Text["Theme.Title"]);
            view.DropDownItems.Add(themes);
            Item(themes, "light", Ui.ThemeName("Light"), "", () => SelectTheme("Light"));
            Item(themes, "dark", Ui.ThemeName("Dark"), "", () => SelectTheme("Dark"));
            Sep(themes);
            foreach (var group in Palette.All.GroupBy(p => p.Group))
            {
                var category = new ToolStripMenuItem(Ui.ThemeName(group.Key));
                themes.DropDownItems.Add(category);
                foreach (var palette in group)
                {
                    string name = palette.Name;
                    Item(category, name, Ui.ThemeName(name).Replace("&", "&&"), "", () => SelectTheme(name));
                }
            }
            Item(view, "nexttab", Ui.Access(Ui.Text["Tabs.Next"], 'N', '&'), "Ctrl+Tab", () => Cycle(1));
            Item(view, "prevtab", Ui.Access(Ui.Text["Tabs.Previous"], 'P', '&'), "Ctrl+Shift+Tab", () => Cycle(-1));
            var guide = new UserGuide(Ui.Language);
            Item(help, "guide", guide.Title, "", () => ShowGuide(guide));
            Item(help, "about", Ui.Access(Ui.Text.Format("Common.About", "0xEdit"), 'A', '&'), "",
                 () => { using (var dialog = new AboutDialog(Icon)) dialog.ShowDialog(this); });
        }
        private void AddLanguage(ToolStripMenuItem parent, UiLocale locale)
        {
            var option = new ToolStripMenuItem(locale == null ? Ui.Text["Language.System"] : locale.NativeName)
            {
                Checked = Ui.Preference == locale,
                Tag = locale
            };
            option.Click += delegate
            {
                if (Ui.Preference != locale) BeginInvoke(new Action(() => ChangeLanguage(locale)));
            };
            parent.DropDownItems.Add(option);
        }
        private bool updatingLabels;
        private Action localizeSearch, resizeSearch;

        internal void ChangeLanguage(UiLocale language)
        {
            try { Ui.Save(language, Preferences.SaveLanguage); }
            catch (Exception ex) { Error(Ui.Text["Language.Menu"], ex); return; }

            Ui.Start(language == null ? null : language.Tag);
            menu.SuspendLayout();
            try
            {
                commands.Clear();
                foreach (var entry in menu.Items.Cast<ToolStripItem>().ToArray()) entry.Dispose();
                PopulateMenus();
            }
            finally { menu.ResumeLayout(true); }
            BuildContextMenu();
            RefreshLabels();
            ApplyPalette();
            UpdateDocumentAvailability();
            RefreshUI();
        }

        private static int Measure(Control control)
        {
            return TextRenderer.MeasureText(control.Text, control.Font).Width + Theme.D(control is CheckBox ? 24 : 14);
        }

        private void RefreshLabels()
        {
            updatingLabels = true;
            try
            {
                grid.RefreshLanguage();
                strip.AccessibleName = Ui.Text["Tabs.Open"];
                emptyHint.Text = Ui.Text["Hex.Drop"];
                emptyHint.RightToLeft = Ui.Language.RightToLeft ? RightToLeft.Yes : RightToLeft.No;
                columns.AccessibleName = Ui.Text["Hex.Row"];
                int selected = columns.SelectedIndex;
                int width = Theme.D(120);
                for (int i = 0; i < columns.Items.Count; i++)
                {
                    var text = Ui.Text.Format("Hex.ShortRow", 8 << i);
                    columns.Items[i] = text;
                    width = Math.Max(width, TextRenderer.MeasureText(text, columns.Font).Width + Theme.D(30));
                }
                columns.SelectedIndex = selected;
                columns.Width = Math.Min(Theme.D(290), width);
                columns.DropDownWidth = width;
                columns.Left = viewHeader.Width - columns.Width - Theme.D(16);
                inspector.RefreshLanguage();
                localizeSearch();
            }
            finally { updatingLabels = false; }
        }

        private void ShowGuide(UserGuide guide)
        {
            using (var dialog = CreateGuide(guide)) dialog.ShowDialog(this);
        }

        internal Form CreateGuide(UserGuide guide)
        {
            var dialog = new Form { Text = guide.Title + " — 0xEdit", Icon = Icon,
                StartPosition = FormStartPosition.CenterParent, Size = new Size(Theme.D(660), Theme.D(540)),
                RightToLeft = Ui.Language.RightToLeft ? RightToLeft.Yes : RightToLeft.No, Padding = new Padding(Theme.D(14)),
                MinimumSize = new Size(Theme.D(340), Theme.D(220)),
                BackColor = Theme.Paper, ForeColor = Theme.Ink, MinimizeBox = false };
            var text = new GuideBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true,
                WordWrap = true, ScrollBars = ScrollBars.Vertical, Font = Theme.Ui(10),
                AccessibleName = dialog.Text, Text = GuideBox.Display(guide.Body) };
            var close = new Button { Dock = DockStyle.Bottom, Text = Ui.Text["Common.Close"],
                Height = Theme.D(34), DialogResult = DialogResult.OK };
            dialog.Controls.Add(text);
            dialog.Controls.Add(close);
            dialog.CancelButton = close;
            Theme.StyleInputs(dialog);
            dialog.Shown += delegate { text.Select(0, 0); };
            return dialog;
        }

        private void SelectTheme(string name)
        {
            Theme.Select(name);
            ApplyPalette();
            try
            {
                Preferences.SaveTheme(name);
            }
            catch (Exception ex)
            {
                Error(Ui.Text["Theme.SaveError"], ex);
            }
        }
        private void ApplyPalette()
        {
            BackColor = brand.BackColor = viewHeader.BackColor = grid.BackColor = Theme.Paper;
            ForeColor = Theme.Ink;
            emptyHint.ForeColor = findMessage.ForeColor = Theme.Muted;
            strip.BackColor = Theme.Tabs;
            inspector.BackColor = findBar.BackColor = Theme.Surface;
            status.BackColor = Theme.StatusBar;
            Theme.StyleInputs(this);
            Theme.StyleMenu(menu);
            Theme.StyleMenu(grid.ContextMenuStrip);
            commands["light"].Checked = Theme.Current == null && !Theme.Dark;
            commands["dark"].Checked = Theme.Current == null && Theme.Dark;
            foreach (var palette in Palette.All)
                commands[palette.Name].Checked = palette == Theme.Current;
            Invalidate(true);
        }
        private ToolStripMenuItem AddMenu(string label)
        {
            var item = new ToolStripMenuItem(label);
            menu.Items.Add(item);
            return item;
        }
        private void Item(ToolStripMenuItem parent, string id, string label, string shortcut, Action run)
        {
            var item = new ToolStripMenuItem(label);
            item.ShortcutKeyDisplayString = shortcut;
            item.Click += delegate
            {
                run();
            };
            parent.DropDownItems.Add(item);
            commands[id] = item;
        }
        private static void Sep(ToolStripMenuItem item)
        {
            item.DropDownItems.Add(new ToolStripSeparator());
        }
        private void BuildWorkspace()
        {
            inspector.Dock = DockStyle.Right;
            inspector.CloseRequested += ToggleInspector;
            inspector.Width = Theme.D(280);
            editor.Dock = DockStyle.Fill;
            grid.Dock = DockStyle.Fill;
            viewHeader.Height = Theme.D(36);
            viewHeader.Dock = DockStyle.Top;
            viewHeader.BackColor = Theme.Paper;
            viewHeader.Paint += delegate(object s, PaintEventArgs e)
            {
                Theme.Glyph(e.Graphics, "grid", Theme.Accent, Theme.Box(12, 10, 16, 16));
                Theme.Text(e.Graphics, Ui.Text["Hex.View"], heading, Theme.Ink,
                    new Rectangle(Theme.D(35), 0, Math.Max(0, columns.Left - Theme.D(45)), Theme.D(36)));
                Theme.Rule(e.Graphics, Theme.Line, 0, viewHeader.Height - 1, viewHeader.Width, viewHeader.Height - 1);
            };
            columns.DropDownStyle = ComboBoxStyle.DropDownList;
            columns.FlatStyle = FlatStyle.Flat;
            columns.Font = Theme.Ui(9);
            columns.AccessibleName = Ui.Text["Hex.Row"];
            foreach (int width in new[] { 8, 16, 32 })
                columns.Items.Add(Ui.Text.Format("Hex.ShortRow", width));
            columns.Width = Theme.D(120);
            columns.SelectedIndex = 1;
            columns.SelectedIndexChanged += delegate
            {
                if (!updatingLabels && Tab != null && Tab.Columns != (8 << columns.SelectedIndex))
                    grid.SetColumns(8 << columns.SelectedIndex);
            };
            viewHeader.Controls.Add(columns);
            viewHeader.Resize += delegate
            {
                columns.Location =
                    new Point(viewHeader.Width - columns.Width - Theme.D(16), (viewHeader.Height - columns.Height) / 2);
            };
            editor.Controls.Add(grid);
            editor.Controls.Add(findBar);
            editor.Controls.Add(viewHeader);
            workspace.Controls.Add(editor);
            workspace.Controls.Add(inspector);
            emptyHint.Text = Ui.Text["Hex.Drop"];
            emptyHint.Dock = DockStyle.Fill;
            emptyHint.TextAlign = ContentAlignment.MiddleCenter;
            emptyHint.ForeColor = Theme.Muted;
            workspace.Controls.Add(emptyHint);
            workspace.Resize += delegate
            {
                LayoutInspector();
            };
            BuildContextMenu();
        }

        private void BuildContextMenu()
        {
            var popup = new ContextMenuStrip { RightToLeft = Ui.Language.RightToLeft ? RightToLeft.Yes : RightToLeft.No };
            popup.Items.Add(Ui.Text["Edit.Cut"], null, delegate { Copy(true); });
            popup.Items.Add(Ui.Text["Edit.Copy"], null, delegate { Copy(false); });
            popup.Items.Add(Ui.Text["Edit.Paste"], null, delegate { Paste(); });
            popup.Items.Add(Ui.Text["Edit.SelectAll"], null, delegate { grid.SelectRange(0, Tab.Document.Length); });
            var fill = popup.Items.Add(Ui.Text["Hex.Fill"] + "…", null, delegate { FillSelection(); });
            popup.Opening += delegate
            {
                popup.Items[0].Enabled = popup.Items[1].Enabled = fill.Enabled = Tab != null && Tab.Selected > 0;
            };
            if (grid.ContextMenuStrip != null) grid.ContextMenuStrip.Dispose();
            grid.ContextMenuStrip = popup;
        }
        private void LayoutInspector()
        {
            inspector.Visible = Tab != null && showInspector && workspace.Width >= Theme.D(1090);
            if (commands.ContainsKey("inspector"))
                commands["inspector"].Checked = inspector.Visible;
        }
        private void ToggleInspector()
        {
            if (workspace.Width < Theme.D(1090))
            {
                using (var dialog = new Form { Text = Ui.Text["Hex.Inspector"], StartPosition = FormStartPosition.CenterParent,
                                               ClientSize = new Size(Theme.D(300), Theme.D(590)), MinimizeBox = false,
                                               MaximizeBox =
                                                   false }) using (var detail = new Inspector { Dock = DockStyle.Fill })
                {
                    detail.RefreshDocument(Tab);
                    detail.CloseRequested += dialog.Close;
                    dialog.Controls.Add(detail);
                    Theme.StyleInputs(detail);
                    dialog.ShowDialog(this);
                }
            }
            else
            {
                showInspector = !showInspector;
                LayoutInspector();
            }
        }
        private void BuildFind()
        {
            findBar.Dock = DockStyle.Top;
            findBar.Height = Theme.D(71);
            findBar.BackColor = Theme.Surface;
            findBar.Visible = false;
            query.SetBounds(Theme.D(16), Theme.D(9), Theme.D(195), Theme.D(28));
            query.Font = Theme.Mono(10);
            query.AccessibleName = Ui.Text["Search.Value"];
            findType.SetBounds(Theme.D(218), Theme.D(9), Theme.D(136), Theme.D(26));
            findType.DropDownStyle = ComboBoxStyle.DropDownList;
            findType.DisplayMember = "Key";
            AddSearchFormat(Ui.Text["Hex.BytesLabel"]);
            AddSearchFormat("ASCII", "us-ascii");
            AddSearchFormat("Windows-1252", "windows-1252");
            AddSearchFormat("UTF-8", "utf-8");
            AddSearchFormat("UTF-16 LE", "utf-16");
            AddSearchFormat("UTF-16 BE", "utf-16BE");
            AddSearchFormat("UTF-32 LE", "utf-32");
            AddSearchFormat("UTF-32 BE", "utf-32BE");
            findType.SelectedIndex = 0;
            findType.AccessibleName = Ui.Text["Search.Format"];
            findMessage.ForeColor = Theme.Muted;
            findMessage.Bounds = Theme.Box(16, 40, 600, 24);
            findBar.Controls.AddRange(new Control[] { query, findType, findMessage });
            var prev =
                new Button { Text = Ui.Text["Common.Previous"], Bounds = Theme.Box(364, 7, 77, 29), AccessibleName = Ui.Text["Search.PreviousMatch"] };
            var next = new Button { Text = Ui.Text["Common.Next"], Bounds = Theme.Box(447, 7, 65, 29), AccessibleName = Ui.Text["Search.NextMatch"] };
            prev.Click += delegate
            {
                RunSearch(SearchAction.FindPrevious);
            };
            next.Click += delegate
            {
                RunSearch(SearchAction.FindNext);
            };
            findBar.Controls.AddRange(new Control[] { prev, next });
            replaceMode.Text = Ui.Text["Search.Replace"];
            replaceMode.AccessibleName = Ui.Text["Search.Options"];
            replaceMode.Bounds = Theme.Box(522, 7, 85, 29);
            findBar.Controls.Add(replaceMode);
            var replaceRow = new Panel { Bounds = Theme.Box(0, 39, 560, 35), Visible = false };
            var label = new Label { Text = Ui.Text["Search.With"], Bounds = Theme.Box(16, 0, 90, 28),
                                    TextAlign = ContentAlignment.MiddleLeft };
            replacement.Bounds = Theme.Box(111, 2, 243, 28);
            replacement.Font = query.Font;
            replacement.AccessibleName = Ui.Text["Search.Replacement"];
            tips.SetToolTip(replacement, Ui.Text["Search.Hint"]);
            var one = new Button { Text = Ui.Text["Search.Replace"], Bounds = Theme.Box(364, 0, 77, 29) };
            var all = new Button { Text = Ui.Text["Search.All"], Bounds = Theme.Box(447, 0, 91, 29) };
            one.Click += delegate { RunSearch(SearchAction.ReplaceNext); };
            all.Click += delegate { RunSearch(SearchAction.ReplaceAll); };
            replaceRow.Controls.AddRange(new Control[] { label, replacement, one, all });
            findBar.Controls.Add(replaceRow);
            replaceMode.CheckedChanged += delegate {
                replaceRow.Visible = replaceMode.Checked;
                resizeSearch();
                ResetFind();
            };
            replacement.TextChanged += delegate { ResetFind(); };
            replacement.KeyDown += delegate(object sender, KeyEventArgs e) {
                if (e.KeyCode == Keys.Enter)
                {
                    RunSearch(SearchAction.ReplaceNext);
                    e.SuppressKeyPress = true;
                }
            };
            var close = new PaneCloseButton(Ui.Text["Search.Close"]) { Bounds = Theme.Box(614, 6, 32, 32) };
            close.Click += delegate { HideFind(); };
            tips.SetToolTip(close, Ui.Text["Search.CloseEsc"]);
            findBar.Controls.Add(close);
            resizeSearch = delegate
            {
                if (findBar.Width <= Theme.D(120)) return;
                int gap = Theme.D(6), left = Theme.D(12);
                int prevWidth = Math.Max(Theme.D(77), Math.Max(Measure(prev), Measure(one)));
                int nextWidth = Math.Max(Theme.D(91), Math.Max(Measure(next), Measure(all)));
                int modeWidth = Math.Max(Theme.D(85), Measure(replaceMode));
                close.Left = findBar.Width - close.Width - gap;
                bool wrap = Theme.D(364) + prevWidth + nextWidth + modeWidth + 3 * gap > close.Left;
                int buttonY = Theme.D(wrap ? 42 : 7);
                int firstX = wrap ? left : Theme.D(364);
                int rowHeight = Theme.D(wrap ? 70 : 35);
                int controlsWidth = wrap ? findBar.Width - 2 * left : Theme.D(338);
                int filterWidth = Math.Min(Theme.D(188), Math.Max(Theme.D(136), Measure(findType) + Theme.D(16)));
                findType.Width = filterWidth;
                findType.Left = wrap ? close.Left - gap - filterWidth : left + controlsWidth - filterWidth;
                query.Left = left;
                query.Width = Math.Max(1, findType.Left - gap - left);
                prev.SetBounds(firstX, buttonY, prevWidth, Theme.D(29));
                next.SetBounds(prev.Right + gap, buttonY, nextWidth, prev.Height);
                replaceMode.SetBounds(next.Right + gap, buttonY, modeWidth, prev.Height);
                replaceRow.SetBounds(0, rowHeight + Theme.D(5), findBar.Width, rowHeight);
                label.SetBounds(left, 0, Math.Min(controlsWidth / 2, Measure(label)), Theme.D(30));
                replacement.SetBounds(label.Right + gap, 1, left + controlsWidth - label.Right - gap, Theme.D(28));
                one.SetBounds(firstX, buttonY - Theme.D(7), prevWidth, prev.Height);
                all.SetBounds(next.Left, one.Top, nextWidth, prev.Height);
                findMessage.SetBounds(left, rowHeight * (replaceMode.Checked ? 2 : 1) + Theme.D(6),
                    Math.Max(1, findBar.Width - 2 * left), Theme.D(36));
                findBar.Height = findMessage.Bottom + Theme.D(3);
            };
            localizeSearch = delegate
            {
                query.AccessibleName = Ui.Text["Search.Value"];
                findType.Items[0] = new KeyValuePair<string, Encoding>(Ui.Text["Hex.BytesLabel"], null);
                findType.AccessibleName = Ui.Text["Search.Format"];
                prev.Text = Ui.Text["Common.Previous"];
                prev.AccessibleName = Ui.Text["Search.PreviousMatch"];
                next.Text = Ui.Text["Common.Next"];
                next.AccessibleName = Ui.Text["Search.NextMatch"];
                replaceMode.Text = one.Text = Ui.Text["Search.Replace"];
                replaceMode.AccessibleName = Ui.Text["Search.Options"];
                label.Text = Ui.Text["Search.With"];
                replacement.AccessibleName = Ui.Text["Search.Replacement"];
                tips.SetToolTip(replacement, Ui.Text["Search.Hint"]);
                all.Text = Ui.Text["Search.All"];
                close.AccessibleName = Ui.Text["Search.Close"];
                tips.SetToolTip(close, Ui.Text["Search.CloseEsc"]);
                findMessage.RightToLeft = replaceMode.RightToLeft = label.RightToLeft =
                    Ui.Language.RightToLeft ? RightToLeft.Yes : RightToLeft.No;
                if (search == null && bulkReplace == null) ResetFind();
                else findMessage.Text = Ui.Text[bulkReplace == null ? "Search.Searching" : "Search.Finding"];
                resizeSearch();
            };
            findBar.SizeChanged += delegate { resizeSearch(); };
            query.TextChanged += delegate
            {
                ResetFind();
            };
            findType.SelectedIndexChanged += delegate
            {
                if (!updatingLabels) ResetFind();
            };
            query.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    RunSearch(e.Shift ? SearchAction.FindPrevious : SearchAction.FindNext);
                    e.SuppressKeyPress = true;
                }
            };
        }
        private void AddSearchFormat(string label, string charset = null)
        {
            Encoding encoding = charset == null ? null : Encoding.GetEncoding(
                charset, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
            findType.Items.Add(new KeyValuePair<string, Encoding>(label, encoding));
        }
        private int statusRequired;
        private void FitStatus()
        {
            bool stack = Tab != null && statusRequired > ClientSize.Width;
            status.Height = Theme.D(stack ? 48 : 26);
        }
        private void BuildStatus()
        {
            status.Height = Theme.D(26);
            status.BackColor = Theme.StatusBar;
            status.AccessibleRole = AccessibleRole.StatusBar;
            ClientSizeChanged += delegate { FitStatus(); };
            status.Paint += delegate(object s, PaintEventArgs e)
            {
                if (Tab == null)
                    return;
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                bool stack = status.Height > Theme.D(26);
                int row = stack ? status.Height / 2 : status.Height;
                using (var dot = new SolidBrush(Tab.Document.Dirty ? Theme.ModifiedDot : Theme.SavedDot))
                    g.FillEllipse(dot, Theme.D(12), (row - Theme.D(7)) / 2, Theme.D(7), Theme.D(7));
                int stateWidth = TextRenderer.MeasureText(g, status.AccessibleName, statusFont).Width + Theme.D(8);
                Theme.Text(g, status.AccessibleName, statusFont, Theme.StatusInk,
                    new Rectangle(Theme.D(26), 0, stateWidth, row));
                int right = status.ClientSize.Width - Theme.D(12);
                int modeWidth = TextRenderer.MeasureText(g, statusModes, monoStatus, Size.Empty,
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
                int left = Theme.D(30) + stateWidth, modeLeft = right - modeWidth;
                Theme.Text(g, statusMetrics, monoStatus, Theme.StatusInk,
                           stack ? new Rectangle(Theme.D(12), row, right - Theme.D(12), row) :
                               new Rectangle(left, 0, Math.Max(0, modeLeft - left - Theme.D(16)), row),
                           TextFormatFlags.Right);
                Theme.Text(g, statusModes, monoStatus, Theme.StatusInk,
                           new Rectangle(modeLeft, 0, modeWidth, row), TextFormatFlags.Right);
            };
        }
        private void Add(BinaryDocument document)
        {
            tabs.Add(new EditorTab(document));
            Activate(tabs.Count - 1);
        }
        private void NewFile()
        {
            Add(BinaryDocument.Create(Ui.Text.Format("File.Untitled", ++untitled), new byte[0], false, untitled));
        }
        private void OpenExample()
        {
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(
                       "ZeroXEdit.aurora.png")) using (var buffer = new MemoryStream())
            {
                stream.CopyTo(buffer);
                Add(BinaryDocument.Create("aurora.png", buffer.ToArray(), true));
            }
        }
        private void Activate(int index)
        {
            if (index < 0 || index >= tabs.Count)
                return;
            StopSearch();
            active = index;
            if (tabs.Count == 1)
                UpdateDocumentAvailability();
            grid.Bind(Tab);
            inspector.RefreshDocument(Tab);
            columns.SelectedIndex = Tab.Columns == 8 ? 0 : Tab.Columns == 16 ? 1 : 2;
            ResetFind();
            strip.RefreshTabs(active);
            RefreshUI();
            grid.Focus();
        }
        private void MoveTab(int from, int to)
        {
            var selected = Tab;
            var moving = tabs[from];
            tabs.RemoveAt(from);
            tabs.Insert(to, moving);
            active = tabs.IndexOf(selected);
            strip.RefreshTabs(active, to);
        }
        private void Cycle(int delta)
        {
            if (tabs.Count > 0)
                Activate((active + delta + tabs.Count) % tabs.Count);
        }
        private void OpenDialog()
        {
            using (var dialog = new OpenFileDialog {
                Title = Ui.Text["File.OpenBinary"], Filter = Ui.Text["File.All"] + " (*.*)|*.*", Multiselect = true, RestoreDirectory = true
            }) if (dialog.ShowDialog(this) == DialogResult.OK) OpenPaths(dialog.FileNames);
        }
        private void CompareFiles()
        {
            using (var dialog = new CompareDialog(tabs, active)) dialog.ShowDialog(this);
        }
        private int FindPath(string path)
        {
            return tabs.FindIndex(t => string.Equals(t.Document.FilePath, path, StringComparison.OrdinalIgnoreCase));
        }

        internal void OpenExternalFiles(string[] paths)
        {
            ExternalOpen.BringToForeground(Handle);
            externalFiles.Enqueue(paths);
            DrainExternalFiles();
        }

        private void DrainExternalFiles()
        {
            if (modal || openingExternalFiles)
                return;
            openingExternalFiles = true;
            try
            {
                while (externalFiles.Count != 0)
                    OpenPaths(externalFiles.Dequeue());
            }
            finally { openingExternalFiles = false; }
        }

        private void SetExplorer(ExplorerCommand integration, bool enabled)
        {
            try { integration.SetEnabled(enabled); }
            catch (Exception ex) { Error(Ui.Text["File.Explorer"], ex); }
        }

        private void PopulateRecent(ToolStripMenuItem menuItem)
        {
            while (menuItem.DropDownItems.Count > 0) menuItem.DropDownItems[0].Dispose();
            try
            {
                foreach (string path in Preferences.RecentFiles())
                {
                    string file = path;
                    menuItem.DropDownItems.Add(file.Replace("&", "&&"), null, delegate { OpenPaths(new[] { file }); });
                }
                bool hasFiles = menuItem.DropDownItems.Count != 0;
                if (hasFiles) Sep(menuItem);
                menuItem.DropDownItems.Add(Ui.Text["File.ClearHistory"], null, delegate { UpdateRecent(null); }).Enabled = hasFiles;
                Theme.StyleMenu(menuItem.DropDown);
            }
            catch (Exception ex) { Error(Ui.Text["File.Recent"], ex); }
        }

        private void UpdateRecent(string path)
        {
            try
            {
                Preferences.UpdateRecent(path);
            }
            catch (Exception ex) { Error(Ui.Text["File.Recent"], ex); }
        }

        private void OpenPaths(string[] paths)
        {
            foreach (string path in paths)
                try
                {
                    string full = Path.GetFullPath(path);
                    int index = FindPath(full);
                    if (index >= 0)
                        Activate(index);
                    else
                        Add(BinaryDocument.Open(full));
                    UpdateRecent(full);
                }
                catch (Exception ex)
                {
                    Error(Ui.Text["File.OpenError"], ex);
                }
        }
        private bool Save(EditorTab tab, bool saveAs)
        {
            if (tab == null)
                return false;
            grid.CancelNibble();
            grid.Invalidate();
            try
            {
                string lastPath = tab.Document.FilePath;
                string path = lastPath;
                if (saveAs || path == null)
                {
                    using (var dialog = new SaveFileDialog { Title = Ui.Text["File.SaveBinary"], Filter = Ui.Text["File.All"] + " (*.*)|*.*",
                                                             FileName = tab.Document.Name, OverwritePrompt = true,
                                                             AddExtension = false, RestoreDirectory = true })
                    {
                        if (path != null)
                            dialog.InitialDirectory = Path.GetDirectoryName(path);
                        if (dialog.ShowDialog(this) != DialogResult.OK)
                            return false;
                        path = Path.GetFullPath(dialog.FileName);
                    }
                    int index = FindPath(path);
                    if (index >= 0 && tabs[index] != tab)
                        throw new IOException(
                            Ui.Text["File.Duplicate"]);
                }
                else if (tab.Document.ChangedOnDisk() &&
                         MessageBox.Show(this, Ui.Text["File.Overwrite"],
                                         Ui.Text["File.Changed"], MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                                         MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                    return false;
                tab.Document.Save(path);
                if (saveAs || !string.Equals(lastPath, path, StringComparison.OrdinalIgnoreCase)) UpdateRecent(path);
                RefreshUI();
                return true;
            }
            catch (Exception ex)
            {
                Error(Ui.Text["File.SaveError"], ex);
                return false;
            }
        }
        private bool CanClose(EditorTab tab)
        {
            if (!tab.Document.Dirty)
                return true;
            var result = MessageBox.Show(this, Ui.Text.Format("File.SaveChanges", Theme.Technical(tab.Document.Name)), "0xEdit",
                                         MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            return result == DialogResult.No || (result == DialogResult.Yes && Save(tab, false));
        }
        private void ExportSelection()
        {
            if (Tab.Selected == 0)
                return;
            using (var dialog = new SaveFileDialog { Title = Ui.Text["File.SelectedBytes"], Filter = Ui.Text["File.All"] + " (*.*)|*.*",
                                                     FileName = "selection.bin", RestoreDirectory = true })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;
                try
                {
                    if (FindPath(Path.GetFullPath(dialog.FileName)) >= 0)
                        throw new IOException(Ui.Text["File.NotOpen"]);
                    Tab.Document.WriteRange(dialog.FileName, Tab.Start, Tab.Selected);
                }
                catch (Exception ex)
                {
                    Error(Ui.Text["File.SaveSelection"], ex);
                }
            }
        }
        private void CloseTab(int index)
        {
            if (index < 0 || index >= tabs.Count)
                return;
            var closing = tabs[index];
            if (!CanClose(closing))
                return;
            var previous = Tab;
            StopSearch();
            tabs.RemoveAt(index);
            active = -1;
            grid.Bind(null);
            closing.Document.Dispose();
            if (tabs.Count == 0)
                NewFile();
            else
                Activate(previous == closing ? Math.Min(index, tabs.Count - 1) : tabs.IndexOf(previous));
        }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (e.Cancel)
                return;
            foreach (var tab in tabs)
                if (!CanClose(tab))
                {
                    e.Cancel = true;
                    return;
                }
        }
        private void RefreshUI()
        {
            if (Tab == null)
                return;
            var doc = Tab.Document;
            Text = (doc.Dirty ? "*" : "") + doc.Name + " — 0xEdit";
            strip.Invalidate();
            inspector.RefreshValues();
            status.AccessibleName = doc.Dirty ? Ui.Text["Status.Modified"] : doc.IsExample ? Ui.Text["Status.Example"] :
                                    doc.FilePath == null ? Ui.Text["Tabs.New"] : Ui.Text["Status.Saved"];
            statusMetrics = ByteTools.Size(doc.Length) + "   ·   " + Ui.Text["Hex.Offset"] + " " + Theme.Technical("0x" + Tab.OffsetText) +
                "   ·   " + Ui.Text.Format("Hex.Selected", Tab.Selected);
            statusModes = (Tab.Ascii ? "ASCII" : "HEX") + " · " + (Tab.Insert ? Ui.Text["Status.Insert"] : Ui.Text["Status.Overwrite"]);
            status.AccessibleDescription = statusMetrics + "   ·   " + statusModes;
            const TextFormatFlags measure = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            statusRequired = TextRenderer.MeasureText(status.AccessibleName, statusFont).Width +
                TextRenderer.MeasureText(statusModes, monoStatus, Size.Empty, measure).Width +
                TextRenderer.MeasureText(statusMetrics, monoStatus, Size.Empty, measure).Width + Theme.D(68);
            FitStatus();
            tips.SetToolTip(status, status.AccessibleName + "   ·   " + status.AccessibleDescription);
            status.Invalidate();
            commands["undo"].Enabled = doc.CanUndo;
            commands["redo"].Enabled = doc.CanRedo;
            commands["cut"].Enabled = commands["copy"].Enabled = Tab.Selected > 0;
            commands["export"].Enabled = commands["fill"].Enabled = Tab.Selected > 0;
            commands["block"].Enabled = doc.Length > 0;
            commands["delete"].Enabled = Tab.Selected > 0 || Tab.Caret < doc.Length;
            commands["mode"].Checked = Tab.Insert;
        }
        private void UpdateDocumentAvailability()
        {
            bool hasDocument = Tab != null;
            if (!hasDocument) FitStatus();
            emptyHint.Visible = !hasDocument;
            editor.Visible = hasDocument;
            LayoutInspector();
            foreach (var entry in commands)
                entry.Value.Enabled = hasDocument || entry.Key == "new" || entry.Key == "open" ||
                                      entry.Key == "compare" || entry.Key == "example" || entry.Key == "exit" ||
                                      entry.Key == "dark" || entry.Key == "light" || Palette.Find(entry.Key) != null ||
                                      entry.Key == "register" || entry.Key == "unregister" || entry.Key == "guide" || entry.Key == "about";
        }
        private void GoTo()
        {
            using (var dialog =
                       new OffsetDialog(Tab.Start, Tab.Document.Length)) if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                grid.Navigate(dialog.Offset, false);
                grid.Focus();
            }
        }
        private void SelectBlock()
        {
            if (Tab.Document.Length == 0)
                return;
            long start = Math.Min(Tab.Start, Tab.Document.Length - 1);
            using (var dialog =
                       new OffsetDialog(start, Tab.Document.Length,
                                        Math.Max(1, Tab.Selected))) if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                grid.SelectRange(dialog.Offset, dialog.Offset + dialog.Count);
                grid.Focus();
            }
        }
        private void FillSelection()
        {
            if (Tab.Selected == 0)
                return;
            using (var dialog = new FillDialog(Tab))
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    if (dialog.HasChanges)
                        grid.FinishSelectionEdit();
                    grid.Focus();
                }
        }
        private void ShowFind(bool withReplacement)
        {
            replaceMode.Checked = withReplacement;
            findBar.Visible = true;
            ResetFind();
            query.Focus();
            query.SelectAll();
        }
        private void HideFind()
        {
            StopSearch();
            findBar.Visible = false;
            grid.Focus();
        }
        private void StopSearch()
        {
            searchTimer.Stop();
            search = null;
            bulkReplace = null;
            pendingReplacement = null;
        }
        // A modal inspector, save dialog, or close prompt must see stable document bytes.
        private void PauseSearch(object sender, EventArgs e)
        {
            modal = true;
            searchTimer.Stop();
        }

        private void ResumeSearch(object sender, EventArgs e)
        {
            modal = false;
            if (search != null || bulkReplace != null)
                searchTimer.Start();
            if (externalFiles.Count != 0)
                BeginInvoke(new Action(DrainExternalFiles));
        }
        private void ResetFind()
        {
            StopSearch();
            findMessage.Text = findType.SelectedIndex == 0 ? Ui.Text["Search.HexHelp"].Replace("49 44 ?? 00", Theme.Technical("49 44 ?? 00"))
                                                          : Ui.Text.Format("Search.Case", Theme.Technical(findType.Text));
            if (replaceMode.Checked)
                findMessage.Text += " " + Ui.Text["Search.Empty"];
        }
        private byte[] ParseSearchValue(string text, bool replacing)
        {
            var encoding = ((KeyValuePair<string, Encoding>)findType.SelectedItem).Value;
            try { return encoding == null ? ByteTools.ParseHex(text) : encoding.GetBytes(text); }
            catch (EncoderFallbackException ex)
            {
                throw new FormatException(Ui.Text.Format(replacing ? "Search.ReplaceEncode" : "Search.Encode",
                    Theme.Technical(findType.Text)), ex);
            }
            catch (FormatException ex)
            {
                throw new FormatException(Ui.Text[replacing ? "Search.InvalidReplace" : "Search.Invalid"] + " " + ex.Message, ex);
            }
        }
        private void RunSearch(SearchAction action)
        {
            StopSearch();
            findBar.Visible = true;
            try
            {
                bool[] wildcard = null;
                byte[] pattern = findType.SelectedIndex == 0 ? ByteTools.ParseHexPattern(query.Text, out wildcard) :
                                 ParseSearchValue(query.Text, false);
                if (pattern.Length == 0)
                {
                    query.Focus();
                    findMessage.Text = Ui.Text["Search.Required"];
                    return;
                }
                if (action == SearchAction.ReplaceNext || action == SearchAction.ReplaceAll)
                {
                    pendingReplacement = ParseSearchValue(replacement.Text, true);
                    if (wildcard == null && pattern.SequenceEqual(pendingReplacement))
                    {
                        StopSearch();
                        findMessage.Text = Ui.Text["Search.Identical"];
                        return;
                    }
                }
                patternLength = pattern.Length;
                if (action == SearchAction.ReplaceAll)
                {
                    bulkReplace = new BinaryDocument.ReplaceAllOperation(Tab.Document, pattern, pendingReplacement, wildcard);
                    findMessage.Text = Ui.Text["Search.Finding"];
                }
                else
                {
                    bool backward = action == SearchAction.FindPrevious;
                    long start = Tab.Start;
                    if (pendingReplacement == null && Tab.Selected > 0)
                        start += backward ? -1 : 1;
                    search = new PatternSearch(Tab.Document, pattern, start, backward, wildcard);
                    findMessage.Text = Ui.Text["Search.Searching"];
                }
                SearchTick();
                if (search != null || bulkReplace != null)
                    searchTimer.Start();
            }
            catch (Exception ex)
            {
                findMessage.Text = ex.Message;
                StopSearch();
            }
        }
        private void SearchTick()
        {
            const int budget = 262144;
            try
            {
                if (bulkReplace != null)
                {
                    var operation = bulkReplace;
                    if (!operation.Step(budget))
                        return;
                    StopSearch();
                    if (operation.Count == 0)
                        findMessage.Text = Ui.Text["Search.NoMatches"];
                    else if (!operation.HasChanges)
                        findMessage.Text = Ui.Text["Search.Already"];
                    else
                    {
                        grid.FinishEdit(operation.FirstOffset + operation.ReplacementLength);
                        findMessage.Text = Ui.Text.Count("Search.Replaced", operation.Count);
                    }
                    return;
                }
                if (search == null || !search.Step(budget))
                    return;
                long found = search.Result;
                byte[] newBytes = pendingReplacement;
                StopSearch();
                if (found < 0)
                {
                    findMessage.Text = Ui.Text["Search.NoMatches"];
                    return;
                }
                if (newBytes != null)
                {
                    if (Tab.Document.Replace(found, patternLength, newBytes))
                    {
                        grid.FinishEdit(found + newBytes.Length);
                        findMessage.Text = Ui.Text.Format("Search.ReplacedAt", Theme.Technical("0x" + found.ToString("X")));
                    }
                    else
                    {
                        grid.Navigate(found + newBytes.Length, false);
                        findMessage.Text = Ui.Text.Format("Search.SameAt", Theme.Technical("0x" + found.ToString("X")));
                    }
                    return;
                }
                grid.SelectRange(found, found + patternLength);
                findMessage.Text = Ui.Text.Format("Search.At", Theme.Technical("0x" + Tab.OffsetText)) +
                    "   ·   " + Ui.Text.Count("Hex.Bytes", patternLength);
            }
            catch (Exception ex)
            {
                StopSearch();
                findMessage.Text = ex.Message;
            }
        }
        private void Copy(bool cut)
        {
            if (Tab.Selected == 0)
                return;
            try
            {
                if (Tab.Selected > BinaryClipboard.Limit)
                    throw new InvalidOperationException(Ui.Text["Clipboard.Max"]);
                byte[] bytes = Tab.Document.ReadBytes(Tab.Start, (int)Tab.Selected);
                BinaryClipboard.Write(bytes, Tab.Ascii);
                if (cut)
                    grid.Delete(false);
            }
            catch (Exception ex)
            {
                Error(Ui.Text["Clipboard.Title"], ex);
            }
        }
        private void Paste()
        {
            try
            {
                byte[] bytes = BinaryClipboard.Read(Tab.Ascii);
                grid.Put(bytes);
                grid.Focus();
            }
            catch (Exception ex)
            {
                Error(Ui.Text["Clipboard.Paste"], ex);
            }
        }
        private void Error(string title, Exception ex)
        {
            MessageBox.Show(this, ex.Message, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        // Windows can send the wheel to the focused editor instead of the hovered tab row.
        bool IMessageFilter.PreFilterMessage(ref Message message)
        {
            const int WM_MOUSEWHEEL = 0x020A;
            if (message.Msg != WM_MOUSEWHEEL || modal || !Enabled || !strip.Visible || !strip.IsHandleCreated ||
                message.HWnd == strip.Handle)
                return false;
            var target = Control.FromChildHandle(message.HWnd);
            if (target == null || target.FindForm() != this)
                return false;
            var screen = new Point(unchecked((int)message.LParam.ToInt64()));
            return strip.ScrollWheel(strip.PointToClient(screen), unchecked((short)(message.WParam.ToInt64() >> 16)));
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys key)
        {
            if (key == Keys.Escape && strip.CancelDrag()) return true;
            switch (key)
            {
            case Keys.Control | Keys.N:
                NewFile();
                return true;
            case Keys.Control | Keys.O:
                OpenDialog();
                return true;
            case Keys.Control | Keys.Shift | Keys.C:
                CompareFiles();
                return true;
            }
            if (Tab == null)
                return base.ProcessCmdKey(ref msg, key);
            switch (key)
            {
            case Keys.Control | Keys.S:
                Save(Tab, false);
                return true;
            case Keys.Control | Keys.Shift | Keys.S:
                Save(Tab, true);
                return true;
            case Keys.Control | Keys.W:
                CloseTab(active);
                return true;
            case Keys.Control | Keys.F:
                ShowFind(false);
                return true;
            case Keys.Control | Keys.H:
                ShowFind(true);
                return true;
            case Keys.Control | Keys.G:
                GoTo();
                return true;
            case Keys.Control | Keys.E:
                SelectBlock();
                return true;
            case Keys.Control | Keys.Shift | Keys.F:
                FillSelection();
                return true;
            case Keys.F3:
                RunSearch(SearchAction.FindNext);
                return true;
            case Keys.Shift | Keys.F3:
                RunSearch(SearchAction.FindPrevious);
                return true;
            case Keys.Control | Keys.Tab:
                Cycle(1);
                return true;
            case Keys.Control | Keys.Shift | Keys.Tab:
                Cycle(-1);
                return true;
            case Keys.Escape:
                if (findBar.Visible)
                {
                    HideFind();
                    return true;
                }
                break;
            }
            if (!query.Focused && !replacement.Focused)
                switch (key)
                {
                case Keys.Control | Keys.Z:
                    grid.History(false);
                    return true;
                case Keys.Control | Keys.Y:
                case Keys.Control | Keys.Shift | Keys.Z:
                    grid.History(true);
                    return true;
                case Keys.Control | Keys.A:
                    grid.SelectRange(0, Tab.Document.Length);
                    return true;
                case Keys.Control | Keys.X:
                    Copy(true);
                    return true;
                case Keys.Control | Keys.C:
                    Copy(false);
                    return true;
                case Keys.Control | Keys.V:
                    Paste();
                    return true;
                }
            return base.ProcessCmdKey(ref msg, key);
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Application.EnterThreadModal -= PauseSearch;
                Application.LeaveThreadModal -= ResumeSearch;
                Application.RemoveMessageFilter(this);
                searchTimer.Dispose();
                tips.Dispose();
                wordmark.Dispose();
                heading.Dispose();
                statusFont.Dispose();
                monoStatus.Dispose();
                foreach (var tab in tabs)
                    tab.Document.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
