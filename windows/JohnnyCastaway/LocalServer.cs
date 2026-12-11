using System;
using System.IO;
using System.Net;
using System.Threading.Tasks;

namespace JohnnyCastaway
{
    public class LocalServer
    {
        private HttpListener _listener;
        private readonly string _root;
        private int _port;

        public LocalServer(string root) { _root = root; }
        public string Url => $"http://127.0.0.1:{_port}/";

        public void Start()
        {
            for (int port = 51234; port < 51334; port++)
            {
                try
                {
                    var l = new HttpListener();
                    l.Prefixes.Add($"http://127.0.0.1:{port}/");
                    l.Start();
                    _listener = l;
                    _port = port;
                    _ = Task.Run(Serve);
                    return;
                }
                catch { }
            }
            throw new Exception("Kein freier Port für den lokalen Server.");
        }

        private async Task Serve()
        {
            while (_listener != null && _listener.IsListening)
            {
                HttpListenerContext ctx;
                try { ctx = await _listener.GetContextAsync(); }
                catch { break; }
                _ = Task.Run(() => Handle(ctx));
            }
        }

        private void Handle(HttpListenerContext ctx)
        {
            try
            {
                var path = ctx.Request.Url.AbsolutePath.TrimStart('/');
                if (string.IsNullOrEmpty(path)) path = "index.html";
                var file = Path.Combine(_root, path.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(file))
                {
                    ctx.Response.StatusCode = 404;
                    ctx.Response.Close();
                    return;
                }
                var bytes = File.ReadAllBytes(file);
                ctx.Response.ContentType = Mime(path);
                ctx.Response.ContentLength64 = bytes.Length;
                ctx.Response.OutputStream.Write(bytes, 0, bytes.Length);
                ctx.Response.OutputStream.Close();
            }
            catch { try { ctx.Response.Abort(); } catch { } }
        }

        private static string Mime(string path)
        {
            var ext = Path.GetExtension(path).ToLowerInvariant();
            switch (ext)
            {
                case ".html": return "text/html; charset=utf-8";
                case ".js": return "text/javascript";
                case ".css": return "text/css";
                case ".json": return "application/json";
                case ".png": return "image/png";
                case ".jpg": return "image/jpeg";
                case ".webp": return "image/webp";
                case ".woff2": return "font/woff2";
                case ".ico": return "image/x-icon";
                default: return "application/octet-stream";
            }
        }

        public void Stop() { try { _listener?.Stop(); } catch { } }
    }
}
