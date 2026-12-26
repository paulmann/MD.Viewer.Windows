using System.Drawing;
using System.Reflection;
using MdViewer.App;
using MdViewer.Core.Highlighting;
using MdViewer.Core.Markdown;
using MdViewer.Render.Text;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

/// <summary>
/// Complex inline Markdown objects: structured parsing, part colouring, the object
/// editor dialog and outline navigation from the source/editor modes.
/// </summary>
public static class ComplexObjectTests
{
    public static void Run()
    {
        Harness.Suite("markdown objects");

        const string badge = "[![Tests](https://img.shields.io/badge/tests-584%20checks-brightgreen)](docs/TESTING.md)";

        Harness.Test("badge is split into image description, image address and link address", () =>
        {
            InlineObject? obj = InlineObjectParser.FindAt(badge, 10);
            Harness.True(obj is not null, "badge found");
            Harness.Equal(InlineObjectKind.Badge, obj!.Kind, "badge kind");
            Harness.Equal(0, obj.Start, "start");
            Harness.Equal(badge.Length, obj.Length, "length");
            Harness.Equal("Tests", obj.ImageAlt, "image alt");
            Harness.Equal("https://img.shields.io/badge/tests-584%20checks-brightgreen", obj.ImageUrl, "image url");
            Harness.Equal("docs/TESTING.md", obj.LinkUrl, "link url");
            Harness.Equal(badge, obj.ToMarkdown(), "round-trip");
        });

        Harness.Test("image and link keep alt/text, address and title separately", () =>
        {
            const string imageSource = "![Rendered view](docs/img/rendered-light.png \"Light theme\")";
            InlineObject? image = InlineObjectParser.FindAt(imageSource, 4);
            Harness.True(image is not null, "image found");
            Harness.Equal(InlineObjectKind.Image, image!.Kind, "image kind");
            Harness.Equal("Rendered view", image.ImageAlt, "alt");
            Harness.Equal("docs/img/rendered-light.png", image.ImageUrl, "url");
            Harness.Equal("Light theme", image.ImageTitle, "title");
            Harness.Equal(imageSource, image.ToMarkdown(), "image round-trip");

            const string linkSource = "[Testing guide](docs/TESTING.md 'How tests run')";
            InlineObject? link = InlineObjectParser.FindAt(linkSource, 3);
            Harness.True(link is not null, "link found");
            Harness.Equal(InlineObjectKind.Link, link!.Kind, "link kind");
            Harness.Equal("Testing guide", link.LinkText, "text");
            Harness.Equal("docs/TESTING.md", link.LinkUrl, "url");
            Harness.Equal("How tests run", link.LinkTitle, "title");
            Harness.Equal("[Testing guide](docs/TESTING.md \"How tests run\")", link.ToMarkdown(), "title normalizes to double quotes");
            Harness.True(InlineObjectParser.FindAt("plain text only", 3) is null, "plain text has no object");
        });

        Harness.Test("fenced code is not mistaken for an object", () =>
        {
            const string source = "```md\n[x](y.md)\n```\n";
            Harness.Equal(0, InlineObjectParser.FindAll(source).Count, "fenced link ignored");

            const string indented = "    [x](y.md)\n\nafter\n";
            Harness.Equal(0, InlineObjectParser.FindAll(indented).Count, "indented code link ignored");
            Harness.True(InlineObjectParser.FindAt(indented, 5) is null, "indented code has no object at offset");

            const string afterIndented = "    [x](y.md)\n\n[real](z.md)\n";
            List<InlineObject> found = InlineObjectParser.FindAll(afterIndented);
            Harness.Equal(1, found.Count, "link after indented code is found");
            Harness.Equal("real", found[0].LinkText, "link after indented code");

            const string infoBacktick = "```a`b\n[real](z.md)\n";
            List<InlineObject> infoFound = InlineObjectParser.FindAll(infoBacktick);
            Harness.Equal(1, infoFound.Count, "backtick info string does not hide following links");

            const string crossLineCode = "` x\n[a](b)\n` y\n";
            List<InlineObject> crossLineObjects = InlineObjectParser.FindAll(crossLineCode);
            Harness.Equal(0, crossLineObjects.Count, "a code span spanning lines hides the link between the backticks");
            List<Token> crossLineTokens = SyntaxHighlighter.Tokenize(crossLineCode, LanguageMode.Markdown, new HighlightState());
            Harness.False(crossLineTokens.Any(t => t.Kind == TokenKind.LinkText), "cross-line code span keeps the link plain");

            const string multilineTitle = "[x](url \"title\nmore\")\n[real](z)\n";
            List<InlineObject> titleObjects = InlineObjectParser.FindAll(multilineTitle);
            Harness.Equal(2, titleObjects.Count, "a title may continue on the next line of the paragraph");
            Harness.Equal("x", titleObjects[0].LinkText, "multi-line link text");
            Harness.Equal("title\nmore", titleObjects[0].LinkTitle, "multi-line title value");
            Harness.Equal("real", titleObjects[1].LinkText, "link after a multi-line title is found");

            const string afterHashtag = "#hashtag\n    [x](y)\n";
            List<InlineObject> hashtagObjects = InlineObjectParser.FindAll(afterHashtag);
            Harness.Equal(1, hashtagObjects.Count, "hashtag line does not make the next line indented code");
        });

        Harness.Test("unclosed fences and leaf blocks follow containers", () =>
        {
            const string unclosedListFence = "- ```\n  code\n\n[after](x)\n";
            List<InlineObject> listObjects = InlineObjectParser.FindAll(unclosedListFence);
            Harness.Equal(1, listObjects.Count, "unclosed list fence ends with the list");
            Harness.Equal("after", listObjects[0].LinkText, "link after unclosed list fence");
            Harness.True(
                SyntaxHighlighter.Tokenize(unclosedListFence, LanguageMode.Markdown, new HighlightState()).Any(t => t.Kind == TokenKind.LinkText),
                "link after unclosed list fence is highlighted");

            const string unclosedQuoteFence = "> ```\n> code\n\n[after](x)\n";
            Harness.Equal(1, InlineObjectParser.FindAll(unclosedQuoteFence).Count, "unclosed quote fence ends with the quote");

            const string afterRule = "---\n    [x](y)\n\n[after](z)\n";
            List<InlineObject> ruleObjects = InlineObjectParser.FindAll(afterRule);
            Harness.Equal(1, ruleObjects.Count, "indented code after a thematic break is skipped");
            Harness.Equal("after", ruleObjects[0].LinkText, "link after thematic break code");

            const string afterSetext = "Heading\n===\n    [x](y)\n";
            List<InlineObject> setextObjects = InlineObjectParser.FindAll(afterSetext);
            Harness.Equal(0, setextObjects.Count, "indented code after a setext underline is skipped");

            const string afterHtml = "<div>\n    [x](y)\n\n[after](z)\n";
            List<InlineObject> htmlObjects = InlineObjectParser.FindAll(afterHtml);
            Harness.Equal(1, htmlObjects.Count, "indented code after raw html is skipped");
            Harness.Equal("after", htmlObjects[0].LinkText, "link after raw html code");

            const string rawHtmlLink = "<div>\n[x](url)\n</div>\n\n[after](z)\n";
            List<InlineObject> rawHtmlObjects = InlineObjectParser.FindAll(rawHtmlLink);
            Harness.Equal(1, rawHtmlObjects.Count, "link inside raw html block is not an object");
            Harness.Equal("after", rawHtmlObjects[0].LinkText, "link after html block is found");
            List<Token> rawHtmlTokens = SyntaxHighlighter.Tokenize(rawHtmlLink, LanguageMode.Markdown, new HighlightState());
            Harness.Equal(1, rawHtmlTokens.Count(t => t.Kind == TokenKind.LinkText), "only the link after raw html is highlighted");

            const string afterMath = "$$\n    [x](y)\n$$\n\n[after](z)\n";
            List<InlineObject> mathObjects = InlineObjectParser.FindAll(afterMath);
            Harness.Equal(1, mathObjects.Count, "indented code inside/after math is skipped");
            Harness.Equal("after", mathObjects[0].LinkText, "link after math block");

            const string spacedRule = "- - -\n\n    [x](y)\n";
            Harness.Equal(0, InlineObjectParser.FindAll(spacedRule).Count, "spaced thematic break does not open a list");
            List<Token> spacedRuleTokens = SyntaxHighlighter.Tokenize(spacedRule, LanguageMode.Markdown, new HighlightState());
            Harness.False(
                spacedRuleTokens.Any(t => t.Kind == TokenKind.Punctuation && t.Start == 0),
                "spaced thematic break is not coloured as a list bullet");

            const string sentenceEnding = "Text ending with $$\n    [x](y)\n";
            List<InlineObject> sentenceObjects = InlineObjectParser.FindAll(sentenceEnding);
            Harness.Equal(1, sentenceObjects.Count, "a paragraph line ending with $$ does not start a block");

            const string mathWithLink = "$$\n[x](y)\n$$\n\n[after](z)\n";
            List<InlineObject> mathLinkObjects = InlineObjectParser.FindAll(mathWithLink);
            Harness.Equal(1, mathLinkObjects.Count, "link inside a math block is not an object");
            Harness.Equal("after", mathLinkObjects[0].LinkText, "link after math block is found");

            const string unclosedMath = "$$ x\n[after](y)\n";
            List<InlineObject> unclosedMathObjects = InlineObjectParser.FindAll(unclosedMath);
            Harness.Equal(1, unclosedMathObjects.Count, "unterminated math fence does not swallow following links");
            Harness.Equal("after", unclosedMathObjects[0].LinkText, "link after unterminated math fence");

            const string repeatedUnterminatedMath = "$$ x\n$$ y\n$$ z\n[after](y)\n";
            List<InlineObject> repeatedMathObjects = InlineObjectParser.FindAll(repeatedUnterminatedMath);
            Harness.Equal(1, repeatedMathObjects.Count, "repeated unterminated math markers do not hide later links");
            Harness.Equal("after", repeatedMathObjects[0].LinkText, "link after repeated unterminated math markers");

            var manyMathLines = new System.Text.StringBuilder();
            for (int i = 0; i < 500; i++)
            {
                manyMathLines.Append("$$ x\n");
            }

            manyMathLines.Append("[after](y)\n");
            Harness.Equal(1, InlineObjectParser.FindAll(manyMathLines.ToString()).Count, "many unterminated math lines keep the scan linear");

            const string emptyMath = "$$ $$\n\n[after](z)\n";
            Harness.Equal(1, InlineObjectParser.FindAll(emptyMath).Count, "empty math line does not swallow following links");
        });

        Harness.Test("syntax highlighter colours every part of a badge differently", () =>
        {
            const string withTitles = "[![Build](badge.svg \"Image tip\")](https://example.test \"Link tip\")";
            List<Token> tokens = SyntaxHighlighter.Tokenize(withTitles, LanguageMode.Markdown, new HighlightState());
            TokenKind KindAt(string needle)
            {
                int index = withTitles.IndexOf(needle, StringComparison.Ordinal);
                Harness.True(index >= 0, $"needle present: {needle}");
                foreach (Token token in tokens)
                {
                    if (index >= token.Start && index < token.Start + token.Length)
                    {
                        return token.Kind;
                    }
                }

                return TokenKind.Plain;
            }

            Harness.Equal(TokenKind.ImageAlt, KindAt("Build"), "image description colour");
            Harness.Equal(TokenKind.ImageUrl, KindAt("badge.svg"), "image address colour");
            Harness.Equal(TokenKind.ImageTitle, KindAt("Image tip"), "image tooltip colour");
            Harness.Equal(TokenKind.LinkUrl, KindAt("https://example.test"), "link address colour");
            Harness.Equal(TokenKind.LinkTitle, KindAt("Link tip"), "link tooltip colour");

            const string link = "[Docs](docs/TESTING.md \"Tip\")";
            List<Token> linkTokens = SyntaxHighlighter.Tokenize(link, LanguageMode.Markdown, new HighlightState());
            TokenKind LinkKind(int index) => linkTokens.First(t => index >= t.Start && index < t.Start + t.Length).Kind;
            Harness.Equal(TokenKind.LinkText, LinkKind(link.IndexOf("Docs", StringComparison.Ordinal)), "link text colour");
            Harness.Equal(TokenKind.LinkUrl, LinkKind(link.IndexOf("docs/TESTING.md", StringComparison.Ordinal)), "link url colour");
            Harness.Equal(TokenKind.LinkTitle, LinkKind(link.IndexOf("Tip", StringComparison.Ordinal)), "link title colour");
        });

        Harness.Test("editor activates objects on double click and replaces them even in Source mode", () =>
        {
            using var editor = new MarkdownEditor { Size = new Size(900, 300) };
            using var fonts = new FontBook(1f);
            editor.ApplyTheme(ThemeCatalog.Light, fonts);
            editor.Text = "before " + badge + " after";
            Harness.True(editor.ObjectAtOffset(10) is { Kind: InlineObjectKind.Badge }, "object lookup");
            bool fired = false;
            InlineObject? captured = null;
            editor.ComplexObjectActivated += (_, e) =>
            {
                fired = true;
                captured = e.Object;
            };
            Harness.True(editor.ActivateObjectAt(10), "activation returns true");
            Harness.True(fired && captured is not null, "event fired");
            Harness.Equal("Tests", captured!.ImageAlt, "event carries parsed object");

            string replacement = "[![Tests](https://img.shields.io/badge/tests-600-brightgreen)](docs/TESTING.md)";
            editor.IsReadOnly = true;
            editor.ReplaceObject(captured.Start, captured.Length, replacement);
            Harness.Contains(editor.Text, replacement, "replacement applied in read-only source");
        });

        Harness.Test("object dialog has a field per part and updates the preview live", () =>
        {
            InlineObject badgeObject = InlineObjectParser.FindAt(badge, 10)!;
            MarkdownOptions dialogOptions = MarkdownOptions.Default.With(doubleLineBreaks: false, smartPunctuation: true, headingNumbering: true);
            using var dialog = new ComplexObjectDialog(ThemeCatalog.Light, badgeObject, null, dialogOptions);
            Harness.Equal(5, dialog.FieldCount, "badge fields: alt, image url, image title, link url, link title");
            Harness.True(ReferenceEquals(dialogOptions, dialog.Preview.Options), "preview uses the supplied Markdown options");
            int nonClientHeight = dialog.Height - dialog.ClientSize.Height;
            Harness.True(dialog.MinimumSize.Height - nonClientHeight >= dialog.ClientSize.Height, "minimum size keeps the computed badge layout");
            Harness.Equal(badge, dialog.ResultMarkdown, "initial markdown");
            TextBox alt = dialog.FieldBox("object.imageAlt");
            alt.Text = "Checks";
            Harness.Contains(dialog.ResultMarkdown, "![Checks](", "model updated from field");
            Harness.Contains(dialog.Preview.RenderedMarkdown, "![Checks](", "preview markdown updated");
            TextBox linkUrl = dialog.FieldBox("object.linkUrl");
            linkUrl.Text = "docs/NEW.md";
            TextBox linkTitle = dialog.FieldBox("object.linkTitle");
            linkTitle.Text = "Guide";
            Harness.Contains(dialog.ResultMarkdown, "(docs/NEW.md \"Guide\")", "address and tooltip can be typed freely");

            using var bitmap = new Bitmap(640, 200);
            using var graphics = Graphics.FromImage(bitmap);
            MethodInfo? previewPaint = typeof(MarkdownSnippetPreview).GetMethod("OnPaint", BindingFlags.Instance | BindingFlags.NonPublic);
            Harness.True(previewPaint is not null, "preview OnPaint resolved");
            dialog.Preview.Size = new Size(640, 200);
            previewPaint!.Invoke(dialog.Preview, [new PaintEventArgs(graphics, new Rectangle(0, 0, 640, 200))]);
            Harness.True(dialog.Preview.LayoutBlockCount > 0, "preview lays out blocks");

            InlineObject imageObject = InlineObjectParser.FindAt("![Alt](pic.png)", 3)!;
            using var imageDialog = new ComplexObjectDialog(ThemeCatalog.Dark, imageObject, null);
            Harness.Equal(3, imageDialog.FieldCount, "image fields: alt, url, title");

            InlineObject linkObject = InlineObjectParser.FindAt("[Docs](docs/TESTING.md)", 3)!;
            using var linkDialog = new ComplexObjectDialog(ThemeCatalog.Light, linkObject, null);
            Harness.Equal(3, linkDialog.FieldCount, "link fields: text, url, title");
        });

        Harness.Test("editor paints glyphs inside the selection rectangle", () =>
        {
            using var editor = new MarkdownEditor { Size = new Size(900, 120), ShowLineNumbers = false };
            using var fonts = new FontBook(1f);
            editor.ApplyTheme(ThemeCatalog.Light, fonts);
            editor.Text = badge;
            editor.SetSelection(0, badge.Length);

            using var bitmap = new Bitmap(900, 120);
            using var graphics = Graphics.FromImage(bitmap);
            graphics.Clear(ThemeCatalog.Light.Colors.Surface);
            MethodInfo? onPaint = typeof(MarkdownEditor).GetMethod("OnPaint", BindingFlags.Instance | BindingFlags.NonPublic);
            Harness.True(onPaint is not null, "OnPaint resolved");
            onPaint!.Invoke(editor, [new PaintEventArgs(graphics, new Rectangle(0, 0, 900, 120))]);

            Color surface = ThemeCatalog.Light.Colors.Surface;
            Color selection = ThemeCatalog.Light.Colors.Selection;
            int selectionRight = -1;
            int inkRight = -1;
            for (int y = 0; y < 40; y++)
            {
                for (int x = 0; x < 900; x++)
                {
                    Color pixel = bitmap.GetPixel(x, y);
                    if (pixel.ToArgb() == selection.ToArgb())
                    {
                        selectionRight = Math.Max(selectionRight, x);
                    }
                    else if (pixel.ToArgb() != surface.ToArgb() && !IsNear(pixel, selection))
                    {
                        inkRight = Math.Max(inkRight, x);
                    }
                }
            }

            Harness.True(selectionRight > 200, $"selection drawn ({selectionRight})");
            Harness.True(inkRight > 200, $"text drawn ({inkRight})");
            Harness.True(inkRight <= selectionRight + 3, $"glyphs inside selection (ink {inkRight}, selection {selectionRight})");
        });

        Harness.Test("editor line numbers stay logical across soft wraps", () =>
        {
            using var editor = new MarkdownEditor { Size = new Size(320, 200) };
            using var fonts = new FontBook(1f);
            editor.ApplyTheme(ThemeCatalog.Light, fonts);
            editor.Text = new string('x', 400) + "\nsecond\nthird";
            int secondStart = editor.Text.IndexOf("second", StringComparison.Ordinal);
            editor.ScrollToLine(2);
            Harness.Equal(secondStart, editor.CaretIndex, "scroll to logical line lands on the source line");
            Harness.Equal(2, editor.CaretLine, "caret line counts logical lines");
            Harness.Equal(3, editor.LineCount, "line count counts logical lines");
            editor.GoToOffset(editor.Text.Length);
            Harness.Equal(3, editor.CaretLine, "caret at the end is the last logical line");
            Harness.True(editor.FirstVisibleLine >= 1 && editor.FirstVisibleLine <= 3, $"first visible logical line ({editor.FirstVisibleLine})");
        });

        Harness.Test("wrapped lines keep hard breaks after trailing spaces", () =>
        {
            using var editor = new MarkdownEditor { Size = new Size(320, 200) };
            using var fonts = new FontBook(1f);
            editor.ApplyTheme(ThemeCatalog.Light, fonts);
            MethodInfo? monoFontGetter = typeof(MarkdownEditor).GetMethod("get_MonoFont", BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo? buildLines = typeof(MarkdownEditor).GetMethod("BuildLines", BindingFlags.Instance | BindingFlags.NonPublic);
            Harness.True(monoFontGetter is not null && buildLines is not null, "wrap helpers resolved");
            var font = (Font)monoFontGetter!.Invoke(editor, null)!;
            const string sample = "alpha beta \nnext";
            float width = fonts.Measure("alpha beta", font) + 0.1f;
            var wrapped = (System.Collections.IEnumerable)buildLines!.Invoke(editor, [sample, font, width])!;
            List<object> visualLines = wrapped.Cast<object>().ToList();
            Harness.True(visualLines.Count >= 1, "wrapped lines produced");
            FieldInfo? hardBreak = visualLines[0].GetType().GetField("HardBreak", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Harness.True(
                hardBreak is not null && (bool)hardBreak.GetValue(visualLines[0])!,
                "newline-terminated line keeps its hard break after a skipped trailing space");
        });

        Harness.Test("outline navigation reaches headings in Editor and Source modes", () =>
        {
            string temp = Path.Combine(Path.GetTempPath(), "mdview-outline-" + Guid.NewGuid().ToString("N"));
            string? previousOverride = AppSettings.DirectoryOverride;
            try
            {
                Directory.CreateDirectory(temp);
                string path = Path.Combine(temp, "doc.md");
                var lines = new List<string> { "# Opening" };
                for (int i = 0; i < 60; i++)
                {
                    lines.Add("Filler line " + i);
                }

                lines.Add("## Target heading");
                for (int i = 0; i < 30; i++)
                {
                    lines.Add("Tail line " + i);
                }

                File.WriteAllText(path, string.Join('\n', lines) + "\n");
                int headingLine = lines.IndexOf("## Target heading") + 1;
                AppSettings.DirectoryOverride = Path.Combine(temp, "profile");
                using var form = new MainForm(new AppSettings { RememberMode = false });
                form.OpenFile(path);
                form.SetMode(ViewMode.Editor);
                MethodInfo? navigate = typeof(MainForm).GetMethod("NavigateToAnchor", BindingFlags.Instance | BindingFlags.NonPublic);
                Harness.True(navigate is not null, "NavigateToAnchor resolved");
                navigate!.Invoke(form, ["target-heading", false]);
                Harness.Equal(headingLine, form.Editor.CaretLine, "editor caret moved to the heading");
                Harness.True(form.Editor.FirstVisibleLine > 1 && form.Editor.FirstVisibleLine <= headingLine, $"editor scrolled ({form.Editor.FirstVisibleLine})");

                form.SetMode(ViewMode.Source);
                form.Editor.GoToOffset(0);
                navigate.Invoke(form, ["target-heading", false]);
                Harness.Equal(headingLine, form.Editor.CaretLine, "source caret moved to the heading");
                Harness.True(form.Editor.IsReadOnly, "source stays read-only");
            }
            finally
            {
                AppSettings.DirectoryOverride = previousOverride;
                if (Directory.Exists(temp))
                {
                    Directory.Delete(temp, true);
                }
            }
        });

        Harness.Test("split preview history restores the anchor line, caret and preview scroll", () =>
        {
            string temp = Path.Combine(Path.GetTempPath(), "mdview-history-" + Guid.NewGuid().ToString("N"));
            string? previousOverride = AppSettings.DirectoryOverride;
            try
            {
                Directory.CreateDirectory(temp);
                string path = Path.Combine(temp, "doc.md");
                var lines = new List<string> { "# Opening", string.Empty };
                for (int i = 0; i < 60; i++)
                {
                    lines.Add("Paragraph filler line " + i + " with enough text to fill the page.");
                    lines.Add(string.Empty);
                }

                lines.Add("## Target heading");
                lines.Add(string.Empty);
                for (int i = 0; i < 30; i++)
                {
                    lines.Add("Tail paragraph " + i + ".");
                    lines.Add(string.Empty);
                }

                File.WriteAllText(path, string.Join('\n', lines) + "\n");
                int targetLine = lines.IndexOf("## Target heading") + 1;
                AppSettings.DirectoryOverride = Path.Combine(temp, "profile");
                using var form = new MainForm(new AppSettings { RememberMode = false });
                form.OpenFile(path);
                form.SetMode(ViewMode.Editor);
                form.SetPreviewVisible(true);

                var view = (DocumentView)typeof(MainForm)
                    .GetField("_view", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .GetValue(form)!;
                view.RebindLayout();
                MethodInfo navigate = typeof(MainForm)
                    .GetMethod("NavigateToAnchor", BindingFlags.Instance | BindingFlags.NonPublic)!;
                MethodInfo applyHistory = typeof(MainForm)
                    .GetMethod("ApplyHistoryEntry", BindingFlags.Instance | BindingFlags.NonPublic)!;

                navigate.Invoke(form, ["target-heading", true]);
                int targetCaret = form.Editor.CaretIndex;
                float targetScroll = AnchorScroll(view, "target-heading");
                navigate.Invoke(form, ["opening", true]);

                Harness.True(form.GoBack(), "back to the heading");
                Harness.Equal(targetLine, form.Editor.CaretLine, "back restores the heading line");
                Harness.Equal(targetCaret, form.Editor.CaretIndex, "back restores the caret");
                Harness.True(MathF.Abs(view.ScrollY - targetScroll) < 2f, $"back keeps the preview at the anchor ({view.ScrollY} vs {targetScroll})");

                Harness.True(form.GoForward(), "forward to the opening");
                Harness.Equal(1, form.Editor.CaretLine, "forward restores the opening line");
                float openingScroll = AnchorScroll(view, "opening");
                Harness.True(targetScroll > openingScroll, $"target heading is lower than the opening ({targetScroll} vs {openingScroll})");
                Harness.True(MathF.Abs(view.ScrollY - openingScroll) < 2f, $"forward scrolls the preview back to the opening ({view.ScrollY} vs {openingScroll})");

                var history = (NavigationHistory)typeof(MainForm)
                    .GetField("_history", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .GetValue(form)!;
                int sessionId = history.Current!.SessionId;
                form.Editor.GoToOffset(0);
                view.ScrollTo(0f, animate: false);
                var legacy = new NavEntry(sessionId, Anchor: "target-heading", Line: targetLine, Caret: 0);
                bool applied = (bool)applyHistory.Invoke(form, [legacy])!;
                Harness.True(applied, "legacy entry applied");
                Harness.Equal(targetLine, form.Editor.CaretLine, "legacy Caret=0 does not jump to line 1");
                Harness.True(MathF.Abs(view.ScrollY - targetScroll) < 2f, $"legacy entry keeps the preview at the anchor ({view.ScrollY} vs {targetScroll})");

                int tailOffset = form.Editor.Text.IndexOf("Tail paragraph 20", StringComparison.Ordinal);
                int tailLine = lines.IndexOf("Tail paragraph 20.") + 1;
                form.Editor.GoToOffset(0);
                view.ScrollTo(0f, animate: false);
                applied = (bool)applyHistory.Invoke(form, [new NavEntry(sessionId, Line: targetLine)])!;
                Harness.True(applied, "line-only entry applied");
                Harness.Equal(targetLine, form.Editor.CaretLine, "line-only entry restores the line");
                Harness.True(view.ScrollY > 100f, $"line-only entry scrolls the preview with the editor ({view.ScrollY})");

                form.Editor.GoToOffset(0);
                view.ScrollTo(0f, animate: false);
                applied = (bool)applyHistory.Invoke(form, [new NavEntry(sessionId, Caret: tailOffset)])!;
                Harness.True(applied, "caret-only entry applied");
                Harness.Equal(tailLine, form.Editor.CaretLine, "caret-only entry restores the caret line");
                Harness.True(view.ScrollY > targetScroll, $"caret-only entry scrolls the preview with the caret ({view.ScrollY} vs {targetScroll})");
            }
            finally
            {
                AppSettings.DirectoryOverride = previousOverride;
                if (Directory.Exists(temp))
                {
                    Directory.Delete(temp, true);
                }
            }
        });

        Harness.Test("container prefixes are respected by fences and indented code", () =>
        {
            const string quotedCode = ">     [x](y)\n";
            List<Token> quotedTokens = SyntaxHighlighter.Tokenize(quotedCode, LanguageMode.Markdown, new HighlightState());
            Harness.False(quotedTokens.Any(t => t.Kind == TokenKind.LinkText), "indented code inside a quote stays plain");
            Harness.Equal(0, InlineObjectParser.FindAll(quotedCode).Count, "indented code inside a quote has no object");

            const string quotedTab = "> \t[x](y)\n";
            List<Token> quotedTabTokens = SyntaxHighlighter.Tokenize(quotedTab, LanguageMode.Markdown, new HighlightState());
            Harness.True(quotedTabTokens.Any(t => t.Kind == TokenKind.LinkText), "tab after quote marker keeps the link highlighted");
            Harness.Equal(1, InlineObjectParser.FindAll(quotedTab).Count, "tab after quote marker keeps the link object");
            Harness.True(SourceText.MatchesNormalized("a\tb\r\nc", "a   b\nc"), "normalized matching expands tabs and line endings");
            Harness.False(SourceText.MatchesNormalized("a\tb", "a  b"), "normalized matching rejects a different tab width");

            const string listThenQuoteCode = "- item\n>     [x](y)\n";
            List<Token> listQuoteTokens = SyntaxHighlighter.Tokenize(listThenQuoteCode, LanguageMode.Markdown, new HighlightState());
            Harness.Equal(0, InlineObjectParser.FindAll(listThenQuoteCode).Count, "quote indented code after a list has no object");
            Harness.False(listQuoteTokens.Any(t => t.Kind == TokenKind.LinkText), "quote indented code after a list stays plain");

            const string listBlankQuoteCode = "- item\n\n>     [x](y)\n";
            List<Token> listBlankQuoteTokens = SyntaxHighlighter.Tokenize(listBlankQuoteCode, LanguageMode.Markdown, new HighlightState());
            Harness.Equal(0, InlineObjectParser.FindAll(listBlankQuoteCode).Count, "quote indented code after a list and blank line has no object");
            Harness.False(listBlankQuoteTokens.Any(t => t.Kind == TokenKind.LinkText), "quote indented code after a list and blank line stays plain");

            const string listContinuation = "- item\n\n    [x](y)\n";
            List<Token> listTokens = SyntaxHighlighter.Tokenize(listContinuation, LanguageMode.Markdown, new HighlightState());
            Harness.True(listTokens.Any(t => t.Kind == TokenKind.LinkText), "list continuation keeps the link highlighted");
            Harness.Equal(1, InlineObjectParser.FindAll(listContinuation).Count, "list continuation link is found");

            const string quotedFence = "> ```\n> [x](y)\n> ```\n\n[after](z)\n";
            List<Token> quotedFenceTokens = SyntaxHighlighter.Tokenize(quotedFence, LanguageMode.Markdown, new HighlightState());
            Harness.Equal(1, quotedFenceTokens.Count(t => t.Kind == TokenKind.LinkText), "quoted fence body stays plain");
            Harness.Equal(3, quotedFenceTokens.Count(t => t.Kind == TokenKind.Comment), "quote markers stay coloured on quoted fence body lines");
            List<InlineObject> quotedFenceObjects = InlineObjectParser.FindAll(quotedFence);
            Harness.Equal(1, quotedFenceObjects.Count, "quoted fence hides its body from objects");
            Harness.Equal("after", quotedFenceObjects[0].LinkText, "link after quoted fence is found");

            const string listFence = "- ```\n  [x](y)\n  ```\n\n[after](z)\n";
            List<Token> listFenceTokens = SyntaxHighlighter.Tokenize(listFence, LanguageMode.Markdown, new HighlightState());
            Harness.Equal(1, listFenceTokens.Count(t => t.Kind == TokenKind.LinkText), "list fence body stays plain");
            List<InlineObject> listFenceObjects = InlineObjectParser.FindAll(listFence);
            Harness.Equal(1, listFenceObjects.Count, "list fence hides its body from objects");
            Harness.Equal("after", listFenceObjects[0].LinkText, "link after list fence is found");

            const string listFenceQuote = "- ```\n  > quote\n  [x](y)\n  ```\n\n[after](z)\n";
            List<InlineObject> listFenceQuoteObjects = InlineObjectParser.FindAll(listFenceQuote);
            Harness.Equal(1, listFenceQuoteObjects.Count, "quote-like line inside a list fence does not end the fence");
            Harness.Equal("after", listFenceQuoteObjects[0].LinkText, "link after list fence with a quote body line");

            const string fenceQuoteBody = "```\n> ```\n[x](y)\n```\n\n[after](z)\n";
            List<InlineObject> fenceQuoteBodyObjects = InlineObjectParser.FindAll(fenceQuoteBody);
            Harness.Equal(1, fenceQuoteBodyObjects.Count, "quote-looking line inside a top-level fence is body text");
            Harness.Equal("after", fenceQuoteBodyObjects[0].LinkText, "link after fence with a quote body line");
            List<Token> fenceQuoteBodyTokens = SyntaxHighlighter.Tokenize(fenceQuoteBody, LanguageMode.Markdown, new HighlightState());
            Harness.Equal(1, fenceQuoteBodyTokens.Count(t => t.Kind == TokenKind.LinkText), "only the link after the fence is highlighted");

            const string nestedQuoteFence = "> > ```\n> > [x](y)\n> > ```\n\n[after](z)\n";
            List<InlineObject> nestedQuoteObjects = InlineObjectParser.FindAll(nestedQuoteFence);
            Harness.Equal(1, nestedQuoteObjects.Count, "nested quote fence hides its body");
            Harness.Equal("after", nestedQuoteObjects[0].LinkText, "link after nested quote fence");

            const string quotedParagraphs = "> one\n>\n> two\n";
            List<Token> quotedParagraphTokens = SyntaxHighlighter.Tokenize(quotedParagraphs, LanguageMode.Markdown, new HighlightState());
            Harness.Equal(3, quotedParagraphTokens.Count(t => t.Kind == TokenKind.Comment), "empty quoted separator keeps its quote marker coloured");

            const string emphasisWithLink = "**[Docs](docs/X.md)**";
            List<Token> emphasisLinkTokens = SyntaxHighlighter.Tokenize(emphasisWithLink, LanguageMode.Markdown, new HighlightState());
            Harness.True(emphasisLinkTokens.Any(t => t.Kind == TokenKind.LinkText), "link inside emphasis is coloured");
            Harness.True(emphasisLinkTokens.Any(t => t.Kind == TokenKind.LinkUrl), "link url inside emphasis is coloured");
            Harness.Equal(2, emphasisLinkTokens.Count(t => t.Kind == TokenKind.Type), "emphasis delimiters are separate tokens");

            const string emphasisDestination = "a ** b [x](http://a**b)";
            List<Token> emphasisDestinationTokens = SyntaxHighlighter.Tokenize(emphasisDestination, LanguageMode.Markdown, new HighlightState());
            Harness.True(emphasisDestinationTokens.Any(t => t.Kind == TokenKind.LinkText), "link destination with ** still highlights the link");
            Harness.False(emphasisDestinationTokens.Any(t => t.Kind == TokenKind.Type), "double asterisks inside a link destination do not form emphasis");
            for (int i = 1; i < emphasisDestinationTokens.Count; i++)
            {
                Token previous = emphasisDestinationTokens[i - 1];
                Token current = emphasisDestinationTokens[i];
                Harness.True(current.Start >= previous.Start + previous.Length, "emphasis tokens stay sorted and non-overlapping");
            }

            const string quotedMultiLineCode = "> `code\n> more`\n";
            List<Token> quotedMultiLineCodeTokens = SyntaxHighlighter.Tokenize(quotedMultiLineCode, LanguageMode.Markdown, new HighlightState());
            for (int i = 1; i < quotedMultiLineCodeTokens.Count; i++)
            {
                Token previous = quotedMultiLineCodeTokens[i - 1];
                Token current = quotedMultiLineCodeTokens[i];
                Harness.True(current.Start >= previous.Start + previous.Length, "highlight tokens stay sorted and non-overlapping");
            }

            Harness.Equal(2, quotedMultiLineCodeTokens.Count(t => t.Kind == TokenKind.String), "cross-line code span is split per content line");
            Harness.Equal(2, quotedMultiLineCodeTokens.Count(t => t.Kind == TokenKind.Comment), "quote markers stay comment tokens");

            const string quotedMultiLineLink = "> [some\n> link](url)";
            List<InlineObject> quotedMultiLineObjects = InlineObjectParser.FindAll(quotedMultiLineLink);
            Harness.Equal(1, quotedMultiLineObjects.Count, "multi-line link inside a quote is found");
            Harness.Equal("some\nlink", quotedMultiLineObjects[0].LinkText, "multi-line label excludes quote prefixes");
            Harness.Equal("url", quotedMultiLineObjects[0].LinkUrl, "multi-line link url parsed");

            const string quotedMultiLineTitle = "> [x](url \"title\n> more\")";
            InlineObject? quotedTitle = InlineObjectParser.FindAt(quotedMultiLineTitle, 3);
            Harness.True(quotedTitle is not null, "multi-line title inside a quote parsed");
            Harness.Equal("title\nmore", quotedTitle!.LinkTitle, "multi-line title excludes quote prefixes");

            string quotedOriginal = quotedMultiLineLink.Substring(quotedMultiLineObjects[0].Start, quotedMultiLineObjects[0].Length);
            Harness.Equal(
                quotedOriginal,
                quotedMultiLineObjects[0].ApplyContinuationPrefixes(quotedMultiLineObjects[0].ToMarkdown()),
                "multi-line replacement keeps the quote prefixes");

            const string listMultiLineLink = "- [some\n  link](url)";
            List<InlineObject> listMultiLineObjects = InlineObjectParser.FindAll(listMultiLineLink);
            Harness.Equal(1, listMultiLineObjects.Count, "multi-line link in a list item is found");
            Harness.Equal("some\nlink", listMultiLineObjects[0].LinkText, "list continuation prefix excluded from the label");
            string listOriginal = listMultiLineLink.Substring(listMultiLineObjects[0].Start, listMultiLineObjects[0].Length);
            Harness.Equal(
                listOriginal,
                listMultiLineObjects[0].ApplyContinuationPrefixes(listMultiLineObjects[0].ToMarkdown()),
                "list continuation prefix preserved on replacement");

            const string quoteBoundary = "Intro [partial\n> link](url)";
            Harness.Equal(0, InlineObjectParser.FindAll(quoteBoundary).Count, "blockquote boundary breaks paragraph continuation");

            const string lazyQuoteLink = "> [some\nlink](url)";
            InlineObject? lazyQuoteObject = InlineObjectParser.FindAt(lazyQuoteLink, 3);
            Harness.True(lazyQuoteObject is not null, "lazy continuation inside the same quote joins the paragraph");
            Harness.Equal("some\nlink", lazyQuoteObject!.LinkText, "lazy quote link label spans the logical lines");

            const string tabCode = "\t[x](y)\n";
            List<Token> tabCodeTokens = SyntaxHighlighter.Tokenize(tabCode, LanguageMode.Markdown, new HighlightState());
            Harness.False(tabCodeTokens.Any(t => t.Kind == TokenKind.LinkText), "tab-indented code stays plain");
            Harness.Equal(0, InlineObjectParser.FindAll(tabCode).Count, "tab-indented code has no object");

            const string tabList = "-\titem\n";
            List<Token> tabListTokens = SyntaxHighlighter.Tokenize(tabList, LanguageMode.Markdown, new HighlightState());
            Harness.True(tabListTokens.Any(t => t.Kind == TokenKind.Punctuation && t.Start == 0), "tab after a list marker is accepted");
        });

        Harness.Test("headings inside containers keep absolute line numbers", () =>
        {
            MarkdownDocument quoteDoc = new MarkdownParser().Parse("Intro\n\n> ## Quoted heading\n");
            HeadingBlock quoted = quoteDoc.Blocks.OfType<QuoteBlock>().Single().Children.OfType<HeadingBlock>().Single();
            Harness.Equal(3, quoted.LineNumber, "heading line inside blockquote");

            MarkdownDocument listDoc = new MarkdownParser().Parse("Intro\n\n- ## Listed heading\n");
            HeadingBlock listed = listDoc.Blocks.OfType<ListBlock>().Single().Items.Single().Children.OfType<HeadingBlock>().Single();
            Harness.Equal(3, listed.LineNumber, "heading line inside list item");

            MarkdownDocument detailsDoc = new MarkdownParser().Parse(
                "Intro\n\n<details>\n<summary>More</summary>\n\n## Details heading\n</details>\n");
            HeadingBlock details = detailsDoc.Blocks.OfType<DetailsBlock>().Single().Children.OfType<HeadingBlock>().Single();
            Harness.Equal(6, details.LineNumber, "heading line inside details");

            MarkdownDocument multilineSummary = new MarkdownParser().Parse(
                "<details>\n<summary>Line one\nLine two</summary>\n\n## After summary\n</details>\n");
            HeadingBlock afterSummary = multilineSummary.Blocks.OfType<DetailsBlock>().Single().Children.OfType<HeadingBlock>().Single();
            Harness.Equal(5, afterSummary.LineNumber, "heading line after a multiline summary");

            MarkdownDocument nestedDetails = new MarkdownParser().Parse(
                "<details>\n<summary>Outer</summary>\n\n<details>\n<summary>Inner</summary>\nc</details>\n\n## After nested\n</details>\n");
            HeadingBlock afterNested = nestedDetails.Blocks.OfType<DetailsBlock>().Single().Children.OfType<HeadingBlock>().Single();
            Harness.Equal(8, afterNested.LineNumber, "heading line after a nested details block");

            MarkdownDocument quoteBlocks = new MarkdownParser().Parse("Intro\n\n> quoted paragraph\n");
            QuoteBlock quote = quoteBlocks.Blocks.OfType<QuoteBlock>().Single();
            Harness.Equal(3, quote.Children.OfType<ParagraphBlock>().Single().LineNumber, "paragraph line inside blockquote");

            MarkdownDocument quoteCode = new MarkdownParser().Parse("Intro\n\n> ```text\n> code\n> ```\n");
            CodeBlock codeInQuote = quoteCode.Blocks.OfType<QuoteBlock>().Single().Children.OfType<CodeBlock>().Single();
            Harness.Equal(3, codeInQuote.LineNumber, "fenced code line inside blockquote");

            MarkdownDocument quoteList = new MarkdownParser().Parse("Intro\n\n> - item\n");
            ListBlock listInQuote = quoteList.Blocks.OfType<QuoteBlock>().Single().Children.OfType<ListBlock>().Single();
            Harness.Equal(3, listInQuote.LineNumber, "list line inside blockquote");
            Harness.Equal(3, listInQuote.Items.Single().LineNumber, "list item line inside blockquote");

            MarkdownDocument quoteTable = new MarkdownParser().Parse("Intro\n\n> | A | B |\n> |---|---|\n> | 1 | 2 |\n");
            TableBlock tableInQuote = quoteTable.Blocks.OfType<QuoteBlock>().Single().Children.OfType<TableBlock>().Single();
            Harness.Equal(3, tableInQuote.LineNumber, "table line inside blockquote");

            MarkdownDocument quoteIndented = new MarkdownParser().Parse("Intro\n\n>     code\n");
            CodeBlock indentedInQuote = quoteIndented.Blocks.OfType<QuoteBlock>().Single().Children.OfType<CodeBlock>().Single();
            Harness.Equal(3, indentedInQuote.LineNumber, "indented code line inside blockquote");
        });

        Harness.Test("markdown fence and code span scanning follows CommonMark edges", () =>
        {
            const string closedWithSpaces = "```\ncode\n```   \n[after](url)\n";
            List<Token> closedTokens = SyntaxHighlighter.Tokenize(closedWithSpaces, LanguageMode.Markdown, new HighlightState());
            Harness.True(closedTokens.Any(t => t.Kind == TokenKind.LinkText), "link after a fence closed with trailing spaces is highlighted");

            const string indented = "    ```\n[after](url)\n";
            List<Token> indentedTokens = SyntaxHighlighter.Tokenize(indented, LanguageMode.Markdown, new HighlightState());
            Harness.True(indentedTokens.Any(t => t.Kind == TokenKind.LinkText), "four-space indented fence does not open a fence");

            const string unequalRun = "``foo```";
            List<Token> runTokens = SyntaxHighlighter.Tokenize(unequalRun, LanguageMode.Markdown, new HighlightState());
            Harness.False(runTokens.Any(t => t.Kind == TokenKind.String), "a longer backtick run does not close a shorter span");

            const string equalRun = "``foo``";
            List<Token> equalTokens = SyntaxHighlighter.Tokenize(equalRun, LanguageMode.Markdown, new HighlightState());
            Harness.True(
                equalTokens.Any(t => t.Kind == TokenKind.String && t.Start == 0 && t.Length == equalRun.Length),
                "an exact backtick run closes the span");

            const string infoBacktick = "```a`b\n[after](url)\n";
            List<Token> infoTokens = SyntaxHighlighter.Tokenize(infoBacktick, LanguageMode.Markdown, new HighlightState());
            Harness.True(infoTokens.Any(t => t.Kind == TokenKind.LinkText), "backtick info string does not open a fence");

            const string indentedCode = "    [x](y)\n\ntext\n";
            List<Token> codeTokens = SyntaxHighlighter.Tokenize(indentedCode, LanguageMode.Markdown, new HighlightState());
            Harness.False(codeTokens.Any(t => t.Kind == TokenKind.LinkText), "links inside indented code stay plain");

            const string headingWithLink = "# [Home](/) and `code`\n";
            List<Token> headingTokens = SyntaxHighlighter.Tokenize(headingWithLink, LanguageMode.Markdown, new HighlightState());
            Harness.True(headingTokens.Any(t => t.Kind == TokenKind.Keyword), "heading marker keeps keyword colour");
            Harness.True(headingTokens.Any(t => t.Kind == TokenKind.LinkText), "link inside heading is highlighted");
            Harness.True(headingTokens.Any(t => t.Kind == TokenKind.String), "code span inside heading is highlighted");

            const string quoteWithLink = "> [Home](/)\n";
            List<Token> quoteTokens = SyntaxHighlighter.Tokenize(quoteWithLink, LanguageMode.Markdown, new HighlightState());
            Harness.True(quoteTokens.Any(t => t.Kind == TokenKind.Comment), "quote marker keeps comment colour");
            Harness.True(quoteTokens.Any(t => t.Kind == TokenKind.LinkText), "link inside blockquote is highlighted");

            const string invalidHeading = "#hashtag\n    [x](y)\n";
            List<Token> hashtagTokens = SyntaxHighlighter.Tokenize(invalidHeading, LanguageMode.Markdown, new HighlightState());
            Harness.False(hashtagTokens.Any(t => t.Kind == TokenKind.Keyword), "hashtag is not a heading");
            Harness.True(hashtagTokens.Any(t => t.Kind == TokenKind.LinkText), "indented link after a hashtag is highlighted");
        });

        Harness.Test("empty destinations, angle brackets and titles round-trip", () =>
        {
            InlineObject? empty = InlineObjectParser.FindAt("[x]()", 1);
            Harness.True(empty is not null, "empty destination link parsed");
            Harness.Equal(string.Empty, empty!.LinkUrl, "empty destination value");
            Harness.Equal("[x]()", empty.ToMarkdown(), "empty destination round-trip");

            InlineObject? blank = InlineObjectParser.FindAt("[x]( )", 1);
            Harness.True(blank is not null, "whitespace-only destination parsed");
            Harness.Equal("[x]()", blank!.ToMarkdown(), "blank destination serializes empty");

            const string spaced = "[space](<a b.md>)";
            InlineObject? angle = InlineObjectParser.FindAt(spaced, 2);
            Harness.True(angle is not null, "angle-bracket destination parsed");
            Harness.Equal("a b.md", angle!.LinkUrl, "angle destination value");
            Harness.Equal(spaced, angle.ToMarkdown(), "angle destination preserved");

            const string unbalanced = "[paren](<a)b.md>)";
            InlineObject? paren = InlineObjectParser.FindAt(unbalanced, 2);
            Harness.True(paren is not null, "unbalanced parenthesis destination parsed");
            Harness.Equal(unbalanced, paren!.ToMarkdown(), "unbalanced parenthesis destination keeps angle brackets");

            InlineObject plain = InlineObjectParser.FindAt("[p](a.md)", 1)!.Clone();
            plain.LinkUrl = "a)b.md";
            Harness.Equal("[p](<a)b.md>)", plain.ToMarkdown(), "edited destination requiring brackets is wrapped");
            plain.LinkUrl = "a b.md";
            Harness.Equal("[p](<a b.md>)", plain.ToMarkdown(), "edited destination with a space is wrapped");

            const string escapedTitle = "[x](url \"Say \\\"hi\\\"\")";
            InlineObject? titled = InlineObjectParser.FindAt(escapedTitle, 1);
            Harness.True(titled is not null, "escaped title parsed");
            Harness.Equal("Say \"hi\"", titled!.LinkTitle, "title is unescaped in the model");
            Harness.Equal(escapedTitle, titled.ToMarkdown(), "title is not double-escaped");
            Harness.True(InlineObjectParser.FindAt(titled.ToMarkdown(), 1) is not null, "serialized title link parses again");

            const string emptyWithTitle = "[x](<> \"Title\")";
            InlineObject? withTitle = InlineObjectParser.FindAt(emptyWithTitle, 1);
            Harness.True(withTitle is not null, "empty angle destination with title parsed");
            Harness.Equal(string.Empty, withTitle!.LinkUrl, "empty angle destination value");
            Harness.Equal("Title", withTitle.LinkTitle, "title after empty destination");
            Harness.Equal(emptyWithTitle, withTitle.ToMarkdown(), "empty destination with title round-trips");

            const string quotedOnly = "[x]( \"Title\")";
            InlineObject? omitted = InlineObjectParser.FindAt(quotedOnly, 1);
            Harness.True(omitted is not null, "omitted destination with quoted title parsed");
            Harness.Equal(string.Empty, omitted!.LinkUrl, "omitted destination value");
            Harness.Equal("Title", omitted.LinkTitle, "quoted title value");
            InlineObject? omittedAgain = InlineObjectParser.FindAt(omitted.ToMarkdown(), 1);
            Harness.True(omittedAgain is not null, "omitted destination serializes parseable");
            Harness.Equal(string.Empty, omittedAgain!.LinkUrl, "omitted destination survives round-trip");
            Harness.Equal("Title", omittedAgain.LinkTitle, "quoted title survives round-trip");

            const string singleOnly = "[x]( 'Single')";
            InlineObject? single = InlineObjectParser.FindAt(singleOnly, 1);
            Harness.True(single is not null, "omitted destination with single-quoted title parsed");
            Harness.Equal(string.Empty, single!.LinkUrl, "single-quoted omitted destination value");
            Harness.Equal("Single", single.LinkTitle, "single-quoted title value");

            const string parenthesizedOnly = "[x]( (Title))";
            InlineObject? parenthesized = InlineObjectParser.FindAt(parenthesizedOnly, 1);
            Harness.True(parenthesized is not null, "omitted destination with parenthesized title parsed");
            Harness.Equal(string.Empty, parenthesized!.LinkUrl, "parenthesized omitted destination value");
            Harness.Equal("Title", parenthesized.LinkTitle, "parenthesized title value");

            const string nestedParenthesized = "[x](url (a (b) c))";
            InlineObject? nestedTitle = InlineObjectParser.FindAt(nestedParenthesized, 1);
            Harness.True(nestedTitle is not null, "parenthesized title with nested parentheses parsed");
            Harness.Equal("url", nestedTitle!.LinkUrl, "nested title destination value");
            Harness.Equal("a (b) c", nestedTitle.LinkTitle, "nested parentheses stay in the title");

            InlineObject cleared = InlineObjectParser.FindAt("[Docs](docs/TESTING.md)", 2)!.Clone();
            cleared.LinkUrl = string.Empty;
            cleared.LinkTitle = "Tooltip";
            Harness.Equal("[Docs](<> \"Tooltip\")", cleared.ToMarkdown(), "cleared address with tooltip stays parseable");
            Harness.True(InlineObjectParser.FindAt(cleared.ToMarkdown(), 2) is not null, "cleared address link parses again");

            InlineObject? escapedLabel = InlineObjectParser.FindAt("[a\\]b](url)", 1);
            Harness.True(escapedLabel is not null, "escaped label bracket parsed");
            Harness.Equal("a]b", escapedLabel!.LinkText, "label bracket is unescaped in the model");
            Harness.Equal("[a\\]b](url)", escapedLabel.ToMarkdown(), "label brackets are escaped on output");

            InlineObject editedLabel = InlineObjectParser.FindAt("[p](a.md)", 1)!.Clone();
            editedLabel.LinkText = "a[b]c\\";
            Harness.Equal("[a[b]c\\\\](a.md)", editedLabel.ToMarkdown(), "balanced brackets are preserved and the backslash is escaped");

            InlineObject editedImage = InlineObjectParser.FindAt("![x](pic.png)", 2)!.Clone();
            editedImage.ImageAlt = "a[b]";
            Harness.Equal("![a[b]](pic.png)", editedImage.ToMarkdown(), "balanced image description brackets are preserved");

            InlineObject leadingBang = InlineObjectParser.FindAt("[p](a.md)", 1)!.Clone();
            leadingBang.LinkText = "![alt](url)";
            string bangMarkdown = leadingBang.ToMarkdown();
            Harness.Equal("[\\![alt](url)](a.md)", bangMarkdown, "standalone image label keeps the leading bang escaped");
            InlineObject? bangReparsed = InlineObjectParser.FindAt(bangMarkdown, 1);
            Harness.True(bangReparsed is not null, "link with leading bang text parses again");
            Harness.Equal(InlineObjectKind.Link, bangReparsed!.Kind, "leading bang text stays a link");
            Harness.Equal("![alt](url)", bangReparsed.LinkText, "leading bang text round-trips");

            const string nestedImageLabel = "[![alt](img) text](url)";
            InlineObject? nestedLabel = InlineObjectParser.FindAt(nestedImageLabel, 3);
            Harness.True(nestedLabel is not null, "link with nested image parsed");
            Harness.Equal(InlineObjectKind.Link, nestedLabel!.Kind, "nested image link stays a link");
            Harness.Equal("![alt](img) text", nestedLabel.LinkText, "nested image markdown kept in the label");
            Harness.Equal(nestedImageLabel, nestedLabel.ToMarkdown(), "nested image markdown is preserved");

            const string codeBracketLabel = "[a `]` b](url)";
            List<InlineObject> codeBracketObjects = InlineObjectParser.FindAll(codeBracketLabel);
            Harness.Equal(1, codeBracketObjects.Count, "bracket inside a code span does not close the label");
            Harness.Equal("a `]` b", codeBracketObjects[0].LinkText, "label keeps the code span bracket");
            Harness.Equal(codeBracketLabel, codeBracketObjects[0].ToMarkdown(), "code span brackets are not escaped on output");
            List<Token> codeBracketTokens = SyntaxHighlighter.Tokenize(codeBracketLabel, LanguageMode.Markdown, new HighlightState());
            Harness.True(codeBracketTokens.Any(t => t.Kind == TokenKind.LinkText), "label with code-span bracket is highlighted");

            const string codeBackslashLabel = "[a `\\*` b](url)";
            InlineObject? codeBackslashObject = InlineObjectParser.FindAt(codeBackslashLabel, 3);
            Harness.True(codeBackslashObject is not null, "label with a code span containing a backslash parses");
            Harness.Equal("a `\\*` b", codeBackslashObject!.LinkText, "code span backslash stays literal in the label");
            Harness.Equal(codeBackslashLabel, codeBackslashObject.ToMarkdown(), "code span backslash label round-trips");

            const string escapedEmphasisLabel = "[a \\*b\\*](url)";
            InlineObject? escapedEmphasis = InlineObjectParser.FindAt(escapedEmphasisLabel, 3);
            Harness.True(escapedEmphasis is not null, "escaped emphasis label parsed");
            Harness.Equal("a *b*", escapedEmphasis!.LinkText, "escaped emphasis is unescaped in the model");
            Harness.Equal(escapedEmphasisLabel, escapedEmphasis.ToMarkdown(), "escaped emphasis label round-trips");

            const string doubleBangSource = "[!![alt](img)](url)";
            InlineObject? doubleBang = InlineObjectParser.FindAt(doubleBangSource, 2);
            Harness.True(doubleBang is not null, "link with double bang parsed");
            Harness.Equal(InlineObjectKind.Link, doubleBang!.Kind, "double bang label stays a link");
            Harness.Equal("!![alt](img)", doubleBang.LinkText, "double bang label keeps both bangs");
            Harness.Equal(doubleBangSource, doubleBang.ToMarkdown(), "double bang link round-trips");

            const string bangFragmentSource = "[!a[b](c)](url)";
            InlineObject? bangFragment = InlineObjectParser.FindAt(bangFragmentSource, 3);
            Harness.True(bangFragment is not null, "link with bang fragment parsed");
            Harness.Equal(InlineObjectKind.Link, bangFragment!.Kind, "bang fragment stays a link");
            Harness.Equal("!a[b](c)", bangFragment.LinkText, "bang fragment label keeps its text");
            Harness.Equal(bangFragmentSource, bangFragment.ToMarkdown(), "bang fragment link round-trips");

            InlineObject unmatchedOpen = InlineObjectParser.FindAt("[p](a.md)", 1)!.Clone();
            unmatchedOpen.LinkText = "a[b";
            Harness.Equal("[a\\[b](a.md)", unmatchedOpen.ToMarkdown(), "unbalanced opening bracket is escaped");
            Harness.Equal("a[b", InlineObjectParser.FindAt(unmatchedOpen.ToMarkdown(), 1)!.LinkText, "unbalanced bracket round-trips");

            InlineObject backslash = InlineObjectParser.FindAt("[p](a.md)", 1)!.Clone();
            backslash.LinkUrl = "C:\\";
            string backslashMarkdown = backslash.ToMarkdown();
            Harness.Equal("[p](C:" + new string('\\', 2) + ")", backslashMarkdown, "destination backslashes are escaped");
            InlineObject? backslashReparsed = InlineObjectParser.FindAt(backslashMarkdown, 1);
            Harness.True(backslashReparsed is not null, "backslash destination parses again");
            Harness.Equal("C:\\", backslashReparsed!.LinkUrl, "backslash destination round-trips");

            string angledBackslashSource = "[p](<C:" + new string('\\', 2) + ">)";
            InlineObject? angledBackslash = InlineObjectParser.FindAt(angledBackslashSource, 1);
            Harness.True(angledBackslash is not null, "angle destination with backslash parses");
            Harness.Equal("C:\\", angledBackslash!.LinkUrl, "angle destination backslash is unescaped");
            Harness.Equal(angledBackslashSource, angledBackslash.ToMarkdown(), "angle destination backslash round-trips");

            const string windowsPathSource = "[guide](docs\\guide.md)";
            InlineObject? windowsPath = InlineObjectParser.FindAt(windowsPathSource, 3);
            Harness.True(windowsPath is not null, "windows-style path destination parses");
            Harness.Equal("docs\\guide.md", windowsPath!.LinkUrl, "literal backslash before a letter is kept");
            Harness.Equal(windowsPathSource, windowsPath.ToMarkdown(), "windows-style path round-trips");

            const string angleGreaterSource = "[p](<a\\>b>)";
            InlineObject? angleGreater = InlineObjectParser.FindAt(angleGreaterSource, 1);
            Harness.True(angleGreater is not null, "angle destination with escaped > parses");
            Harness.Equal("a>b", angleGreater!.LinkUrl, "escaped > is unescaped in the model");
            Harness.Equal(angleGreaterSource, angleGreater.ToMarkdown(), "angle destination escapes > on output");
            Harness.True(InlineObjectParser.FindAt(angleGreater.ToMarkdown(), 1) is not null, "serialized angle destination with > parses again");

            InlineObject angleEdited = InlineObjectParser.FindAt("[p](<a b.md>)", 1)!.Clone();
            angleEdited.LinkUrl = "a>b";
            string angleEditedMarkdown = angleEdited.ToMarkdown();
            Harness.Equal("[p](<a\\>b>)", angleEditedMarkdown, "edited angle destination escapes >");
            Harness.Equal("a>b", InlineObjectParser.FindAt(angleEditedMarkdown, 1)!.LinkUrl, "edited angle destination with > round-trips");

            InlineObject leadingAngle = InlineObjectParser.FindAt("[p](a.md)", 1)!.Clone();
            leadingAngle.LinkUrl = "<abc";
            string leadingAngleMarkdown = leadingAngle.ToMarkdown();
            Harness.Equal("[p](<\\<abc>)", leadingAngleMarkdown, "destination starting with < is angle-bracketed and escaped");
            Harness.Equal("<abc", InlineObjectParser.FindAt(leadingAngleMarkdown, 1)!.LinkUrl, "leading < destination round-trips");

            const string adjacent = "[a](b)[c](d)";
            InlineObject? second = InlineObjectParser.FindAt(adjacent, 6);
            Harness.True(second is not null, "object at an adjacent boundary is found");
            Harness.Equal("c", second!.LinkText, "offset at the boundary belongs to the following object");
        });
    }

    private static bool IsNear(Color a, Color b) =>
        Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B) < 30;

    private static float AnchorScroll(DocumentView view, string anchor)
    {
        float top = view.Renderer!.Layout!.Anchors[anchor].Top - view.Padding.Top + 12f;
        return Math.Clamp(top, 0f, MathF.Max(0f, view.ContentHeight - view.ClientSize.Height + 40f));
    }
}
