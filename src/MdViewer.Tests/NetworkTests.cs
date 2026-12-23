using System.Drawing;
using System.Drawing.Imaging;
using System.Net;
using System.Net.Sockets;
using System.Text;
using MdViewer.App;
using MdViewer.Core.Text;
using MdViewer.Render.Media;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

/// <summary>URL and SMB source handling: address policy, HTTP fetching, charset, remote images.</summary>
public static class NetworkTests
{
    public static void Run()
    {
        DocumentSourceTests();
        CharsetTests();
        using TestServer server = new();
        WebFetchTests(server);
        RemoteImageTests(server);
        FormUrlTests(server);
        ExportGuardTests();
    }

    private static void DocumentSourceTests()
    {
        Harness.Suite("document source");

        Harness.Test("normalizes URLs, file URIs and SMB paths", () =>
        {
            Harness.True(DocumentSource.TryNormalize("https://example.com/docs/readme.md#part", out string url, out string? e1), "url: " + e1);
            Harness.Equal("https://example.com/docs/readme.md", url, "fragment stripped");
            Harness.True(DocumentSource.IsWebUrl(url), "web kind");

            Harness.True(DocumentSource.TryNormalize("file:///C:/docs/a.md", out string file, out string? e2), "file uri: " + e2);
            Harness.Equal(@"C:\docs\a.md", file, "file uri to path");

            Harness.True(DocumentSource.TryNormalize(@"\\server\share\dir\a.md", out string unc, out string? e3), "unc: " + e3);
            Harness.Equal(@"\\server\share\dir\a.md", unc, "unc preserved");
            Harness.True(PathGuard.IsNetworkPath(unc), "unc detected");
            Harness.Equal(DocumentSourceKind.NetworkFile, DocumentSource.KindOf(unc), "network kind");
        });

        Harness.Test("rejects unsupported schemes and device paths", () =>
        {
            Harness.False(DocumentSource.TryNormalize("ftp://example.com/a.md", out _, out string? scheme), "ftp refused");
            Harness.Contains(scheme ?? string.Empty, "unsupported", "scheme reason");
            Harness.False(DocumentSource.TryNormalize(@"\\.\pipe\evil.md", out _, out string? device), "device refused");
            Harness.Equal("device path", device, "device reason");
            Harness.False(DocumentSource.TryNormalize("", out _, out _), "empty refused");
        });

        Harness.Test("derives display name and location for URLs", () =>
        {
            Harness.Equal("readme.md", DocumentSource.DisplayName("https://example.com/docs/readme.md?raw=1"), "file name");
            Harness.Equal("example.com", DocumentSource.DisplayName("https://example.com/"), "host fallback");
            Harness.Equal("Привет.md", DocumentSource.DisplayName("https://example.com/%D0%9F%D1%80%D0%B8%D0%B2%D0%B5%D1%82.md"), "unescaped");
            Harness.Equal("example.com/docs", DocumentSource.Location("https://example.com/docs/readme.md"), "location");
            Harness.Equal("https://example.com/docs/readme.md", DocumentSource.BaseDirectoryOrUrl("https://example.com/docs/readme.md"), "base url");
        });

        Harness.Test("resolves relative web references", () =>
        {
            Harness.True(DocumentSource.TryResolveWebReference("https://example.com/docs/a/b.md", "../c.png", out string resolved), "resolved");
            Harness.Equal("https://example.com/docs/c.png", resolved, "relative");
            Harness.True(DocumentSource.TryResolveWebReference("https://example.com/docs/a/b.md", "/root.md", out string root), "root relative");
            Harness.Equal("https://example.com/root.md", root, "root");
            Harness.False(DocumentSource.TryResolveWebReference("https://example.com/docs/a.md", "file:///C:/x.md", out _), "file blocked");
            Harness.False(DocumentSource.TryResolveWebReference("https://example.com/docs/a.md", "javascript:alert(1)", out _), "javascript blocked");
        });
    }

    private static void CharsetTests()
    {
        Harness.Suite("charset hints");

        Harness.Test("HTTP charset windows-1251 decodes Russian text", () =>
        {
            byte[] bytes = TextFile.Encode("Привет", TextEncodingKind.Windows1251);
            TextFileContent content = TextFile.Decode(bytes, "windows-1251");
            Harness.Equal(TextEncodingKind.Windows1251, content.Encoding, "kind");
            Harness.Equal("Привет", content.Text, "text");
        });

        Harness.Test("unknown-code-page charset is honoured and labelled", () =>
        {
            byte[] bytes = TextFile.Encode("Привет", TextEncodingKind.Other, "koi8-r");
            TextFileContent content = TextFile.Decode(bytes, "koi8-r");
            Harness.Equal(TextEncodingKind.Other, content.Encoding, "kind");
            Harness.Equal("koi8-r", content.EncodingName ?? string.Empty, "name");
            Harness.Equal("Привет", content.Text, "text");
            Harness.Equal("koi8-r", TextFile.DisplayName(content.Encoding, content.EncodingName), "label");
        });

        Harness.Test("BOM wins over a conflicting charset hint", () =>
        {
            byte[] bytes = [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes("Привет")];
            TextFileContent content = TextFile.Decode(bytes, "windows-1251");
            Harness.Equal(TextEncodingKind.Utf8Bom, content.Encoding, "kind");
            Harness.Equal("Привет", content.Text, "text");
        });
    }

