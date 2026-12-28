using System.Drawing;
using System.Windows.Forms;
using MdViewer.App;
using MdViewer.Core.Markdown;
using MdViewer.Render;
using MdViewer.Render.Layout;
using MdViewer.Render.Text;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

/// <summary>П.18: reader typography, user palette JSON, focus mode and column width.</summary>
public static class ReadingSettingsTests
{
    public static void Run()
    {
        Harness.Suite("reading settings");

        Harness.Test("palette JSON overrides colours and keeps the rest", () =>
        {
            Theme custom = ThemeCatalog.ApplyPaletteJson(
                ThemeCatalog.Light,
                "{\"Surface\":\"#102030\",\"accent\":\"#AA1122\"}");
            Harness.True(custom.Colors.Surface == Color.FromArgb(0xFF, 0x10, 0x20, 0x30), "surface overridden");
            Harness.True(custom.Colors.Accent == Color.FromArgb(0xFF, 0xAA, 0x11, 0x22), "accent overridden (case-insensitive)");
            Harness.True(custom.Colors.Text == ThemeCatalog.Light.Colors.Text, "other colours untouched");
            Harness.True(custom.Colors.CodeBg == ThemeCatalog.Light.Colors.CodeBg, "code background untouched");
        });

        Harness.Test("palette JSON supports #AARRGGBB and ignores bad input", () =>
        {
            Theme alpha = ThemeCatalog.ApplyPaletteJson(ThemeCatalog.Light, "{\"Selection\":\"#802563EB\"}");
            Harness.True(alpha.Colors.Selection == Color.FromArgb(0x80, 0x25, 0x63, 0xEB), "alpha channel");

            Harness.True(ReferenceEquals(ThemeCatalog.Light, ThemeCatalog.ApplyPaletteJson(ThemeCatalog.Light, "{ not json")), "malformed JSON ignored");
            Harness.True(ReferenceEquals(ThemeCatalog.Light, ThemeCatalog.ApplyPaletteJson(ThemeCatalog.Light, "{\"Bogus\":\"#ffffff\"}")), "unknown key ignored");
            Harness.True(ReferenceEquals(ThemeCatalog.Light, ThemeCatalog.ApplyPaletteJson(ThemeCatalog.Light, "{\"Surface\":\"nope\"}")), "bad colour ignored");
            Harness.True(ReferenceEquals(ThemeCatalog.Light, ThemeCatalog.ApplyPaletteJson(ThemeCatalog.Light, "[1,2,3]")), "non-object ignored");
            Harness.True(ReferenceEquals(ThemeCatalog.Light, ThemeCatalog.ApplyPaletteJson(ThemeCatalog.Light, string.Empty)), "empty ignored");
            Harness.True(ReferenceEquals(ThemeCatalog.Light, ThemeCatalog.ApplyPaletteJson(ThemeCatalog.Light, "{\"WithAlpha\":\"#123456\"}")), "methods are not palette entries");
        });

        Harness.Test("WithReading scales typography and keeps colours and scale", () =>
        {
            Theme zoomed = ThemeCatalog.Light.WithScale(1.25f);
            Theme big = zoomed.WithReading(20f, 1.9f);
            Harness.True(MathF.Abs(big.Type.BaseSize - 20f) < 0.001f, "base size");
            Harness.True(MathF.Abs(big.Type.LineHeight - 1.9f) < 0.001f, "line height");
            float ratio = 20f / 16f;
            Harness.True(MathF.Abs(big.Type.MonoSize - (ThemeCatalog.Light.Type.MonoSize * ratio)) < 0.01f, "mono size scaled");
            Harness.True(MathF.Abs(big.Type.HeadingSizes[0] - (ThemeCatalog.Light.Type.HeadingSizes[0] * ratio)) < 0.01f, "headings scaled");
            Harness.True(MathF.Abs(big.Type.ParagraphGap - (ThemeCatalog.Light.Type.ParagraphGap * ratio)) < 0.01f, "spacing scaled");
            Harness.True(big.Colors == ThemeCatalog.Light.Colors, "palette kept");
            Harness.True(MathF.Abs(big.Scale - 1.25f) < 0.001f, "zoom kept");
            Harness.True(MathF.Abs(ThemeCatalog.Light.WithReading(100f, 99f).Type.BaseSize - 28f) < 0.001f, "size is clamped");
        });

        Harness.Test("reader typography changes the measured layout", () =>
        {
            const string text = "A paragraph with enough words to wrap over several lines in the reading column of the page.\n";
            float small = BlockHeight(ThemeCatalog.Light, text);
            float large = BlockHeight(ThemeCatalog.Light.WithReading(22f, 1.9f), text);
            Harness.True(large > small * 1.3f, $"larger text makes a taller block ({small:0.0} -> {large:0.0})");

            float tight = BlockHeight(ThemeCatalog.Light.WithReading(16f, 1.3f), text);
            float loose = BlockHeight(ThemeCatalog.Light.WithReading(16f, 2.2f), text);
            Harness.True(loose > tight, "larger line height makes a taller block");
        });

        Harness.Test("reading font override applies known families and falls back safely", () =>
        {
            var fonts = new FontBook(1f);
            try
            {
                fonts.ReadingFamilyOverride = fonts.MonoFamily;
                using Font mono = fonts.ReadingFont(16f, serif: false);
                Harness.Equal(fonts.MonoFamily, mono.FontFamily.Name, "override wins over sans/serif");

                fonts.ReadingFamilyOverride = "No Such Font Family 12345";
                using Font fallback = fonts.ReadingFont(16f, serif: false);
                Harness.Equal(fonts.UiFamily, fallback.FontFamily.Name, "unknown family falls back to UI font");

                fonts.ReadingFamilyOverride = null;
                using Font serif = fonts.ReadingFont(16f, serif: true);
                Harness.Equal(fonts.SerifFamily, serif.FontFamily.Name, "null restores the serif pair");
            }
            finally
            {
                fonts.Dispose();
            }
        });

        Harness.Test("renderer keeps the reading font across theme changes", () =>
        {
            using var renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
            renderer.SetReadingFont(ThemeCatalog.Light.Id.Length > 0 ? "Georgia" : "Georgia");
            renderer.SetDocument(new MarkdownParser().Parse("# Title\n\nText\n"));
            Harness.True(renderer.EnsureLayout(600f) is not null, "layout with custom font");
            renderer.SetTheme(ThemeCatalog.Dark);
            Harness.True(renderer.EnsureLayout(600f) is not null, "layout after theme change");
            renderer.SetReadingFont(string.Empty);
            Harness.True(renderer.EnsureLayout(600f) is not null, "layout after clearing the font");
        });

        Harness.Test("focus mode targets the block at the viewport centre", () =>
        {
            var renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
            var paragraphs = string.Join("\n\n", Enumerable.Range(0, 8).Select(i =>
                $"Paragraph {i} with enough words so the block occupies several lines across the reading column of the view."));
            renderer.SetDocument(new MarkdownParser().Parse(paragraphs));
            var view = new DocumentView { Renderer = renderer, Size = new Size(800, 400) };
            view.RebindLayout();
            try
            {
                view.FocusMode = true;
                DocumentLayout layout = renderer.Layout!;
                Harness.True(view.FocusBlock is not null, "focus block exists");
                BlockLayout expected = layout.FindBlock(view.ScrollY + (view.ClientSize.Height / 2f))!;
                Harness.True(ReferenceEquals(expected, view.FocusBlock), "focus block is the block at the viewport centre");

                BlockLayout middle = layout.Blocks[4];
                float desiredScroll = middle.Top + (middle.Height / 2f) - (view.ClientSize.Height / 2f);
                view.ScrollTo(desiredScroll, animate: false);
                Harness.True(ReferenceEquals(middle, view.FocusBlock), "focus follows scrolling");

                view.FocusMode = false;
                Harness.True(view.FocusBlock is null, "no focus block outside focus mode");
            }
            finally
            {
                view.Dispose();
                renderer.Dispose();
            }
        });

        Harness.Test("column width override changes the measured content width", () =>
        {
            var renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
            renderer.SetDocument(new MarkdownParser().Parse("Text\n"));
            var view = new DocumentView { Renderer = renderer, Size = new Size(1000, 400) };
            view.RebindLayout();
            try
            {
                float automatic = view.MeasuredContentWidth;
                view.ReadingWidthOverride = 520f;
                view.RebindLayout();
                float pinned = view.MeasuredContentWidth;
                Harness.True(pinned > 400f && pinned < automatic, $"override narrows the column ({automatic:0} -> {pinned:0})");

                view.WidthFraction = 0.5f;
                view.ReadingWidthOverride = null;
                view.RebindLayout();
                Harness.True(view.MeasuredContentWidth < automatic, "width fraction narrows the column");

                view.ReadingWidthOverride = 5000f;
                view.RebindLayout();
                Harness.True(view.MeasuredContentWidth <= automatic + 1f, "override never overflows the pane");
            }
            finally
            {
                view.Dispose();
                renderer.Dispose();
            }
        });
    }


    private static float BlockHeight(Theme theme, string markdown, float width = 600f)
    {
        using var renderer = new MarkdownRenderer(theme, 1f);
        renderer.SetDocument(new MarkdownParser().Parse(markdown));
        return renderer.EnsureLayout(width)!.Blocks[0].Height;
    }
}
