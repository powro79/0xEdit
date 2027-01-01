using EditorIntegration;
using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

[assembly:AssemblyTitle("0xEdit")]
[assembly:AssemblyDescription("Open-source binary editor for Windows")]
[assembly:AssemblyProduct("0xEdit")]
[assembly:AssemblyCopyright("Copyright (c) 2026 0xEdit contributors. MIT License.")]
[assembly:AssemblyVersion("1.0.0.0")]
[assembly:AssemblyFileVersion("1.7.0.0")]
[assembly:AssemblyInformationalVersion("1.7.0")]

namespace ZeroXEdit
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            string language = null;
            try { language = Preferences.LoadLanguage(); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            Ui.Start(language);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            ExternalOpen.ResolvePaths(args);
            try
            {
                using (var external = new ExternalOpen("0xEdit"))
                {
                    if (external.TakeOwnershipOrForward(args))
                        RunEditor(args, external);
                }
            }
            catch (IOException ex)
            {
                MessageBox.Show(ex.Message, "0xEdit", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (UnauthorizedAccessException ex)
            {
                MessageBox.Show(ex.Message, "0xEdit", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static void RunEditor(string[] args, ExternalOpen external)
        {
            Theme.Initialize();
            try
            {
                Theme.Select(Preferences.LoadTheme());
            }
            catch (IOException) { Theme.Select("Light"); }
            catch (UnauthorizedAccessException) { Theme.Select("Light"); }
            using (var form = new MainForm(new string[0]))
            {
                form.Shown += delegate
                {
                    external.Listen(paths => form.BeginInvoke(new Action(() => form.OpenExternalFiles(paths))));
                    form.OpenExternalFiles(args);
                };
                Application.Run(form);
            }
        }
    }
}