    private static void WebFetchTests(TestServer server)
    {
        Harness.Suite("web fetch");

        Harness.Test("fetches a markdown document", () =>
        {
            WebFetchResult result = WebFetch.Fetch(server.BaseUrl + "/hello.md", 1024 * 1024);
            Harness.Equal(server.BaseUrl + "/hello.md", DocumentSource.NormalizeWebUri(result.FinalUri), "final url");
            Harness.Equal("# Hello\n\nRemote body\n", Encoding.UTF8.GetString(result.Bytes), "body");
            Harness.Equal("utf-8", result.Charset ?? string.Empty, "charset");
        });

        Harness.Test("follows a redirect and reports the final URL", () =>
        {
            WebFetchResult result = WebFetch.Fetch(server.BaseUrl + "/redirect", 1024 * 1024);
            Harness.Equal(server.BaseUrl + "/hello.md", DocumentSource.NormalizeWebUri(result.FinalUri), "final url");
            Harness.Contains(Encoding.UTF8.GetString(result.Bytes), "# Hello", "body");
        });

        Harness.Test("reports HTTP errors", () =>
        {
            bool threw = false;
            try
            {
                WebFetch.Fetch(server.BaseUrl + "/missing", 1024 * 1024);
            }
            catch (Exception ex)
            {
                threw = true;
                Harness.Contains(ex.Message, "404", "status in message");
            }

            Harness.True(threw, "404 throws");
        });

        Harness.Test("refuses a response above the byte cap", () =>
        {
            bool threw = false;
            try
            {
                WebFetch.Fetch(server.BaseUrl + "/hello.md", 10);
            }
            catch (Exception ex)
            {
                threw = true;
                Harness.Contains(ex.Message, "too large", "cap message");
            }

            Harness.True(threw, "oversized throws");
        });

        Harness.Test("rejects non-http schemes", () =>
        {
            bool threw = false;
            try
            {
                WebFetch.Fetch("file:///C:/docs/a.md", 1024);
            }
            catch (Exception ex)
            {
                threw = true;
                Harness.Contains(ex.Message, "http", "scheme message");
            }

            Harness.True(threw, "file scheme throws");
        });
    }

    private static void RemoteImageTests(TestServer server)
    {
        Harness.Suite("remote images");

        Harness.Test("loads an absolute http image", () =>
        {
            using var cache = new ImageCache();
            ImageAsset asset = cache.Resolve(server.BaseUrl + "/image.png", @"C:\docs");
            Harness.True(asset.IsUsable, "bitmap: " + asset.Error);
            Harness.Equal(4, asset.PixelSize.Width, "width");
            Harness.Equal(2, asset.PixelSize.Height, "height");
            Harness.Equal("image.png", asset.DisplayName, "name");
        });

        Harness.Test("resolves a relative image against the document URL", () =>
        {
            using var cache = new ImageCache();
            ImageAsset asset = cache.Resolve("image.png", server.BaseUrl + "/relative/page.md");
            Harness.True(asset.IsUsable, "bitmap: " + asset.Error);
            Harness.Equal(4, asset.PixelSize.Width, "width");
        });

        Harness.Test("reports a missing remote image", () =>
        {
            using var cache = new ImageCache();
            ImageAsset asset = cache.Resolve(server.BaseUrl + "/missing.png", @"C:\docs");
            Harness.False(asset.IsUsable, "no bitmap");
            Harness.Contains(asset.Error ?? string.Empty, "404", "error");
        });
    }

    private static void FormUrlTests(TestServer server)
    {
        Harness.Suite("url documents");

        Harness.Test("MainForm opens a document from an http URL", () =>
        {
            string? previous = AppSettings.DirectoryOverride;
            AppSettings.DirectoryOverride = Path.Combine(Path.GetTempPath(), "mdview-url-" + Guid.NewGuid().ToString("N"));
            L.Use("en");
            try
            {
                using var form = new MainForm(new AppSettings { Theme = "light", Mode = "rendered", Zoom = 1f, Outline = false });
                form.OpenFile(server.BaseUrl + "/redirect");
                Harness.Equal(server.BaseUrl + "/hello.md", form.ActivePath ?? string.Empty, "final URL stored");
                Harness.Contains(form.ActiveText, "# Hello", "text loaded");
                Harness.Equal(1, form.TabCount, "one tab");
            }
            finally
            {
                AppSettings.DirectoryOverride = previous;
            }
        });

        Harness.Test("MainForm decodes a windows-1251 response via its charset", () =>
        {
            string? previous = AppSettings.DirectoryOverride;
            AppSettings.DirectoryOverride = Path.Combine(Path.GetTempPath(), "mdview-url-" + Guid.NewGuid().ToString("N"));
            L.Use("en");
            try
            {
                using var form = new MainForm(new AppSettings { Theme = "light", Mode = "rendered", Zoom = 1f, Outline = false });
                form.OpenFile(server.BaseUrl + "/cp1251.md");
                Harness.Contains(form.ActiveText, "Привет", "1251 body decoded");
                Harness.Equal("Windows-1251", form.ActiveEncoding, "encoding label");
            }
            finally
            {
                AppSettings.DirectoryOverride = previous;
            }
        });
    }

