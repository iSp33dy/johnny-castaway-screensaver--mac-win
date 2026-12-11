using System;
using System.IO;
using System.Windows;
using System.Windows.Input;
using Microsoft.Web.WebView2.Core;

namespace JohnnyCastaway
{
    public partial class SaverWindow : Window
    {
        private bool _ready;
        private DateTime _startTime;
        private Point _lastPos;
        private bool _hasLast;
        private LocalServer _server;

        public SaverWindow()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            Closed += OnClosed;
            MouseMove += OnMouseMove;
            KeyDown += OnKeyDown;
            MouseDown += OnMouseDown;
        }

        private static void Log(string msg)
        {
            try { File.AppendAllText(Path.Combine(Path.GetTempPath(), "johnny-saver.log"), DateTime.Now.ToString("HH:mm:ss") + " " + msg + "\n"); } catch { }
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            _startTime = DateTime.Now;
            Log("loaded");
            try
            {
                var webDir = Path.Combine(AppContext.BaseDirectory, "web");
                _server = new LocalServer(webDir);
                _server.Start();
                Log("server=" + _server.Url + " webDir exists=" + Directory.Exists(webDir));

                var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(Path.GetTempPath(), "JohnnyCastaway-WebView2"));
                await Web.EnsureCoreWebView2Async(env);
                var core = Web.CoreWebView2;
                core.Settings.AreDefaultContextMenusEnabled = false;
                core.Settings.AreDevToolsEnabled = false;
                core.Settings.IsStatusBarEnabled = false;
                core.Settings.IsZoomControlEnabled = false;

                core.WebResourceResponseReceived += (_, args) =>
                {
                    if (args.Response.StatusCode >= 400) Log("http " + args.Response.StatusCode + " " + args.Request.Uri);
                };
                await core.AddScriptToExecuteOnDocumentCreatedAsync(SaverConfig.BuildSeedScript(false));
                await core.AddScriptToExecuteOnDocumentCreatedAsync(SaverConfig.BuildStyleScript());
                core.NavigationCompleted += async (_, args) =>
                {
                    Log("navigation completed ok=" + args.IsSuccess + " err=" + args.WebErrorStatus);
                    try
                    {
                        var js = "JSON.stringify({w:window.innerWidth,h:window.innerHeight,root:(document.getElementById('root')||{}).offsetWidth||-1,canvases:document.querySelectorAll('canvas').length})";
                        var r = await core.ExecuteScriptAsync(js);
                        Log("page: " + r);
                    }
                    catch (Exception ex) { Log("probe error: " + ex.Message); }
                };
                core.Navigate(_server.Url + "index.html?saver");
                _ready = true;
                Log("navigate requested");
            }
            catch (Exception ex)
            {
                Log("ERROR: " + ex);
                MessageBox.Show("Johnny Castaway konnte nicht starten:\n" + ex.Message, "Johnny Castaway");
                Application.Current.Shutdown();
            }
        }

        private void OnClosed(object sender, EventArgs e)
        {
            _server?.Stop();
            Log("window closed");
        }

        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            if (!_ready) return;
            if ((DateTime.Now - _startTime).TotalSeconds < 3) return;
            var p = e.GetPosition(this);
            if (!_hasLast) { _hasLast = true; _lastPos = p; return; }
            if (Math.Abs(p.X - _lastPos.X) > 12 || Math.Abs(p.Y - _lastPos.Y) > 12) { Log("mouse close"); Close(); }
        }

        private void OnKeyDown(object sender, KeyEventArgs e) { if (_ready) { Log("key close"); Close(); } }
        private void OnMouseDown(object sender, MouseButtonEventArgs e) { if (_ready) { Log("click close"); Close(); } }
    }
}
