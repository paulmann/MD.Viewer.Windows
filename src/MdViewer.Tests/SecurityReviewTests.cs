using System.Drawing;
using System.Drawing.Imaging;
using System.Net;
using MdViewer.App;
using MdViewer.Core.Markdown;
using MdViewer.Core.Text;
using MdViewer.Render.Media;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

/// <summary>Regression checks for the 1.6.3 security review findings (MDV-001 … MDV-009 and extras).</summary>
public static class SecurityReviewTests
{
    public static void Run()
    {
        LinkNetworkPolicyTests();
        ShellAllowlistTests();
        DnsAndAddressTests();
        ImageCacheHardeningTests();
        RemoteTimeBudgetTests();
        ReloadLimitTests();
        ExportSlashTests();
        CliRemoteImagesTests();
        GuiOutputConsentTests();
    }

    private static void LinkNetworkPolicyTests()
    {
        Harness.Suite("review link network policy");

        Harness.Test("resolved targets report whether they are network paths", () =>
        {
            Harness.True(LinkPolicy.TryResolveLocal(@"\\server\share\report.md", @"C:\docs", out string unc, out string? r1, out bool net1), "unc: " + r1);
            Harness.Equal(@"\\server\share\report.md", unc, "unc path");
            Harness.True(net1, "UNC flagged as network");

            Harness.True(LinkPolicy.TryResolveLocal("//server/share/report.md", @"C:\docs", out _, out _, out bool net2), "slashed UNC");
            Harness.True(net2, "slashed UNC flagged");

            Harness.True(LinkPolicy.TryResolveLocal("file://server/share/report.md", @"C:\docs", out _, out _, out bool net3), "file URI UNC");
            Harness.True(net3, "file URI UNC flagged");

            Harness.True(LinkPolicy.TryResolveLocal("notes.md", @"C:\docs", out _, out _, out bool net4), "local relative");
            Harness.False(net4, "local relative is not network");

            Harness.True(LinkPolicy.TryResolveLocal(@"C:\docs\notes.md", @"C:\docs", out _, out _, out bool net5), "local absolute");
            Harness.False(net5, "local absolute is not network");
        });

        Harness.Test("a local document blocks UNC links before any network probe", () =>
        {
            Harness.False(
                LinkPolicy.IsNetworkLinkAllowed(@"C:\docs\readme.md", @"\\evil.example.com\share\report.md", out string? reason),
                "local doc blocks UNC link");
            Harness.Contains(reason ?? string.Empty, "local", "local-document reason");
            Harness.True(LinkPolicy.IsNetworkLinkAllowed(@"C:\docs\readme.md", @"C:\docs\other.md", out _), "local link allowed by network policy");
        });

        Harness.Test("an SMB document may link only within its own share", () =>
        {
            Harness.True(
                LinkPolicy.IsNetworkLinkAllowed(@"\\host\share\docs\readme.md", @"\\host\share\report.md", out string? r1),
                "same share allowed: " + r1);
            Harness.False(
                LinkPolicy.IsNetworkLinkAllowed(@"\\host\share\docs\readme.md", @"\\other\share\report.md", out string? r2),
                "other server blocked");
            Harness.Contains(r2 ?? string.Empty, "another share", "server reason");
            Harness.False(
                LinkPolicy.IsNetworkLinkAllowed(@"\\host\share\docs\readme.md", @"\\host\other\report.md", out string? r3),
                "other share same server blocked");
            Harness.Contains(r3 ?? string.Empty, "another share", "share reason");
        });
    }