    private static void ExportGuardTests()
    {
        Harness.Suite("export guard");

        Harness.Test("URL source export does not compare path with source", () =>
        {
            string dir = Path.Combine(Path.GetTempPath(), "mdview-export-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            string target = Path.Combine(dir, "out.html");
            try
            {
                Harness.Equal(0, OutputGuard.ValidateExport("https://example.com/docs/a.md", target, force: false), "new output allowed");
                File.WriteAllText(target, "old");
                Harness.Equal(3, OutputGuard.ValidateExport("https://example.com/docs/a.md", target, force: false), "existing refused");
                Harness.Equal(0, OutputGuard.ValidateExport("https://example.com/docs/a.md", target, force: true), "force allowed");
            }
            finally
            {
                try
                {
                    Directory.Delete(dir, recursive: true);
                }
                catch
                {
                    // best effort
                }
            }
        });
    }

    /// <summary>Minimal loopback HTTP server for deterministic fetch tests (no ACL, no dependency).</summary>
    private sealed class TestServer : IDisposable
    {
        private readonly TcpListener _listener;
        private readonly CancellationTokenSource _stop = new();
        private readonly byte[] _png;

        public TestServer()
        {
            using (var bitmap = new Bitmap(4, 2))
            using (var stream = new MemoryStream())
            {
                bitmap.Save(stream, ImageFormat.Png);
                _png = stream.ToArray();
            }

            _listener = new TcpListener(IPAddress.Loopback, 0);
            _listener.Start();
            Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
            _ = Task.Run(AcceptLoop);
        }

        public int Port { get; }

        public string BaseUrl => "http://127.0.0.1:" + Port.ToString(System.Globalization.CultureInfo.InvariantCulture);

        private async Task AcceptLoop()
        {
            while (!_stop.IsCancellationRequested)
            {
                TcpClient client;
                try
                {
                    client = await _listener.AcceptTcpClientAsync(_stop.Token).ConfigureAwait(false);
                }
                catch
                {
                    break;
                }

                try
                {
                    using (client)
                    using (NetworkStream stream = client.GetStream())
                    {
                        string path = await ReadRequestPath(stream).ConfigureAwait(false);
                        (int status, string contentType, byte[] body, string? location) = Route(path);
                        string reason = status switch
                        {
                            200 => "OK",
                            302 => "Found",
                            404 => "Not Found",
                            _ => "Error",
                        };
                        var headers = new StringBuilder();
                        headers.Append($"HTTP/1.1 {status} {reason}\r\n");
                        headers.Append($"Content-Type: {contentType}\r\n");
                        headers.Append($"Content-Length: {body.Length}\r\n");
                        headers.Append("Connection: close\r\n");
                        if (location is not null)
                        {
                            headers.Append($"Location: {location}\r\n");
                        }

                        headers.Append("\r\n");
                        byte[] head = Encoding.ASCII.GetBytes(headers.ToString());
                        await stream.WriteAsync(head).ConfigureAwait(false);
                        await stream.WriteAsync(body).ConfigureAwait(false);
                        await stream.FlushAsync().ConfigureAwait(false);
                    }
                }
                catch
                {
                    // a dropped test connection is not fatal
                }
            }
        }

        private static async Task<string> ReadRequestPath(NetworkStream stream)
        {
            byte[] buffer = new byte[4096];
            using var collected = new MemoryStream();
            while (collected.Length < 16 * 1024)
            {
                int read = await stream.ReadAsync(buffer).ConfigureAwait(false);
                if (read <= 0)
                {
                    break;
                }

                collected.Write(buffer, 0, read);
                string text = Encoding.ASCII.GetString(collected.ToArray());
                int end = text.IndexOf("\r\n", StringComparison.Ordinal);
                if (end > 0)
                {
                    string line = text[..end];
                    string[] parts = line.Split(' ');
                    return parts.Length >= 2 ? parts[1] : "/";
                }
            }

            return "/";
        }

        private (int Status, string ContentType, byte[] Body, string? Location) Route(string path)
        {
            switch (path)
            {
                case "/hello.md":
                    return (200, "text/markdown; charset=utf-8", Encoding.UTF8.GetBytes("# Hello\n\nRemote body\n"), null);

                case "/redirect":
                    return (302, "text/plain", [], "/hello.md");

                case "/cp1251.md":
                    return (200, "text/markdown; charset=windows-1251", TextFile.Encode("# Привет", TextEncodingKind.Windows1251), null);

                case "/image.png":
                case "/relative/image.png":
                    return (200, "image/png", _png, null);

                default:
                    return (404, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("not found"), null);
            }
        }

        public void Dispose()
        {
            _stop.Cancel();
            _listener.Stop();
            _stop.Dispose();
        }
    }
}
