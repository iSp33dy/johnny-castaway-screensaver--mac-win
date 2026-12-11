using System;
using System.Windows;

namespace JohnnyCastaway
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            string arg = e.Args.Length > 0 ? e.Args[0].ToLowerInvariant() : "";
            if (arg == "/c" || arg == "/config" || arg == "-c")
            {
                var settings = new SettingsWindow();
                settings.Show();
            }
            else
            {
                var saver = new SaverWindow();
                saver.Show();
            }
        }
    }
}