    private static void ShellAllowlistTests()
    {
        Harness.Suite("review shell allowlist");

        Harness.Test("only images and PDF may reach ShellExecute", () =>
        {
            foreach (string path in new[] { "a.png", "a.jpg", "a.JPEG", "a.gif", "a.webp", "a.pdf" })
            {
                Harness.True(LinkPolicy.IsShellOpenAllowed(path), path + " allowed");
            }

            foreach (string path in new[]
            {
                "a.md", "a.txt", "a.html", "a.htm", "a.svg", "a.search-ms", "a.settingcontent-ms",
                "a.msixbundle", "a.appinstaller", "a.appx", "a.exe", "a.lnk", "a.scr",
                "noextension", "a.png.exe", "a.md:stream",
            })
            {
                Harness.False(LinkPolicy.IsShellOpenAllowed(path), path + " blocked");
            }
        });

        Harness.Test("the dangerous-extension block list covers handler and installer types", () =>
        {
            foreach (string ext in new[]
            {
                ".search-ms", ".settingcontent-ms", ".msixbundle", ".appinstaller", ".website",
                ".library-ms", ".contact", ".diagpkg",
            })
            {
                Harness.True(LinkPolicy.IsExecutableExtension("file" + ext), ext + " dangerous");
            }
        });
    }

    private static void DnsAndAddressTests()
    {
        Harness.Suite("review dns and address policy");

        Harness.Test("reserved and IPv4-compatible IPv6 addresses are private", () =>
        {
            foreach (string host in new[]
            {
                "::", "::127.0.0.1", "64:ff9b::7f00:1", "192.0.2.5", "192.0.0.1", "255.255.255.255",
            })
            {
                Harness.True(DocumentSource.IsPrivateHost(host), host + " private");
            }

            Harness.False(DocumentSource.IsPrivateHost("8.8.4.4"), "public IPv4");
            Harness.False(DocumentSource.IsPrivateHost("2606:4700:4700::1111"), "public IPv6");
        });

        Harness.Test("host resolution uses a bounded TTL cache and fails closed", () =>
        {
            DocumentSource.ClearHostCache();
            Harness.True(DocumentSource.TryResolveHostAddresses("127.0.0.1", out IPAddress[] loopback), "literal resolves");
            Harness.Equal(1, loopback.Length, "one address");
            Harness.Equal("127.0.0.1", loopback[0].ToString(), "loopback address");
            Harness.False(DocumentSource.TryResolveHostAddresses(string.Empty, out _), "empty host does not resolve");
            Harness.True(DocumentSource.ResolvesToPrivateHost(string.Empty), "empty host is private");
            Harness.True(DocumentSource.ResolvesToPrivateHost("nonexistent.invalid"), "unresolvable host fails closed");
            DocumentSource.ClearHostCache();
        });
    }

    private static byte[] MakePng(int width, int height)
    {
        using var bitmap = new Bitmap(width, height);
        using var stream = new MemoryStream();
        bitmap.Save(stream, ImageFormat.Png);
        return stream.ToArray();
    }

    private static string MakeDataUri(int width, int height) =>
        "data:image/png;base64," + Convert.ToBase64String(MakePng(width, height));

