using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

[assembly:AssemblyTitle("0xEdit")]
[assembly:AssemblyDescription("Open-source binary editor for Windows")]
[assembly:AssemblyProduct("0xEdit")]
[assembly:AssemblyCopyright("Copyright (c) 2026 0xEdit contributors. MIT License.")]
[assembly:AssemblyVersion("1.0.0.0")]
[assembly:AssemblyFileVersion("1.3.0.0")]
[assembly:AssemblyInformationalVersion("1.3.0")]

namespace ZeroXEdit
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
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
                var settings = new AppearanceSettings();
                Theme.Select(string.IsNullOrEmpty(settings.PaletteName) ? (settings.Dark ? "Dark" : "Light") : settings.PaletteName);
            }
            catch (System.Configuration.ConfigurationErrorsException) { Theme.Dark = false; }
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
