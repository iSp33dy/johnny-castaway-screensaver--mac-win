using System;
using System.IO;
using System.Text.Json;

namespace JohnnyCastaway
{
    public class SaverConfig
    {
        public string timeMode { get; set; } = "local";
        public string holiday { get; set; } = "calendar";
        public bool sound { get; set; } = true;
        public bool clock { get; set; } = true;
        public bool clouds { get; set; } = true;
        public bool waves { get; set; } = true;

        public static string Dir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "JohnnyCastaway");
        public static string FilePath => Path.Combine(Dir, "settings.json");

        public static SaverConfig Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var cfg = JsonSerializer.Deserialize<SaverConfig>(File.ReadAllText(FilePath));
                    if (cfg != null) return cfg;
                }
            }
            catch { }
            return new SaverConfig();
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch { }
        }

        public static string BuildSeedScript(bool preview)
        {
            var cfg = Load();
            var time = cfg.timeMode == "original" ? "original" : "local";
            var sound = preview ? "off" : (cfg.sound ? "on" : "off");
            var clouds = cfg.clouds ? "on" : "off";
            var waves = cfg.waves ? "on" : "off";
            return $@"
(function () {{
  var seed = {{
    'jc-sound': '{sound}',
    'jc-scale-mode': 'freeform',
    'jc-clouds': '{clouds}',
    'jc-waves': '{waves}',
    'jc-time': '{time}',
    'jc-holiday-theme': '{cfg.holiday}'
  }};
  try {{ for (var k in seed) localStorage.setItem(k, seed[k]); }} catch (e) {{}}
  window.__JC_STAGE_WIDTH = 640;
}})();
";
        }

        public static string BuildStyleScript()
        {
            var hour = DateTime.Now.Hour;
            var night = hour < 6 || hour >= 18;
            var sky = night ? "rgb(20,22,34)" : "rgb(0,235,236)";
            var sea = night ? "rgb(8,9,18)" : "rgb(6,10,130)";
            var grad = "linear-gradient(180deg, " + sky + " 0%, " + sky + " 31%, " + sea + " 31.5%, " + sea + " 100%)";
            var css = "html, body { background: transparent !important; } " +
                      "body.jc-saver #root { filter: blur(2.0px) saturate(1.06) contrast(0.96); } " +
                      "body.jc-saver #root canvas { image-rendering: auto !important; filter: blur(1.4px); } " +
                      "body.jc-saver #settings-cog, body.jc-saver #scene-flow-cog, body.jc-saver #jc-deck-restore-bar, body.jc-saver #enhanced-hud, body.jc-saver #jc-tv-osd, body.jc-saver #jc-pause-overlay { display: none !important; }";
            return $@"
(function () {{
  var grad = '{grad}';
  function apply() {{
    try {{
      if (!document.documentElement) return false;
      var bg = document.getElementById('jc-win-bg');
      if (!bg) {{
        bg = document.createElement('div');
        bg.id = 'jc-win-bg';
        bg.style.cssText = 'position:fixed;left:0;top:0;width:100vw;height:100vh;z-index:-1;background:' + grad + ';pointer-events:none;';
        (document.body || document.documentElement).appendChild(bg);
      }}
      if (!document.getElementById('jc-win-style')) {{
        var s = document.createElement('style');
        s.id = 'jc-win-style';
        s.textContent = '{css}';
        (document.head || document.documentElement).appendChild(s);
      }}
      return true;
    }} catch (e) {{ return false; }}
  }}
  if (!apply()) {{
    document.addEventListener('DOMContentLoaded', apply);
    window.addEventListener('load', apply);
    setTimeout(apply, 300);
  }}
}})();
";
        }
    }
}