    private static void ImageCacheHardeningTests()
    {
        Harness.Suite("review image cache hardening");

        Harness.Test("image signatures are restricted to PNG, JPEG, GIF and WebP", () =>
        {
            Harness.True(ImageCache.IsSupportedImageSignature(MakePng(2, 2)), "png");
            Harness.True(ImageCache.IsSupportedImageSignature([0xFF, 0xD8, 0xFF, 0xE0]), "jpeg");
            Harness.True(ImageCache.IsSupportedImageSignature("GIF89a"u8), "gif");
            Harness.True(ImageCache.IsSupportedImageSignature("RIFF\0\0\0\0WEBP"u8), "webp");
            Harness.False(ImageCache.IsSupportedImageSignature("BM........"u8), "bmp");
            Harness.False(ImageCache.IsSupportedImageSignature([0x49, 0x49, 0x2A, 0x00]), "tiff");
            Harness.False(ImageCache.IsSupportedImageSignature([0x01, 0x00, 0x00, 0x00]), "emf");
            Harness.False(ImageCache.IsSupportedImageSignature([0xD7, 0xCD, 0xC6, 0x9A]), "wmf");
        });

        Harness.Test("unsupported image formats are refused before decoding", () =>
        {
            using var cache = new ImageCache();
            byte[] fakeBmp = [0x42, 0x4D, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00];
            string data = "data:image/bmp;base64," + Convert.ToBase64String(fakeBmp);
            ImageAsset asset = cache.Resolve(data, Path.GetTempPath());
            Harness.False(asset.IsUsable, "no bitmap");
            Harness.Contains(asset.Error ?? string.Empty, "unsupported image format", "signature error");
        });

        Harness.Test("decoded image cache is bounded by entry count and bytes", () =>
        {
            using var cache = new ImageCache();
            for (int size = 4; size < 4 + ImageCache.MaxCacheEntries + 10; size++)
            {
                ImageAsset asset = cache.Resolve(MakeDataUri(size, 2), Path.GetTempPath());
                Harness.True(asset.IsUsable, size + ": " + asset.Error);
            }

            Harness.True(cache.CachedEntryCount <= ImageCache.MaxCacheEntries, $"entries {cache.CachedEntryCount}");
            Harness.True(cache.CachedBytes <= ImageCache.MaxCacheBytes, $"bytes {cache.CachedBytes}");
        });

        Harness.Test("data URI cache keys are content-addressed and reuse the same asset", () =>
        {
            using var cache = new ImageCache();
            string first = MakeDataUri(2, 3);
            string second = MakeDataUri(3, 2);
            ImageAsset a1 = cache.Resolve(first, Path.GetTempPath());
            ImageAsset b1 = cache.Resolve(second, Path.GetTempPath());
            ImageAsset a2 = cache.Resolve(first, Path.GetTempPath());
            Harness.True(a1.IsUsable && b1.IsUsable, "both decoded");
            Harness.Equal(new Size(2, 3), a1.PixelSize, "first size");
            Harness.Equal(new Size(3, 2), b1.PixelSize, "second size");
            Harness.True(ReferenceEquals(a1, a2), "cache hit returns same asset");
            Harness.Equal(2, cache.CachedEntryCount, "two cache entries");
        });
    }

    private static void RemoteTimeBudgetTests()
    {
        Harness.Suite("review remote time budget");

        Harness.Test("a layout stops fetching once the remote time budget is spent", () =>
        {
            using var cache = new ImageCache
            {
                AllowRemoteImages = true,
                RemoteLayoutTimeBudget = TimeSpan.FromMilliseconds(1),
            };
            cache.BeginLayout();
            Thread.Sleep(25);
            ImageAsset asset = cache.Resolve("http://127.0.0.1:9/image.png", "http://127.0.0.1:9/docs/page.md");
            Harness.False(asset.IsUsable, "no request made");
            Harness.Contains(asset.Error ?? string.Empty, "time budget", "budget error");
        });
    }

