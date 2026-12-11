using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Windows.Forms;

namespace JohnnyCastawaySetup
{
    public static class RuntimeCheck
    {
        public static bool HasDotNetDesktopRuntime()
        {
            var dirs = new[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "dotnet", "shared", "Microsoft.WindowsDesktop.App"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".dotnet", "shared", "Microsoft.WindowsDesktop.App")
            };
            foreach (var d in dirs)
            {
                if (!Directory.Exists(d)) continue;
                foreach (var ver in Directory.GetDirectories(d))
                    if (Path.GetFileName(ver).StartsWith("8.", StringComparison.Ordinal)) return true;
            }
            return false;
        }

        public static void EnsureDotNetRuntime()
        {
            if (HasDotNetDesktopRuntime()) return;

            var info = "Johnny Castaway benötigt die .NET 8 Desktop Runtime.\r\n\r\n" +
                       "Die Abhängigkeit wird jetzt automatisch installiert.\r\n" +
                       "Je nach System und Internetverbindung kann das einige Minuten dauern.";
            if (MessageBox.Show(info, "Johnny Castaway – Abhängigkeiten installieren",
                    MessageBoxButtons.OKCancel, MessageBoxIcon.Information) != DialogResult.OK)
                throw new Exception("Abgebrochen: .NET 8 Desktop Runtime wird benötigt.");

            var url = "https://aka.ms/dotnet/8.0/windowsdesktop-runtime-win-x64.exe";
            var tmp = Path.Combine(Path.GetTempPath(), "windowsdesktop-runtime-8.exe");
            try
            {
                using (var http = new HttpClient { Timeout = TimeSpan.FromMinutes(15) })
                {
                    http.DefaultRequestHeaders.UserAgent.ParseAdd("JohnnyCastawaySetup/1.0");
                    File.WriteAllBytes(tmp, http.GetByteArrayAsync(url).GetAwaiter().GetResult());
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Download der .NET-Runtime fehlgeschlagen (Quelle nicht erreichbar): " + ex.Message);
            }

            var psi = new ProcessStartInfo(tmp, "/install /quiet /norestart")
            {
                UseShellExecute = true,
                Verb = "runas"
            };
            var p = Process.Start(psi);
            if (p == null) throw new Exception("Runtime-Installation konnte nicht gestartet werden.");
            p.WaitForExit();
            if (p.ExitCode != 0 && p.ExitCode != 3010)
                throw new Exception("Runtime-Installation fehlgeschlagen (Code " + p.ExitCode + ").");

            if (!HasDotNetDesktopRuntime())
                throw new Exception("Die .NET 8 Desktop Runtime wurde installiert, ist aber noch nicht sichtbar. Bitte den Installer erneut ausführen.");
        }
    }
}
