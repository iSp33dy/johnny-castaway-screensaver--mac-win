using System;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

namespace JohnnyCastawaySetup
{
    internal static class Program
    {
        private const string ItemId = "screen-antics-johnny-castaway-16-color-v1.01-int.-1.4.93-win3.1-1.44m";
        private const string ItemFile = "Screen Antics - Johnny Castaway (16 Color) (v1.01, Int. 1.4.93) (Win3.1) (1.44M).zip";

        [STAThread]
        private static void Main()
        {
            ApplicationConfiguration.Initialize();
            const string credits =
                "Johnny Castaway – Windows Installer\r\n\r\n" +
                "Code by iSp33dy\r\n" +
                "Source by Dynamix / Sierra On-Line (1992)\r\n" +
                "Jeff Tunnell, Rich Rayl, Shawn Bird, Sherry Wheeler, Brian Hahn\r\n" +
                "Engine: johnny_web (MIT) by Ken Hawkins";

            try
            {
                RuntimeCheck.EnsureDotNetRuntime();
                var url = "https://archive.org/download/" + ItemId + "/" + Uri.EscapeDataString(ItemFile);
                byte[] zipBytes;
                try
                {
                    using (var http = new HttpClient { Timeout = TimeSpan.FromSeconds(90) })
                    {
                        http.DefaultRequestHeaders.UserAgent.ParseAdd("JohnnyCastawaySetup/1.0");
                        zipBytes = http.GetByteArrayAsync(url).GetAwaiter().GetResult();
                    }
                }
                catch (Exception dl)
                {
                    MessageBox.Show(
                        "Die Datenquelle ist nicht erreichbar.\r\n\r\n" +
                        "Der Installer lädt die Originaldaten vom Internet Archive:\r\n" + url + "\r\n\r\n" +
                        "Fehler: " + dl.Message,
                        "Johnny Castaway – Quelle nicht verfügbar",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                byte[] ima;
                using (var ms = new MemoryStream(zipBytes))
                using (var zip = new ZipArchive(ms, ZipArchiveMode.Read))
                {
                    ZipArchiveEntry entry = null;
                    foreach (var e in zip.Entries)
                    {
                        var n = e.FullName.ToLowerInvariant();
                        if (n.EndsWith(".ima") || n.EndsWith(".img")) { entry = e; break; }
                    }
                    if (entry == null) throw new Exception("Floppy-Image nicht im Archiv gefunden.");
                    using (var es = entry.Open())
                    using (var outMs = new MemoryStream())
                    {
                        es.CopyTo(outMs);
                        ima = outMs.ToArray();
                    }
                }

                var files = new FloppyReader(ima).ReadAll();
                if (!files.ContainsKey("RESOURCE.MAP") || !files.ContainsKey("RESOURCE.00$") || !files.ContainsKey("SCRANTIC.SC$"))
                    throw new Exception("Die erwarteten Dateien fehlen im Floppy-Image.");

                byte[] map = files["RESOURCE.MAP"];
                byte[] res = ExtractTscomp(files["RESOURCE.00$"]);
                byte[] scr = ExtractTscomp(files["SCRANTIC.SC$"]);

                var dest = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "JohnnyCastaway");
                Directory.CreateDirectory(dest);
                using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("saver-bundle.zip"))
                {
                    if (stream == null) throw new Exception("Interner Fehler: Saver-Paket fehlt.");
                    using (var zip = new ZipArchive(stream, ZipArchiveMode.Read))
                        zip.ExtractToDirectory(dest, true);
                }

                var dataDir = Path.Combine(dest, "web", "data");
                Directory.CreateDirectory(dataDir);
                File.WriteAllBytes(Path.Combine(dataDir, "RESOURCE.MAP"), map);
                File.WriteAllBytes(Path.Combine(dataDir, "RESOURCE.001"), res);
                File.WriteAllBytes(Path.Combine(dataDir, "SCRANTIC.SCR"), scr);

                var exe = Path.Combine(dest, "JohnnyCastaway.exe");
                var scrPath = Path.Combine(dest, "JohnnyCastaway.scr");
                if (File.Exists(exe) && !File.Exists(scrPath)) File.Copy(exe, scrPath, true);
                using (var key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop", true))
                {
                    if (key != null)
                    {
                        key.SetValue("SCRNSAVE.EXE", scrPath);
                        key.SetValue("ScreenSaveActive", "1");
                        key.SetValue("ScreenSaveTimeOut", "300");
                    }
                }

                MessageBox.Show(
                    credits + "\r\n\r\nDaten geladen und installiert nach:\r\n" + dest +
                    "\r\n\r\nDer Bildschirmschoner ist aktiv. Einstellungen: Systemsteuerung → Bildschirmschoner.",
                    "Johnny Castaway – Installation abgeschlossen",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Installation fehlgeschlagen:\r\n" + ex.Message, "Johnny Castaway", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static byte[] ExtractTscomp(byte[] data)
        {
            if (data.Length < 30) throw new Exception("TSComp-Archiv zu kurz");
            if (data[0] != 0x65 || data[1] != 0x5d || data[2] != 0x13 || data[3] != 0x8c)
                throw new Exception("Ungültige TSComp-Signatur");
            int nameLen = data[28];
            int payloadStart = 29 + nameLen + 1;
            if (payloadStart >= data.Length) throw new Exception("TSComp-Payload außerhalb des Bereichs");
            var payload = new byte[data.Length - payloadStart];
            Array.Copy(data, payloadStart, payload, 0, payload.Length);
            return PkwareExplode.Explode(payload);
        }
    }
}