    private static void ReloadLimitTests()
    {
        Harness.Suite("review reload size limit");

        Harness.Test("TextFile refuses a file over the 64 MB cap", () =>
        {
            string path = Path.Combine(Path.GetTempPath(), "mdview-large-" + Guid.NewGuid().ToString("N") + ".md");
            try
            {
                using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write))
                {
                    stream.SetLength(TextFile.MaxReadBytes + 1);
                }

                bool threw = false;
                try
                {
                    TextFile.Read(path);
                }
                catch (InvalidDataException)
                {
                    threw = true;
                }

                Harness.True(threw, "oversized read refused");
            }
            finally
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        });

        Harness.Test("F5 reload refuses a file that grew beyond the limit", () =>
        {
            string? previous = AppSettings.DirectoryOverride;
            AppSettings.DirectoryOverride = Path.Combine(Path.GetTempPath(), "mdview-reload-" + Guid.NewGuid().ToString("N"));
            L.Use("en");
            string path = Path.Combine(Path.GetTempPath(), "mdview-grow-" + Guid.NewGuid().ToString("N") + ".md");
            File.WriteAllText(path, "# Keep\n\nsmall body\n");
            try
            {
                using var form = new MainForm(new AppSettings { Theme = "light", Mode = "rendered", Zoom = 1f, Outline = false });
                form.OpenFile(path);
                string before = form.ActiveText;
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.ReadWrite))
                {
                    stream.SetLength(FileGuard.MaxOpenFileBytes + 1);
                }

                form.ReloadActiveAs(TextEncodingKind.Utf8);
                Harness.Equal(before, form.ActiveText, "content kept after refused reload");
                Harness.Contains(form.LastToast ?? string.Empty, "too large", "limit toast");
            }
            finally
            {
                AppSettings.DirectoryOverride = previous;
                try
                {
                    File.Delete(path);
                }
                catch
                {
                    // best effort
                }
            }
        });
    }

    private static void ExportSlashTests()
    {
        Harness.Suite("review export url filter");

        Harness.Test("mixed-slash and UNC URLs are dropped from HTML export", () =>
        {
            string md = "[a](/\\\\server\\share\\a.md)\n\n[b](\\\\server\\share\\b.md)\n\n[c](//server/share/c.md)\n\n[d](/\\/server/share/d.md)\n\n[e](https://example.com/ok)\n";
            string html = HtmlExporter.ToHtml(new MarkdownParser().Parse(md));
            Harness.NotContains(html, "href=\"//", "no protocol-relative href");
            Harness.NotContains(html, "href=\"\\\\", "no UNC href");
            Harness.NotContains(html, "href=\"/\\", "no mixed-slash href");
            Harness.Contains(html, "<a href=\"\">d</a>", "mixed-slash link dropped");
            Harness.Contains(html, "href=\"https://example.com/ok\"", "normal web link kept");
        });
    }

    private static void CliRemoteImagesTests()
    {
        Harness.Suite("review cli remote images");

        Harness.Test("--allow-remote-images is off by default and documented", () =>
        {
            Harness.False(LaunchOptions.Parse(["a.md"]).AllowRemoteImages, "default off");
            Harness.True(LaunchOptions.Parse(["--allow-remote-images", "a.md"]).AllowRemoteImages, "switch parsed");
            Harness.Contains(LaunchOptions.HelpText(), "--allow-remote-images", "help text");
        });
    }

    private static void GuiOutputConsentTests()
    {
        Harness.Suite("review gui output consent (MDV-010)");

        Harness.Test("print pagination follows the document's external-image consent", () =>
        {
            MarkdownDocument document = new MarkdownParser().Parse("![x](http://127.0.0.1:9/pic.png)\n");
            var blocked = new DocumentPrinter(document, ThemeCatalog.Light);
            Harness.False(blocked.AllowRemoteImages, "print defaults to blocked");
            var allowed = new DocumentPrinter(document, ThemeCatalog.Light, allowRemoteImages: true);
            Harness.True(allowed.AllowRemoteImages, "explicit consent reaches the printer");
        });

        Harness.Test("GUI print and PDF output use the per-document consent flag", () =>
        {
            string? previous = AppSettings.DirectoryOverride;
            AppSettings.DirectoryOverride = Path.Combine(Path.GetTempPath(), "mdview-out-consent-" + Guid.NewGuid().ToString("N"));
            L.Use("en");
            string path = Path.Combine(Path.GetTempPath(), "mdview-out-" + Guid.NewGuid().ToString("N") + ".md");
            File.WriteAllText(path, "# Output\n\n![x](http://127.0.0.1:9/pic.png)\n");
            try
            {
                using var form = new MainForm(new AppSettings { Theme = "light", Mode = "rendered", Zoom = 1f, Outline = false });
                form.OpenFile(path);
                Harness.False(form.AllowExternalImagesForOutput(), "blocked before consent");
                Harness.True(form.ExternalImagesPromptVisible, "consent bar shown");
                form.AllowExternalImagesForActiveDocument();
                Harness.True(form.AllowExternalImagesForOutput(), "allowed after consent");
            }
            finally
            {
                AppSettings.DirectoryOverride = previous;
                try
                {
                    File.Delete(path);
                }
                catch
                {
                    // best effort
                }
            }
        });
    }
}
