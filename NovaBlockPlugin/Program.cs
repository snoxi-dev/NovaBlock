using System;
using System.Windows.Forms;
using NovaBlockPlugin.Core;
using NovaBlockPlugin.UI;

namespace NovaBlockPlugin
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Storage.LoadSettings();
            Theme.Set(Storage.Settings.Theme == "light" ? ThemeMode.Light : ThemeMode.Dark, false);
            Lang.Set(Storage.Settings.Language);
            Anim.Start();
            if (!Storage.Settings.Onboarded)
            {
                using (WelcomeDialog welcome = new WelcomeDialog())
                {
                    welcome.ShowDialog();
                }
                Theme.Set(Storage.Settings.Theme == "light" ? ThemeMode.Light : ThemeMode.Dark, false);
                Lang.Set(Storage.Settings.Language);
            }
            Application.Run(new MainForm());
        }
    }
}
