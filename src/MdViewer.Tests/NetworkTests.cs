using System.Drawing;
using System.Drawing.Imaging;
using System.Net;
using System.Net.Sockets;
using System.Text;
using MdViewer.App;
using MdViewer.Core.Markdown;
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
        SourceSecurityTests(server);
    }

    private static void SourceSecurityTests(TestServer server)
    {
        Harness.Suite("source security");

        Harness.Test("URLs with credentials, empty hosts or excessive length are rejected", () =>
        {
            Harness.False(DocumentSource.IsWebUrl("https://user:pass@example.com/a.md"), "userinfo");
            Harness.False(DocumentSource.IsWebUrl("http://example.com@evil.com/a.md"), "userinfo only");
            Harness.False(DocumentSource.IsWebUrl("http:///no-host.md"), "empty host");
            Harness.False(DocumentSource.IsWebUrl("https://example.com/" + new string('a', DocumentSource.MaxUrlLength)), "too long");
            Harness.False(DocumentSource.TryNormalize("https://user:pass@example.com/a.md", out _, out string? reason), "normalize rejects userinfo");
            Harness.Equal("invalid URL", reason ?? string.Empty, "userinfo reason");
            Harness.True(DocumentSource.IsWebUrl("https://example.com/docs/readme.md"), "normal URL accepted");
        });

        Harness.Test("file URIs with localhost normalize to local paths", () =>
        {
            Harness.True(DocumentSource.TryNormalize("file://localhost/C:/docs/a.md", out string local, out string? e1), "localhost: " + e1);
            Harness.Equal(@"C:\docs\a.md", local, "local path");
            Harness.True(DocumentSource.TryNormalize("file://server/share/docs/a.md", out string unc, out string? e2), "unc: " + e2);
            Harness.Equal(@"\\server\share\docs\a.md", unc, "unc path");
            Harness.False(DocumentSource.TryNormalize("file://localhost/", out _, out _), "bare localhost root refused");
        });

        Harness.Test("URL display names are sanitized for filesystem use", () =>
        {
            string con = DocumentSource.DisplayName("https://example.com/CON");
            Harness.False(string.Equals(con, "CON", StringComparison.OrdinalIgnoreCase), "reserved device name prefixed");
            Harness.True(con.StartsWith('_'), "underscore prefix: " + con);
            string longName = DocumentSource.DisplayName("https://example.com/" + new string('a', 400) + ".md");
            Harness.True(longName.Length <= DocumentSource.MaxFileNameLength, $"length {longName.Length}");
            string traversal = DocumentSource.DisplayName("https://example.com/%2e%2e");
            Harness.False(traversal is "." or "..", "dot segment not a traversal name");
            string slashed = DocumentSource.DisplayName("https://example.com/a%2Fb%5Cc.md");
            Harness.NotContains(slashed, "/", "no slash");
            Harness.NotContains(slashed, "\\", "no backslash");
            string ipv6 = DocumentSource.DisplayName("http://[::1]/");
            Harness.True(ipv6.Length > 0 && ipv6 != "untitled.md", "IPv6 host fallback: " + ipv6);
        });

        Harness.Test("private, loopback and link-local hosts are classified", () =>
        {
            foreach (string host in new[]
            {
                "localhost", "foo.localhost", "printer.local", "127.0.0.1", "10.1.2.3", "172.16.0.1", "172.31.255.255",
                "192.168.1.10", "169.254.169.254", "100.64.0.1", "0.0.0.0", "224.0.0.1", "::1", "fe80::1", "fc00::1", "fd12::1",
                "[::ffff:127.0.0.1]",
            })
            {
                Harness.True(DocumentSource.IsPrivateHost(host), host + " private");
            }

            foreach (string host in new[] { "example.com", "8.8.8.8", "93.184.216.34", "172.32.0.1", "2606:4700:4700::1111" })
            {
                Harness.False(DocumentSource.IsPrivateHost(host), host + " public");
            }
        });

        Harness.Test("UNC share roots are compared for cross-share policy", () =>
        {
            Harness.True(DocumentSource.TryGetUncShareRoot(@"\\server\share\docs\a.md", out string root1), "root 1");
            Harness.True(DocumentSource.TryGetUncShareRoot("//SERVER/Share/img/x.png", out string root2), "root 2");
            Harness.Equal(@"\\server\share", root1, "root");
            Harness.True(string.Equals(root1, root2, StringComparison.OrdinalIgnoreCase), "same share");
            Harness.True(DocumentSource.TryGetUncShareRoot(@"\\other\share\x.png", out string root3), "root 3");
            Harness.False(string.Equals(root1, root3, StringComparison.OrdinalIgnoreCase), "different share");
            Harness.False(DocumentSource.TryGetUncShareRoot(@"C:\docs\a.md", out _), "local is not UNC");
        });

        Harness.Test("redirect validation blocks unsafe hops", () =>
        {
            var http = new Uri("http://example.com/a");
            var https = new Uri("https://example.com/a");
            Harness.True(WebFetch.TryResolveRedirect(http, "/b", out Uri next, out string? e1), "relative: " + e1);
            Harness.Equal("http://example.com/b", next.AbsoluteUri, "relative resolved");
            Harness.True(WebFetch.TryResolveRedirect(http, "https://example.org/c", out Uri up, out string? e2), "http to https: " + e2);
            Harness.Equal("https://example.org/c", up.AbsoluteUri, "upgraded");
            Harness.False(WebFetch.TryResolveRedirect(https, "http://example.com/d", out _, out string? downgrade), "https to http refused");
            Harness.Contains(downgrade ?? string.Empty, "downgrade", "downgrade reason");
            Harness.False(WebFetch.TryResolveRedirect(http, "file:///C:/Windows/win.ini", out _, out string? file), "file scheme refused");
            Harness.Contains(file ?? string.Empty, "unsupported", "scheme reason");
            Harness.False(WebFetch.TryResolveRedirect(http, "http://user:pass@example.com/x", out _, out string? creds), "credentials refused");
            Harness.False(WebFetch.TryResolveRedirect(http, "http://example.com/a b", out _, out _), "whitespace refused");
            Harness.False(WebFetch.TryResolveRedirect(http, string.Empty, out _, out _), "empty location refused");
        });

        Harness.Test("fetcher refuses redirects to file URIs, credentials and loops", () =>
        {
            foreach ((string path, string expected) in new[]
            {
                ("/redirect-file", "unsupported"),
                ("/redirect-creds", "unsupported"),
                ("/loop", "too many redirects"),
            })
            {
                bool threw = false;
                try
                {
                    WebFetch.Fetch(server.BaseUrl + path, 1024 * 1024);
                }
                catch (Exception ex)
                {
                    threw = true;
                    Harness.Contains(ex.Message, expected, path + " message");
                }

                Harness.True(threw, path + " throws");
            }
        });

        Harness.Test("external images are blocked until the user allows them", () =>
        {
            using var cache = new ImageCache();
            ImageAsset blocked = cache.Resolve(server.BaseUrl + "/image.png", server.BaseUrl + "/docs/page.md");
            Harness.False(blocked.IsUsable, "blocked by default");
            Harness.Contains(blocked.Error ?? string.Empty, "external images are disabled", "disabled message");
            cache.AllowRemoteImages = true;
            ImageAsset allowed = cache.Resolve(server.BaseUrl + "/image.png", server.BaseUrl + "/docs/page.md");
            Harness.True(allowed.IsUsable, "allowed after consent: " + allowed.Error);
        });

        Harness.Test("DocumentImages spots external images, including relative ones in URL documents", () =>
        {
            MarkdownDocument localRemote = new MarkdownParser().Parse("![x](https://example.com/a.png)\n", MarkdownOptions.Default, @"C:\docs\a.md");
            Harness.True(DocumentImages.HasExternalImages(localRemote, @"C:\docs\a.md"), "local doc with absolute URL");
            MarkdownDocument localRelative = new MarkdownParser().Parse("![x](pic.png)\n", MarkdownOptions.Default, @"C:\docs\a.md");
            Harness.False(DocumentImages.HasExternalImages(localRelative, @"C:\docs\a.md"), "local relative image");
            MarkdownDocument webRelative = new MarkdownParser().Parse("![x](pic.png)\n", MarkdownOptions.Default, "https://example.com/docs/a.md");
            Harness.True(DocumentImages.HasExternalImages(webRelative, "https://example.com/docs/a.md"), "URL doc relative image");
            MarkdownDocument dataImage = new MarkdownParser().Parse("![x](data:image/png;base64,AAAA)\n");
            Harness.False(DocumentImages.HasExternalImages(dataImage, null), "data URI image");
            MarkdownDocument codeOnly = new MarkdownParser().Parse("```\n![x](https://example.com/a.png)\n```\n");
            Harness.False(DocumentImages.HasExternalImages(codeOnly, null), "code block is not an image");
        });

        Harness.Test("MainForm offers Allow external images only for documents using them", () =>
        {
            string? previous = AppSettings.DirectoryOverride;
            AppSettings.DirectoryOverride = Path.Combine(Path.GetTempPath(), "mdview-external-" + Guid.NewGuid().ToString("N"));
            L.Use("en");
            string withExternal = Path.Combine(Path.GetTempPath(), "mdview-ext-" + Guid.NewGuid().ToString("N") + ".md");
            string localOnly = Path.Combine(Path.GetTempPath(), "mdview-local-" + Guid.NewGuid().ToString("N") + ".md");
            File.WriteAllText(withExternal, "# External\n\n![x](http://127.0.0.1:9/pic.png)\n");
            File.WriteAllText(localOnly, "# Local\n\n![x](pic.png)\n");
            try
            {
                using var form = new MainForm(new AppSettings { Theme = "light", Mode = "rendered", Zoom = 1f, Outline = false });
                form.OpenFile(localOnly);
                Harness.False(form.ExternalImagesPromptVisible, "no prompt for local images");
                form.OpenFile(withExternal);
                Harness.True(form.ExternalImagesPromptVisible, "prompt visible for external images");
                Harness.True(form.ActiveUsesExternalImages, "document uses external images");
                Harness.False(form.ActiveAllowsExternalImages, "not allowed yet");
                form.AllowExternalImagesForActiveDocument();
                Harness.False(form.ExternalImagesPromptVisible, "prompt hidden after allowing");
                Harness.True(form.ActiveAllowsExternalImages, "allowed flag set");
            }
            finally
            {
                AppSettings.DirectoryOverride = previous;
                try
                {
                    File.Delete(withExternal);
                    File.Delete(localOnly);
                }
                catch
                {
                    // best effort
                }
            }
        });

        Harness.Test("remote images on private hosts are blocked from local and public documents", () =>
        {
            using var cache = new ImageCache { AllowRemoteImages = true };
            ImageAsset localDoc = cache.Resolve(server.BaseUrl + "/image.png", @"C:\docs");
            Harness.False(localDoc.IsUsable, "local doc cannot reach loopback");
            Harness.Contains(localDoc.Error ?? string.Empty, "private", "private reason");

            ImageAsset publicDoc = cache.Resolve(server.BaseUrl + "/image.png", "http://example.com/docs/page.md");
            Harness.False(publicDoc.IsUsable, "public document cannot reach loopback");
            Harness.Contains(publicDoc.Error ?? string.Empty, "private", "public doc private reason");

            ImageAsset insecure = cache.Resolve("http://example.com/pic.png", "https://example.com/docs/page.md");
            Harness.False(insecure.IsUsable, "https document cannot load http image");
            Harness.Contains(insecure.Error ?? string.Empty, "insecure", "mixed content reason");

            ImageAsset invalid = cache.Resolve("https://user:pass@example.com/pic.png", "https://example.com/docs/page.md");
            Harness.False(invalid.IsUsable, "credentials in image URL rejected");
            Harness.Contains(invalid.Error ?? string.Empty, "invalid URL", "credentials reason");

            Harness.True(DocumentSource.ResolvesToPrivateHost("127.0.0.1"), "literal loopback resolves private");
            Harness.True(DocumentSource.ResolvesToPrivateHost("localhost"), "localhost resolves private");
            Harness.False(DocumentSource.ResolvesToPrivateHost("8.8.8.8"), "public literal not private");
        });

        Harness.Test("image redirects to another private host are blocked", () =>
        {
            using var cache = new ImageCache { AllowRemoteImages = true };
            ImageAsset asset = cache.Resolve(server.BaseUrl + "/redirect-localhost.png", server.BaseUrl + "/docs/page.md");
            Harness.False(asset.IsUsable, "redirect blocked");
            Harness.Contains(asset.Error ?? string.Empty, "blocked", "redirect block reason");
        });

        Harness.Test("SMB images cannot jump to another share", () =>
        {
            using var cache = new ImageCache();
            ImageAsset other = cache.Resolve(@"\\other\share\image.png", @"\\host\share\docs");
            Harness.False(other.IsUsable, "other share blocked");
            Harness.Contains(other.Error ?? string.Empty, "another share", "cross-share reason");
            Harness.True(DocumentSource.IsPrivateHost("192.168.0.10"), "private host helper");
        });

        Harness.Test("per-layout remote image budget stops request floods", () =>
        {
            using var cache = new ImageCache { AllowRemoteImages = true };
            cache.BeginLayout();
            ImageAsset? last = null;
            for (int i = 0; i < ImageCache.MaxRemoteRequestsPerLayout + 1; i++)
            {
                last = cache.Resolve(server.BaseUrl + "/missing-" + i + ".png", server.BaseUrl + "/docs/page.md");
            }

            Harness.Contains(last?.Error ?? string.Empty, "limit reached", "budget error");
            cache.BeginLayout();
            ImageAsset fresh = cache.Resolve(server.BaseUrl + "/missing-fresh.png", server.BaseUrl + "/docs/page.md");
            Harness.Contains(fresh.Error ?? string.Empty, "404", "budget resets per layout");
        });

        Harness.Test("exported HTML drops UNC and protocol-relative URLs", () =>
        {
            string md = "![img](\\\\server\\share\\pic.png)\n\n[doc](//server/share/doc.md)\n\n[web](https://example.com)\n\n[rel](other.md)\n";
            string html = MdViewer.Core.Markdown.HtmlExporter.ToHtml(new MdViewer.Core.Markdown.MarkdownParser().Parse(md));
            Harness.NotContains(html, "server\\share", "UNC image stripped");
            Harness.NotContains(html, "//server/share", "protocol-relative link stripped");
            Harness.Contains(html, "href=\"https://example.com\"", "web link kept");
            Harness.Contains(html, "href=\"other.md\"", "relative link kept");
        });

        Harness.Test("links with credentials are not treated as web links", () =>
        {
            Harness.False(LinkPolicy.IsAllowedWebUrl("https://user:pass@example.com/a"), "credentials rejected");
            Harness.False(LinkPolicy.IsAllowedWebUrl("https://example.com/" + new string('a', DocumentSource.MaxUrlLength)), "too long rejected");
            Harness.True(LinkPolicy.IsAllowedWebUrl("https://example.com/a"), "plain URL allowed");
        });

        Harness.Test("over-long charset names are ignored", () =>
        {
            byte[] bytes = Encoding.UTF8.GetBytes("Привет");
            TextFileContent content = TextFile.Decode(bytes, new string('x', 200));
            Harness.Equal(TextEncodingKind.Utf8, content.Encoding, "fallback to UTF-8 sniffing");
            Harness.Equal("Привет", content.Text, "text intact");
        });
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
            Harness.Equal("device path", device ?? string.Empty, "device reason");
            Harness.False(DocumentSource.TryNormalize(string.Empty, out _, out _), "empty refused");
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

        Harness.Test("loads an absolute http image from a document on the same host", () =>
        {
            using var cache = new ImageCache { AllowRemoteImages = true };
            ImageAsset asset = cache.Resolve(server.BaseUrl + "/image.png", server.BaseUrl + "/docs/page.md");
            Harness.True(asset.IsUsable, "bitmap: " + asset.Error);
            Harness.Equal(4, asset.PixelSize.Width, "width");
            Harness.Equal(2, asset.PixelSize.Height, "height");
            Harness.Equal("image.png", asset.DisplayName, "name");
        });

        Harness.Test("resolves a relative image against the document URL", () =>
        {
            using var cache = new ImageCache { AllowRemoteImages = true };
            ImageAsset asset = cache.Resolve("image.png", server.BaseUrl + "/relative/page.md");
            Harness.True(asset.IsUsable, "bitmap: " + asset.Error);
            Harness.Equal(4, asset.PixelSize.Width, "width");
        });

        Harness.Test("reports a missing remote image", () =>
        {
            using var cache = new ImageCache { AllowRemoteImages = true };
            ImageAsset asset = cache.Resolve(server.BaseUrl + "/missing.png", server.BaseUrl + "/docs/page.md");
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
            _ = Task.Run(AcceptLoop, _stop.Token);
        }

        public int Port { get; }

        public string BaseUrl => "http://127.0.0.1:" + Port.ToString(System.Globalization.CultureInfo.InvariantCulture);

        public void Dispose()
        {
            _stop.Cancel();
            _listener.Stop();
            _stop.Dispose();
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

                await collected.WriteAsync(buffer.AsMemory(0, read)).ConfigureAwait(false);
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
                        await stream.WriteAsync(head, _stop.Token).ConfigureAwait(false);
                        await stream.WriteAsync(body, _stop.Token).ConfigureAwait(false);
                        await stream.FlushAsync(_stop.Token).ConfigureAwait(false);
                    }
                }
                catch
                {
                    // a dropped test connection is not fatal
                }
            }
        }

        private (int Status, string ContentType, byte[] Body, string? Location) Route(string path)
        {
            switch (path)
            {
                case "/hello.md":
                    return (200, "text/markdown; charset=utf-8", Encoding.UTF8.GetBytes("# Hello\n\nRemote body\n"), null);

                case "/redirect":
                    return (302, "text/plain", [], "/hello.md");

                case "/redirect-file":
                    return (302, "text/plain", [], "file:///C:/Windows/win.ini");

                case "/redirect-creds":
                    return (302, "text/plain", [], "http://user:pass@127.0.0.1:" + Port.ToString(System.Globalization.CultureInfo.InvariantCulture) + "/hello.md");

                case "/loop":
                    return (302, "text/plain", [], "/loop");

                case "/redirect-localhost.png":
                    return (302, "text/plain", [], "http://localhost:" + Port.ToString(System.Globalization.CultureInfo.InvariantCulture) + "/image.png");

                case "/cp1251.md":
                    return (200, "text/markdown; charset=windows-1251", TextFile.Encode("# Привет", TextEncodingKind.Windows1251), null);

                case "/image.png":
                case "/relative/image.png":
                    return (200, "image/png", _png, null);

                default:
                    return (404, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("not found"), null);
            }
        }
    }
}
