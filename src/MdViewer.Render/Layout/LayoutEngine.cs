using System.Drawing;
using System.Globalization;
using System.Text;
using MdViewer.Core.Formulas;
using MdViewer.Core.Highlighting;
using MdViewer.Core.Markdown;
using MdViewer.Core.Text;
using MdViewer.Render.Formulas;
using MdViewer.Render.Media;
using MdViewer.Render.Text;
using MdViewer.Render.Theming;

namespace MdViewer.Render.Layout;

/// <summary>Measures a parsed document into positioned visuals for a given width.</summary>
public sealed class LayoutEngine
{
    private const int CodeCollapseLines = 24;

    private const int CodeCollapsePreview = 12;
    private readonly Theme _theme;
    private readonly FontBook _fonts;
    private readonly ImageCache _images;
    private readonly RenderSettings _settings;
    private readonly LayoutContext _context;
    private readonly InlineShaper _shaper;
    private MarkdownDocument _document = null!;
    private Dictionary<string, string> _equationTags = new(StringComparer.Ordinal);

    public LayoutEngine(Theme theme, FontBook fonts, ImageCache images, RenderSettings settings)
    {
        _theme = theme;
        _fonts = fonts;
        _images = images;
        _settings = settings;
        _shaper = new InlineShaper(fonts, images, theme) { UnderlineLinks = settings.UnderlineLinks };
        _context = new LayoutContext
        {
            Theme = theme,
            Fonts = fonts,
            Images = images,
            Settings = settings,
            Shaper = _shaper,
        };
    }

    private Typography Type => _theme.Type;

    public DocumentLayout Layout(MarkdownDocument document, float width, DocumentLayout? previous = null)
    {
        _document = document;
        _images.BeginLayout();
        _images.BaseDirectory = document.FilePath is null
            ? Directory.GetCurrentDirectory()
            : DocumentSource.BaseDirectoryOrUrl(document.FilePath);
        _shaper.BaseDirectory = _images.BaseDirectory;
        _shaper.MaxMathDepth = document.Options.MaxMathDepth;
        _equationTags = CollectEquationTags(document);
        _shaper.EquationTagMap = _equationTags;

        string signature = _theme.Scale.ToString("0.####", CultureInfo.InvariantCulture)
            + "|" + _theme.IsDark + "|" + _theme.SerifReading + "|" + _fonts.DpiScale.ToString("0.####", CultureInfo.InvariantCulture)
            + "|" + _settings.NumberHeadings + "|" + _settings.CodeLineNumbers + "|" + _settings.WrapCode
            + "|" + _settings.ShowFrontMatter + "|" + _settings.UnderlineLinks + "|" + _settings.ShowHeadingAnchors
            + "|" + _settings.CollapseCode
            + "|" + (_settings.ExpandedCode is { Count: > 0 } expanded
                ? string.Join(",", expanded.OrderBy(id => id, StringComparer.Ordinal))
                : string.Empty);
        bool canReuse = previous is not null
            && previous.Signature == signature
            && MathF.Abs(previous.Width - width) < 0.5f
            && previous.Blocks.Count == document.Blocks.Length;

        var layout = new DocumentLayout { Width = width, Signature = signature };
        float y = Px(Type.PagePaddingTop);
        layout.ContentTop = y;

        BlockLayout[] blocks = LayoutBlocks(document.Blocks, 0f, width, ref y, canReuse ? previous!.Blocks.ToArray() : null);
        foreach (BlockLayout block in blocks)
        {
            layout.Blocks.Add(block);
            if (block.AnchorId is { Length: > 0 } id)
            {
                layout.Anchors[id] = block;
            }
        }

        layout.Height = y + Px(Type.PagePaddingBottom);

        if (_settings.ShowFrontMatter)
        {
            // front matter is drawn by the view as a header card, not as a block
        }

        foreach (BlockLayout block in layout.Blocks)
        {
            block.CollectLinks(layout.Links);
        }

        return layout;
    }

    private static CodeDiffKind DiffKindOf(bool diff, string line)
    {
        if (!diff || line.Length == 0)
        {
            return CodeDiffKind.None;
        }

        if (line.StartsWith("+++", StringComparison.Ordinal) || line.StartsWith("---", StringComparison.Ordinal)
            || line.StartsWith("diff ", StringComparison.Ordinal) || line.StartsWith("index ", StringComparison.Ordinal)
            || line.StartsWith("Index:", StringComparison.Ordinal) || line.StartsWith("===", StringComparison.Ordinal))
        {
            return CodeDiffKind.Header;
        }

        if (line.StartsWith("@@", StringComparison.Ordinal))
        {
            return CodeDiffKind.Hunk;
        }

        return line[0] switch
        {
            '+' => CodeDiffKind.Added,
            '-' => CodeDiffKind.Removed,
            _ => CodeDiffKind.None,
        };
    }

    private static TokenKind TokenKindOf(List<Token> tokens, int index)
    {
        int lo = 0;
        int hi = tokens.Count - 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) / 2;
            Token token = tokens[mid];
            if (index < token.Start)
            {
                hi = mid - 1;
            }
            else if (index >= token.Start + token.Length)
            {
                lo = mid + 1;
            }
            else
            {
                return token.Kind;
            }
        }

        return TokenKind.Plain;
    }

    // ------------------------------------------------------------------- math
    private static Dictionary<string, string> CollectEquationTags(MarkdownDocument document)
    {
        var formulas = new List<string>();
        void WalkInlines(Inline[]? inlines)
        {
            if (inlines is null)
            {
                return;
            }

            foreach (Inline inline in inlines)
            {
                switch (inline)
                {
                    case MathInline math:
                        formulas.Add(math.Tex);
                        break;
                    case StyledInline styled:
                        WalkInlines(styled.Children);
                        break;
                    case LinkInline link:
                        WalkInlines(link.Children);
                        break;
                }
            }
        }

        void WalkBlocks(IEnumerable<Block> blocks)
        {
            foreach (Block block in blocks)
            {
                switch (block)
                {
                    case MathBlock math:
                        formulas.Add(math.Tex);
                        break;
                    case ParagraphBlock paragraph:
                        WalkInlines(paragraph.Inlines);
                        break;
                    case HeadingBlock heading:
                        WalkInlines(heading.Inlines);
                        break;
                    case QuoteBlock quote:
                        WalkBlocks(quote.Children);
                        break;
                    case AlertBlock alert:
                        WalkBlocks(alert.Children);
                        break;
                    case ListBlock list:
                        foreach (ListItem item in list.Items)
                        {
                            WalkBlocks(item.Children);
                        }

                        break;
                    case FootnoteSectionBlock footnotes:
                        foreach (FootnoteNote note in footnotes.Notes)
                        {
                            WalkBlocks(note.Children);
                        }

                        break;
                }
            }
        }

        WalkBlocks(document.Blocks);
        return EquationTags.Collect(formulas);
    }

    /// <summary>Keeps every column above <paramref name="floor"/> by taking width from the widest ones.</summary>
    private static void ClampColumns(float[] widths, float available, float floor)
    {
        // Water-filling: raise the narrow columns to the floor, take the excess back
        // from the others proportionally, and repeat in case another one fell below.
        for (int pass = 0; pass < widths.Length; pass++)
        {
            bool raised = false;
            float total = 0f;
            for (int c = 0; c < widths.Length; c++)
            {
                if (widths[c] < floor)
                {
                    widths[c] = floor;
                    raised = true;
                }

                total += widths[c];
            }

            if (!raised || total <= available)
            {
                return;
            }

            float excess = total - available;
            float others = 0f;
            for (int c = 0; c < widths.Length; c++)
            {
                if (widths[c] > floor)
                {
                    others += widths[c];
                }
            }

            if (others <= 0)
            {
                return;
            }

            float scale = MathF.Max(0f, (others - excess) / others);
            for (int c = 0; c < widths.Length; c++)
            {
                if (widths[c] > floor)
                {
                    widths[c] *= scale;
                }
            }
        }
    }

    private float Px(float dip) => dip * _theme.Scale * _fonts.DpiScale;

    // ------------------------------------------------------------- block flow
    private BlockLayout[] LayoutBlocks(Block[] blocks, float left, float width, ref float y, BlockLayout[]? previous = null)
    {
        var result = new List<BlockLayout>(blocks.Length);
        bool first = true;
        float carry = 0f;

        for (int index = 0; index < blocks.Length; index++)
        {
            Block block = blocks[index];
            float before = first ? 0f : Before(block);
            y += MathF.Max(carry, before);

            string fingerprint = BlockSignatures.Of(block);
            if (previous is not null && index < previous.Length)
            {
                BlockLayout candidate = previous[index];
                if (BlockSignatures.IsReusable(candidate)
                    && fingerprint.Length > 0
                    && candidate.Fingerprint == fingerprint
                    && candidate.Source.GetType() == block.GetType()
                    && MathF.Abs(candidate.Left - left) < 0.5f
                    && MathF.Abs(candidate.Width - width) < 0.5f)
                {
                    // Unchanged block: reuse its measured visuals and just move it to the new Y.
                    candidate.Top = y;
                    candidate.Source = block;
                    if (candidate is HeadingVisual reusedHeading && block is HeadingBlock reusedSource)
                    {
                        reusedHeading.Number = _settings.NumberHeadings ? reusedSource.Number : null;
                    }

                    result.Add(candidate);
                    y += candidate.Height;
                    carry = After(block);
                    first = false;
                    continue;
                }
            }

            BlockLayout visual = LayoutBlock(block, left, width, ref y);
            visual.Fingerprint = fingerprint;
            visual.Source = block;
            result.Add(visual);
            carry = After(block);
            first = false;
        }

        return [.. result];
    }

    private float Before(Block block) => block switch
    {
        HeadingBlock heading => Px(Type.HeadingSpaceBefore[Math.Clamp(heading.Level - 1, 0, 5)]),
        FootnoteSectionBlock => Px(28f),
        _ => 0f,
    };

    private float After(Block block) => block switch
    {
        HeadingBlock heading => Px(Type.HeadingSpaceAfter[Math.Clamp(heading.Level - 1, 0, 5)]),
        ParagraphBlock => Px(Type.ParagraphGap),
        CodeBlock or MermaidBlock => Px(Type.BlockGap),
        TableBlock => Px(Type.BlockGap),
        ListBlock => Px(Type.BlockGap),
        QuoteBlock or AlertBlock => Px(Type.BlockGap),
        ImageBlock => Px(Type.BlockGap),
        MathBlock => Px(Type.BlockGap),
        DefinitionListBlock => Px(Type.BlockGap * 0.9f),
        TocBlock => Px(Type.BlockGap),
        ChainBlock => Px(Type.ParagraphGap),
        HtmlBlock => Px(Type.BlockGap),
        _ => Px(Type.BlockGap * 0.6f),
    };

    private BlockLayout LayoutBlock(Block block, float left, float width, ref float y)
    {
        switch (block)
        {
            case HeadingBlock heading:
                return LayoutHeading(heading, left, width, ref y);
            case ParagraphBlock paragraph:
                return LayoutParagraph(paragraph, left, width, ref y);
            case CodeBlock code:
                return LayoutCode(code, left, width, ref y);
            case MathBlock math:
                return LayoutMath(math, left, width, ref y);
            case QuoteBlock quote:
                return LayoutQuote(quote, left, width, ref y);
            case AlertBlock alert:
                return LayoutAlert(alert, left, width, ref y);
            case DetailsBlock details:
                return LayoutDetails(details, left, width, ref y);
            case ListBlock list:
                return LayoutList(list, left, width, ref y, 0);
            case TableBlock table:
                return LayoutTable(table, left, width, ref y);
            case ThematicBreakBlock:
                {
                    float height = Px(26f);
                    var visual = new DividerVisual { Source = block, Ctx = _context, Top = y, Left = left, Width = width, Height = height };
                    y += height;
                    return visual;
                }

            case ImageBlock image:
                return LayoutImage(image, left, width, ref y);
            case HtmlBlock html:
                return LayoutHtml(html, left, width, ref y);
            case ChainBlock chain:
                return LayoutChain(chain, left, width, ref y);
            case DefinitionListBlock definitions:
                return LayoutDefinitions(definitions, left, width, ref y);
            case TocBlock:
                return LayoutToc(left, width, ref y);
            case MermaidBlock mermaid:
                return LayoutMermaid(mermaid, left, width, ref y);
            case FootnoteSectionBlock footnotes:
                return LayoutFootnotes(footnotes, left, width, ref y);
            default:
                {
                    var visual = new DividerVisual { Source = block, Ctx = _context, Top = y, Left = left, Width = width, Height = Px(8f) };
                    y += Px(8f);
                    return visual;
                }
        }
    }

    // --------------------------------------------------------------- headings
    private BlockLayout LayoutHeading(HeadingBlock heading, float left, float width, ref float y)
    {
        float size = Type.HeadingSizes[Math.Clamp(heading.Level - 1, 0, 5)] * _theme.Scale;
        Font font = _fonts.DisplayFont(size, FontStyle.Bold);
        TextStyle style = BodyStyle(font, size, _theme.Colors.Text);
        ShapedText shaped = _shaper.Shape(heading.Inlines, width, style, 1.24f);

        bool rule = heading.Level <= 2;
        float ruleSpace = rule ? Px(12f) : 0f;
        float height = shaped.Height + ruleSpace;

        var visual = new HeadingVisual
        {
            Source = heading,
            Ctx = _context,
            Text = shaped,
            Level = heading.Level,
            Number = _settings.NumberHeadings ? heading.Number : null,
            ShowRule = rule,
            GutterLeft = left - Px(46f),
            Top = y,
            Left = left,
            Width = width,
            Height = height,
            AnchorId = heading.Id,
        };

        y += height;
        return visual;
    }

    private BlockLayout LayoutParagraph(ParagraphBlock paragraph, float left, float width, ref float y)
    {
        TextStyle style = BodyStyle(_fonts.ReadingFont(Type.BaseSize * _theme.Scale, _theme.SerifReading), Type.BaseSize * _theme.Scale, _theme.Colors.Text);
        ShapedText shaped = _shaper.Shape(paragraph.Inlines, width, style, Type.LineHeight);

        var visual = new TextVisual
        {
            Source = paragraph,
            Ctx = _context,
            Text = shaped,
            Top = y,
            Left = left,
            Width = width,
            Height = shaped.Height,
        };

        y += shaped.Height;
        return visual;
    }

    private TextStyle BodyStyle(Font font, float sizeDip, Color color) => new()
    {
        Font = font,
        Family = font.FontFamily.Name,
        SizeDip = sizeDip,
        Color = color,
    };

    // ------------------------------------------------------------------- code
    private BlockLayout LayoutCode(CodeBlock code, float left, float width, ref float y)
    {
        // Graphviz DOT, D2 and PlantUML subsets are translated to Mermaid and drawn natively.
        if (MdViewer.Core.Diagrams.DiagramAdapters.IsDiagramLanguage(code.Language)
            && MdViewer.Core.Diagrams.DiagramAdapters.TryConvert(code.Language, code.Text, out string converted, out _))
        {
            BlockLayout? diagram = TryCreateDiagramVisual(code, converted, left, width, ref y);
            if (diagram is not null)
            {
                return diagram;
            }
        }

        float lineHeight = Type.MonoSize * Type.MonoLineHeight * _theme.Scale;
        Font mono = _fonts.MonoFont(Type.MonoSize * _theme.Scale);
        FontLineMetrics metrics = _fonts.Metrics(mono);
        float ascent = metrics.Ascent;
        float padding = Px(14f);
        float header = code.Language is { Length: > 0 } || code.Title is { Length: > 0 } ? Px(30f) : 0f;
        string anchorId = "code-" + y.ToString("0", CultureInfo.InvariantCulture);

        LanguageMode mode = SyntaxHighlighter.Resolve(code.Language);
        bool diff = mode == LanguageMode.Diff;
        var state = new HighlightState();
        List<Token> tokens = SyntaxHighlighter.Tokenize(code.Text, mode, state);

        string[] rawLines = code.Text.Length == 0 ? [string.Empty] : code.Text.Split('\n');
        bool collapsed = _settings.CollapseCode
            && rawLines.Length > CodeCollapseLines
            && _settings.ExpandedCode?.Contains(anchorId) != true;
        int visibleLogical = collapsed ? CodeCollapsePreview : rawLines.Length;
        int hiddenLines = collapsed ? rawLines.Length - visibleLogical : 0;

        bool lineNumbers = _settings.CodeLineNumbers;
        float gutter = lineNumbers
            ? _fonts.Measure(new string('0', rawLines.Length.ToString(CultureInfo.InvariantCulture).Length), mono) + Px(18f)
            : 0f;
        float available = MathF.Max(Px(40f), width - (padding * 2f) - gutter);

        var lines = new List<CodeLine>(Math.Min(rawLines.Length, visibleLogical) + 4);
        int offset = 0;

        for (int lineIndex = 0; lineIndex < visibleLogical; lineIndex++)
        {
            string raw = rawLines[lineIndex];
            CodeDiffKind diffKind = DiffKindOf(diff, raw);
            var line = new CodeLine
            {
                Height = MathF.Max(lineHeight, ascent + metrics.Descent),
                Number = lineIndex + 1,
                Diff = diffKind,
            };
            int lineStart = offset;
            int lineEnd = offset + raw.Length;

            float column = 0f;
            int i = lineStart;
            while (i < lineEnd)
            {
                TokenKind kind = TokenKindOf(tokens, i);
                int runStart = i;
                while (i < lineEnd && TokenKindOf(tokens, i) == kind)
                {
                    i++;
                }

                string text = code.Text[runStart..i];
                float widthPx = _fonts.Measure(text, mono);
                Color color = diff ? DiffColor(diffKind, kind) : CodeColor(kind);

                if (_settings.WrapCode && column > 0 && column + widthPx > available)
                {
                    // simple character wrap: split this run at the boundary
                    var headBuilder = new StringBuilder();
                    float headWidth = 0f;
                    foreach (char ch in text)
                    {
                        headBuilder.Append(ch);
                        float candidate = _fonts.Measure(headBuilder.ToString(), mono);
                        if (column + candidate > available)
                        {
                            headBuilder.Length--;
                            break;
                        }

                        headWidth = candidate;
                    }

                    if (headBuilder.Length > 0)
                    {
                        string head = headBuilder.ToString();
                        line.Runs.Add(MakeCodeRun(head, kind, column + gutter, headWidth, mono, ascent, metrics, color));
                        line.Width = column + headWidth + gutter;
                        lines.Add(line);

                        line = new CodeLine
                        {
                            Height = lineHeight,
                            Number = 0,
                            Diff = diffKind,
                        };
                        text = text[head.Length..];
                        widthPx = _fonts.Measure(text, mono);
                        column = 0;
                    }
                }

                if (text.Length > 0)
                {
                    line.Runs.Add(MakeCodeRun(text, kind, column + gutter, widthPx, mono, ascent, metrics, color));
                    column += widthPx;
                    line.Width = column + gutter;
                }
            }

            lines.Add(line);
            offset = lineEnd + 1;
        }

        float contentHeight = lines.Sum(l => l.Height);
        float collapseBar = collapsed ? Px(30f) : 0f;
        float height = header + padding + contentHeight + collapseBar + (padding * 0.75f);

        var visual = new CodeVisual
        {
            Source = code,
            Ctx = _context,
            Language = code.Language ?? string.Empty,
            Title = code.Title,
            Lines = lines,
            Top = y,
            Left = left,
            Width = width,
            Height = height,
            AnchorId = anchorId,
            Gutter = gutter,
            LineNumbers = lineNumbers,
            CanCollapse = rawLines.Length > CodeCollapseLines,
            Collapsible = collapsed,
            HiddenLines = hiddenLines,
            CollapseBarHeight = collapseBar,
        };

        y += height;
        return visual;
    }

    private Run MakeCodeRun(string text, TokenKind kind, float x, float width, Font mono, float ascent, FontLineMetrics metrics, Color color) => new()
    {
        Text = text,
        Style = new TextStyle
        {
            Font = mono,
            Family = _fonts.MonoFamily,
            SizeDip = Type.MonoSize * _theme.Scale,
            Color = color,
        },
        X = x,
        Width = width,
        Height = metrics.LineSpacing,
        Ascent = ascent,
    };

    private Color DiffColor(CodeDiffKind kind, TokenKind token) => kind switch
    {
        CodeDiffKind.Added => _theme.Colors.DiffAddText,
        CodeDiffKind.Removed => _theme.Colors.DiffDelText,
        CodeDiffKind.Hunk => _theme.Colors.DiffHunkText,
        CodeDiffKind.Header => _theme.Colors.Comment,
        _ => CodeColor(token),
    };

    private Color CodeColor(TokenKind kind) => kind switch
    {
        TokenKind.Keyword => _theme.Colors.Keyword,
        TokenKind.String => _theme.Colors.String,
        TokenKind.Number => _theme.Colors.Number,
        TokenKind.Comment => _theme.Colors.Comment,
        TokenKind.Type => _theme.Colors.TypeName,
        TokenKind.Function => _theme.Colors.Function,
        TokenKind.Punctuation => _theme.Colors.Punctuation,
        TokenKind.Property => _theme.Colors.TypeName,
        TokenKind.Tag => _theme.Colors.Keyword,
        TokenKind.Attribute => _theme.Colors.Function,
        _ => _theme.Colors.CodeText,
    };

    private BlockLayout LayoutMath(MathBlock math, float left, float width, ref float y)
    {
        float pad = Px(18f);
        float size = Type.BaseSize * 1.12f * _theme.Scale * _fonts.DpiScale;
        string tex = EquationTags.Substitute(math.Tex, _equationTags);
        MathLines lines = MathParser.Parse(tex, display: true, _document.Options.MaxMathDepth);
        MathBox box = new MathLayout(_fonts, _theme.Colors.Text).Build(lines, size, display: true);

        // A long display formula shrinks until it fits the page instead of overflowing.
        float available = MathF.Max(120f, width - (pad * 2f));
        for (int attempt = 0; attempt < 10 && box.Width > available && size > 9f; attempt++)
        {
            size *= 0.88f;
            box = new MathLayout(_fonts, _theme.Colors.Text).Build(lines, size, display: true);
        }

        float height = box.Height + (pad * 2f);
        var visual = new MathBlockVisual
        {
            Source = math,
            Ctx = _context,
            Box = box,
            Padding = pad,
            Tag = lines.Tag,
            Top = y,
            Left = left,
            Width = width,
            Height = height,
        };

        y += height + Px(6f);
        return visual;
    }

    // ---------------------------------------------------------------- quotes
    private BlockLayout LayoutQuote(QuoteBlock quote, float left, float width, ref float y)
    {
        float padX = Px(18f);
        float padY = Px(14f);
        float start = y;
        float innerY = start + padY;
        BlockLayout[] children = LayoutBlocks(quote.Children, left + padX, width - padX - Px(6f), ref innerY);
        float height = innerY - start + padY;

        var visual = new QuoteVisual
        {
            Source = quote,
            Ctx = _context,
            Children = children,
            Top = start,
            Left = left,
            Width = width,
            Height = height,
        };

        y = start + height;
        return visual;
    }

    private BlockLayout LayoutAlert(AlertBlock alert, float left, float width, ref float y)
    {
        float padTop = Px(40f);
        float padBottom = Px(14f);
        float indent = Px(38f);
        float start = y;
        float innerY = start + padTop;
        BlockLayout[] children = LayoutBlocks(alert.Children, left + indent, width - indent - Px(16f), ref innerY);
        float height = innerY - start + padBottom;

        var visual = new AlertVisual
        {
            Source = alert,
            Ctx = _context,
            Kind = alert.Kind,
            Label = alert.Kind.ToString(),
            Children = children,
            Top = start,
            Left = left,
            Width = width,
            Height = height,
        };

        y = start + height;
        return visual;
    }

    // ------------------------------------------------------------------ lists
    private BlockLayout LayoutDetails(DetailsBlock details, float left, float width, ref float y)
    {
        float padX = Px(12f);
        float padTop = Px(8f);
        float summaryLeft = left + Px(30f);
        float summaryWidth = MathF.Max(80f, width - Px(44f));
        float size = Type.BaseSize * 0.94f * _theme.Scale;
        Font font = _fonts.UiFont(size, FontStyle.Bold);
        TextStyle style = BodyStyle(font, size, _theme.Colors.Text);
        ShapedText summary = _shaper.Shape(details.Summary, summaryWidth, style, 1.36f);
        float summaryHeight = MathF.Max(summary.Height, font.GetHeight());

        float innerTop = y + padTop + summaryHeight + Px(8f);
        float innerY = innerTop;
        BlockLayout[] children = LayoutBlocks(details.Children, left + Px(14f), MathF.Max(80f, width - Px(28f)), ref innerY);
        float height = innerY - y + Px(10f);
        if (children.Length == 0)
        {
            height = padTop + summaryHeight + Px(10f);
        }

        var visual = new DetailsVisual
        {
            Source = details,
            Ctx = _context,
            Summary = summary,
            Children = children,
            Top = y,
            Left = left + padX - padX,
            Width = width,
            Height = height,
        };

        y += height;
        _ = summaryLeft;
        _ = innerTop;
        return visual;
    }

    private BlockLayout LayoutList(ListBlock list, float left, float width, ref float y, int level)
    {
        float indent = Px(Type.ListIndent);
        float gap = Px(list.Tight ? Type.ListItemGap : Type.ListItemGap * 1.8f);
        float start = y;
        List<ListItemVisual> items = [with(capacity: list.Items.Length)];
        int number = list.Start;

        for (int index = 0; index < list.Items.Length; index++)
        {
            ListItem item = list.Items[index];
            float itemTop = y;
            float contentLeft = left + indent;
            float innerY = itemTop;

            BlockLayout[] children = LayoutBlocks(item.Children, contentLeft, width - indent, ref innerY);

            // nested lists are laid out by LayoutBlocks; the marker tracks the first line
            float markerHeight = Px(20f);
            var marker = new RectangleF(left, itemTop, indent - Px(6f), markerHeight);
            items.Add(new ListItemVisual
            {
                Children = children,
                Marker = marker,
                IsOrdered = list.Ordered,
                Number = list.Ordered ? number.ToString(CultureInfo.InvariantCulture) + "." : null,
                Level = level,
                Task = item.Task,
            });

            y = innerY + gap;
            number++;
        }

        if (items.Count > 0)
        {
            y -= gap;
        }

        var visual = new ListVisual
        {
            Source = list,
            Ctx = _context,
            Items = [.. items],
            Top = start,
            Left = left,
            Width = width,
            Height = MathF.Max(0f, y - start),
        };

        return visual;
    }

    // ----------------------------------------------------------------- tables
    private BlockLayout LayoutTable(TableBlock table, float left, float width, ref float y)
    {
        int columns = table.Headers.Length;
        float padX = Px(12f * 2f);
        var headerStyles = new List<ShapedText>[columns];
        var preferred = new float[columns];
        var minimum = new float[columns];
        var cells = new List<string[]>(table.Rows.Length + 1) { table.Headers };
        foreach (string[] row in table.Rows)
        {
            cells.Add(row);
        }

        Font bodyFont = _fonts.ReadingFont(Type.BaseSize * 0.92f * _theme.Scale, _theme.SerifReading);
        Font headerFont = _fonts.UiFont(Type.BaseSize * 0.92f * _theme.Scale, FontStyle.Bold);
        TextStyle bodyStyle = BodyStyle(bodyFont, Type.BaseSize * 0.92f * _theme.Scale, _theme.Colors.Text);
        TextStyle headerStyle = BodyStyle(headerFont, Type.BaseSize * 0.92f * _theme.Scale, _theme.Colors.Text);

        for (int c = 0; c < columns; c++)
        {
            float maxWidth = 0f;
            float maxWord = 0f;
            for (int r = 0; r < cells.Count; r++)
            {
                Inline[] inlines = ParseCellInlines(cells[r][c]);
                TextStyle style = r == 0 ? headerStyle : bodyStyle;
                ShapedText probe = _shaper.Shape(inlines, 0f, style);
                float cellWidth = probe.Width;
                maxWidth = MathF.Max(maxWidth, cellWidth);
                foreach (string word in cells[r][c].Split(' ', StringSplitOptions.RemoveEmptyEntries))
                {
                    maxWord = MathF.Max(maxWord, _fonts.Measure(word, style.Font));
                }
            }

            preferred[c] = maxWidth + padX;

            // A long unbroken token (a URL inside a cell) must not dictate the column:
            // the shaper breaks it by characters, so the floor stays modest.
            minimum[c] = MathF.Max(MathF.Min(maxWord + padX, Px(132f)), Px(48f));
        }

        float available = width;
        float totalPreferred = preferred.Sum();
        float[] widths = new float[columns];

        if (totalPreferred <= available)
        {
            float extra = available - totalPreferred;
            float weightSum = preferred.Sum();
            for (int c = 0; c < columns; c++)
            {
                widths[c] = preferred[c] + (extra * (weightSum <= 0 ? 1f / columns : preferred[c] / weightSum));
            }
        }
        else
        {
            // The table is never allowed to grow past the page: the previous code took
            // MathF.Max(available, totalMinimum) as its budget, so wide tables spilled
            // out of the sheet and their borders landed inside a column.
            float totalMinimum = minimum.Sum();
            if (totalMinimum <= available)
            {
                float flexible = available - totalMinimum;
                float preferredExtra = preferred.Sum() - totalMinimum;

                for (int c = 0; c < columns; c++)
                {
                    float share = preferredExtra <= 0 ? 1f / columns : (preferred[c] - minimum[c]) / preferredExtra;
                    widths[c] = minimum[c] + (flexible * share);
                }
            }
            else
            {
                float weightSum = preferred.Sum();
                for (int c = 0; c < columns; c++)
                {
                    widths[c] = available * (weightSum <= 0 ? 1f / columns : preferred[c] / weightSum);
                }

                ClampColumns(widths, available, Px(40f));
            }

            float sum = widths.Sum();
            if (sum > 0 && MathF.Abs(sum - available) > 0.5f)
            {
                float scale = available / sum;
                for (int c = 0; c < columns; c++)
                {
                    widths[c] *= scale;
                }
            }
        }

        // header cells
        var headerVisuals = new TableCellVisual[columns];
        for (int c = 0; c < columns; c++)
        {
            ShapedText shaped = _shaper.Shape(ParseCellInlines(table.Headers[c]), widths[c] - padX, headerStyle, 1.42f);
            headerVisuals[c] = new TableCellVisual
            {
                Text = shaped,
                Align = table.Aligns[c],
                EffectiveAlign = table.Aligns[c],
            };
        }

        float headerHeight = headerVisuals.Max(c => c.Text.Height) + Px(16f);
        var rowVisuals = new List<TableCellVisual[]>(table.Rows.Length);
        var rowHeights = new List<float>(table.Rows.Length);

        foreach (string[] row in table.Rows)
        {
            var rowCells = new TableCellVisual[columns];
            float rowHeight = 0f;
            for (int c = 0; c < columns; c++)
            {
                ShapedText shaped = _shaper.Shape(ParseCellInlines(row[c]), widths[c] - padX, bodyStyle, 1.42f);
                rowCells[c] = new TableCellVisual
                {
                    Text = shaped,
                    Align = table.Aligns[c],
                    EffectiveAlign = table.Aligns[c],
                };
                rowHeight = MathF.Max(rowHeight, shaped.Height);
            }

            rowVisuals.Add(rowCells);
            rowHeights.Add(rowHeight + Px(16f));
        }

        float height = headerHeight + rowHeights.Sum();

        var visual = new TableVisual
        {
            Source = table,
            Ctx = _context,
            Headers = headerVisuals,
            Rows = [.. rowVisuals],
            ColumnWidths = widths,
            RowHeights = [.. rowHeights],
            HeaderHeight = headerHeight,
            IsGlossary = table.IsGlossary,
            Top = y,
            Left = left,

            // The drawn border follows the columns, not the page: they are equal by
            // construction once the sum is pinned to the available width.
            Width = widths.Sum(),
            Height = height,
        };

        y += height;
        return visual;
    }

    private Inline[] ParseCellInlines(string cell)
    {
        if (cell.Length == 0)
        {
            return [];
        }

        var parser = new MarkdownParser();
        MarkdownDocument parsed = parser.Parse(cell);
        if (parsed.Blocks is [ParagraphBlock paragraph])
        {
            return paragraph.Inlines;
        }

        return [new TextInline(cell)];
    }

    // ----------------------------------------------------------------- images
    private BlockLayout LayoutImage(ImageBlock image, float left, float width, ref float y)
    {
        ImageAsset asset = _images.Resolve(image.Url);
        float maxWidth = width;
        float imageWidth;
        float imageHeight;

        if (asset.IsUsable)
        {
            imageWidth = image.Width is int explicitWidth
                ? Px(explicitWidth)
                : asset.PixelSize.Width * _theme.Scale * _fonts.DpiScale;

            imageHeight = asset.PixelSize.Width == 0
                ? asset.PixelSize.Height * _theme.Scale * _fonts.DpiScale
                : imageWidth * asset.PixelSize.Height / asset.PixelSize.Width;

            if (imageWidth > maxWidth)
            {
                imageHeight *= maxWidth / imageWidth;
                imageWidth = maxWidth;
            }
        }
        else
        {
            imageWidth = maxWidth;
            imageHeight = Px(72f);
        }

        string? caption = null;
        TextStyle captionStyle = BodyStyle(_fonts.UiFont(Type.BaseSize * 0.82f * _theme.Scale), Type.BaseSize * 0.82f * _theme.Scale, _theme.Colors.TextMuted);
        ShapedText? captionText = null;
        float captionHeight = 0f;

        string captionSource = string.IsNullOrWhiteSpace(image.Alt) ? string.Empty : image.Alt;
        if (captionSource.Length > 0)
        {
            caption = captionSource;
            captionText = _shaper.Shape([new TextInline(captionSource)], width, captionStyle, 1.4f);
            captionHeight = captionText.Height + Px(8f);
        }

        float totalHeight = imageHeight + captionHeight;
        float imageLeft = left + ((width - imageWidth) / 2f);

        var visual = new ImageVisual
        {
            Source = image,
            Ctx = _context,
            Asset = asset,
            ImageRect = new RectangleF(imageLeft, y, imageWidth, imageHeight),
            Caption = caption,
            Alt = image.Alt,
            Top = y,
            Left = left,
            Width = width,
            Height = totalHeight,
        };

        if (captionText is not null)
        {
            visual.CaptionText = captionText;
            visual.CaptionTop = y + imageHeight + Px(8f);
        }

        y += totalHeight;
        return visual;
    }

    // ------------------------------------------------------------------- html
    private BlockLayout LayoutHtml(HtmlBlock html, float left, float width, ref float y)
    {
        Font mono = _fonts.MonoFont(Type.MonoSize * 0.94f * _theme.Scale);
        TextStyle style = BodyStyle(mono, Type.MonoSize * 0.94f * _theme.Scale, _theme.Colors.CodeText);
        ShapedText shaped = _shaper.Shape([new TextInline(html.Html)], width - Px(28f), style, 1.5f);
        float height = shaped.Height + Px(40f);

        var visual = new HtmlVisual
        {
            Source = html,
            Ctx = _context,
            Text = shaped,
            Top = y,
            Left = left,
            Width = width,
            Height = height,
        };

        y += height;
        return visual;
    }

    // ----------------------------------------------------------------- chains
    private BlockLayout LayoutChain(ChainBlock chain, float left, float width, ref float y)
    {
        Font font = _fonts.UiFont(Type.BaseSize * 0.86f * _theme.Scale);
        float padX = Px(10f);
        float chipHeight = Px(26f);
        float arrowWidth = Px(26f);
        float rowGap = Px(10f);

        var parts = new List<(string Text, bool IsNode, bool IsArrow, RectangleF Bounds)>(chain.Parts.Length);
        float x = left;
        float rowTop = y;

        foreach (ChainPart part in chain.Parts)
        {
            if (part.IsArrow)
            {
                if (x + arrowWidth > left + width && x > left)
                {
                    x = left;
                    rowTop += chipHeight + rowGap;
                }

                parts.Add((part.Text, false, true, new RectangleF(x, rowTop, arrowWidth, chipHeight)));
                x += arrowWidth;
                continue;
            }

            float textWidth = _fonts.Measure(part.Text, font);
            float chipWidth = textWidth + (padX * 2f);
            if (x + chipWidth > left + width && x > left)
            {
                x = left;
                rowTop += chipHeight + rowGap;
            }

            parts.Add((part.Text, true, false, new RectangleF(x, rowTop, chipWidth, chipHeight)));
            x += chipWidth + Px(2f);
        }

        float height = rowTop - y + chipHeight;
        var visual = new ChainVisual
        {
            Source = chain,
            Ctx = _context,
            Parts = parts,
            Top = y,
            Left = left,
            Width = width,
            Height = height,
        };

        y += height;
        return visual;
    }

    // ------------------------------------------------------------ definitions
    private BlockLayout LayoutDefinitions(DefinitionListBlock block, float left, float width, ref float y)
    {
        float start = y;
        float termFontSize = Type.BaseSize * _theme.Scale;
        Font termFont = _fonts.ReadingFont(termFontSize, _theme.SerifReading, FontStyle.Bold);
        TextStyle termStyle = BodyStyle(termFont, termFontSize, _theme.Colors.Text);

        var term = _shaper.Shape([new TextInline(block.Items[0].Term)], width, termStyle);
        float termHeight = term.Height;

        var definitionVisuals = new List<BlockLayout[]>(block.Items.Length);
        float indent = Px(20f);
        float innerY = start + termHeight + Px(6f);

        for (int i = 0; i < block.Items[0].Definitions.Count; i++)
        {
            var lines = new List<Block> { new ParagraphBlock { Inlines = [new TextInline(string.Join('\n', block.Items[0].Definitions[i]))] } };
            definitionVisuals.Add(LayoutBlocks([.. lines], left + indent, width - indent, ref innerY));
            innerY += Px(2f);
        }

        var visual = new DefinitionVisual
        {
            Source = block,
            Ctx = _context,
            Term = term,
            Definitions = [.. definitionVisuals],
            Top = start,
            Left = left,
            Width = width,
            Height = innerY - start,
        };

        y = innerY;
        return visual;
    }

    // -------------------------------------------------------------------- toc
    private BlockLayout LayoutToc(float left, float width, ref float y)
    {
        if (_document.Outline.Count == 0)
        {
            float emptyHeight = Px(40f);
            var empty = new DividerVisual { Source = new TocBlock(), Ctx = _context, Top = y, Left = left, Width = width, Height = emptyHeight };
            y += emptyHeight;
            return empty;
        }

        Font font = _fonts.UiFont(Type.BaseSize * 0.94f * _theme.Scale);
        float rowBase = Type.BaseSize * 0.94f * _theme.Scale * 1.75f;
        var items = new List<(int Level, string Text, string Target, RectangleF Bounds)>();
        float rowTop = y + Px(34f);
        float indentUnit = Px(14f);

        foreach (HeadingInfo heading in _document.Outline)
        {
            if (heading.Level > 4)
            {
                continue;
            }

            float indent = (heading.Level - 1) * indentUnit;
            float rowHeight = rowBase;
            var bounds = new RectangleF(left + Px(16f) + indent, rowTop, width - Px(32f) - indent, rowHeight);
            string text = heading.Number is { Length: > 0 } && _settings.NumberHeadings ? heading.Number + "  " + heading.Text : heading.Text;
            items.Add((heading.Level, text, heading.Id, bounds));
            rowTop += rowHeight;
        }

        float height = rowTop - y + Px(14f);
        var visual = new TocVisual
        {
            Source = new TocBlock(),
            Ctx = _context,
            Items = items,
            Top = y,
            Left = left,
            Width = width,
            Height = height,
        };

        y += height;
        return visual;
    }

    // ---------------------------------------------------------------- mermaid
    private BlockLayout? TryCreateDiagramVisual(Block source, string sourceText, float left, float width, ref float y)
    {
        if (!MdViewer.Core.Diagrams.MermaidDiagrams.TryParseCached(sourceText, out MdViewer.Core.Diagrams.MermaidDiagram? model, out _) || model is null)
        {
            return null;
        }

        var block = new MermaidBlock { Source = sourceText, Title = (source as CodeBlock)?.Title ?? (source as MermaidBlock)?.Title, LineNumber = (source as CodeBlock)?.LineNumber ?? 0 };
        BlockLayout? graphic = model switch
        {
            MdViewer.Core.Diagrams.FlowchartDiagram flow => DiagramVisual.Create(_context, block, flow.Chart, flow.IsState, left, y, width),
            MdViewer.Core.Diagrams.SequenceDiagram sequence => SequenceVisual.Create(_context, block, sequence, left, y, width),
            MdViewer.Core.Diagrams.PieDiagram pie => PieVisual.Create(_context, block, pie, left, y, width),
            MdViewer.Core.Diagrams.ClassDiagram classes => ClassVisual.Create(_context, block, classes, left, y, width),
            MdViewer.Core.Diagrams.GanttDiagram gantt => GanttVisual.Create(_context, block, gantt, left, y, width),
            MdViewer.Core.Diagrams.JourneyDiagram journey => JourneyVisual.Create(_context, block, journey, left, y, width),
            MdViewer.Core.Diagrams.ErDiagram er => ErVisual.Create(_context, block, er, left, y, width),
            MdViewer.Core.Diagrams.GitGraphDiagram git => GitGraphVisual.Create(_context, block, git, left, y, width),
            MdViewer.Core.Diagrams.MindmapDiagram mindmap => MindmapVisual.Create(_context, block, mindmap, left, y, width),
            MdViewer.Core.Diagrams.TimelineDiagram timeline => TimelineVisual.Create(_context, block, timeline, left, y, width),
            MdViewer.Core.Diagrams.QuadrantDiagram quadrant => QuadrantVisual.Create(_context, block, quadrant, left, y, width),
            MdViewer.Core.Diagrams.XyChartDiagram chart => XyChartVisual.Create(_context, block, chart, left, y, width),
            MdViewer.Core.Diagrams.BlockDiagram grid => BlockGridVisual.Create(_context, block, grid, left, y, width),
            MdViewer.Core.Diagrams.SankeyDiagram sankey => MoreDiagramVisual.Create(_context, block, sankey, left, y, width),
            MdViewer.Core.Diagrams.RadarDiagram radar => MoreDiagramVisual.Create(_context, block, radar, left, y, width),
            MdViewer.Core.Diagrams.TreemapDiagram treemap => MoreDiagramVisual.Create(_context, block, treemap, left, y, width),
            MdViewer.Core.Diagrams.KanbanDiagram kanban => MoreDiagramVisual.Create(_context, block, kanban, left, y, width),
            MdViewer.Core.Diagrams.PacketDiagram packet => MoreDiagramVisual.Create(_context, block, packet, left, y, width),
            MdViewer.Core.Diagrams.RequirementDiagram requirement => MoreDiagramVisual.Create(_context, block, requirement, left, y, width),
            MdViewer.Core.Diagrams.ArchitectureDiagram architecture => MoreDiagramVisual.Create(_context, block, architecture, left, y, width),
            MdViewer.Core.Diagrams.C4Diagram c4 => MoreDiagramVisual.Create(_context, block, c4, left, y, width),
            MdViewer.Core.Diagrams.ZenUmlDiagram zen => MoreDiagramVisual.Create(_context, block, zen, left, y, width),
            _ => null,
        };

        if (graphic is null)
        {
            return null;
        }

        graphic.Source = source;
        graphic.AnchorId = "diagram-" + y.ToString("0", CultureInfo.InvariantCulture);
        y += graphic.Height;
        return graphic;
    }

    private BlockLayout LayoutMermaid(MermaidBlock block, float left, float width, ref float y)
    {
        BlockLayout? diagram = TryCreateDiagramVisual(block, block.Source, left, width, ref y);
        if (diagram is not null)
        {
            return diagram;
        }

        string? error = null;
        if (!MdViewer.Core.Diagrams.MermaidDiagrams.TryParseCached(block.Source, out _, out error) && error is null)
        {
            error = "unsupported diagram";
        }

        Font mono = _fonts.MonoFont(Type.MonoSize * 0.9f * _theme.Scale);
        float lineHeight = _fonts.Metrics(mono).LineSpacing;
        int lines = Math.Max(1, block.Source.Split('\n').Length);
        float height = Px(30f) + (lines * lineHeight) + Px(18f);

        var visual = new MermaidVisual
        {
            Source = block,
            Ctx = _context,
            SourceText = block.Source,
            Top = y,
            Left = left,
            Width = width,
            Height = height,
            Message = error,
        };

        y += height;
        return visual;
    }

    // -------------------------------------------------------------- footnotes
    private BlockLayout LayoutFootnotes(FootnoteSectionBlock block, float left, float width, ref float y)
    {
        float start = y + Px(10f);
        float innerY = start + Px(22f);
        var notes = new List<FootnoteVisual>(block.Notes.Length);

        foreach (FootnoteNote note in block.Notes)
        {
            float noteTop = innerY;
            float noteInner = noteTop;
            BlockLayout[] children = LayoutBlocks(note.Children, left + Px(26f), width - Px(26f), ref noteInner);
            notes.Add(new FootnoteVisual
            {
                Source = note.Children.Length > 0 ? note.Children[0] : new TocBlock(),
                Ctx = _context,
                Number = note.Index,
                Children = children,
                AnchorId = "footnote-" + note.Index.ToString(CultureInfo.InvariantCulture),
                Top = noteTop,
                Left = left,
                Width = width,
                Height = noteInner - noteTop,
            });

            innerY = noteInner + Px(10f);
        }

        float height = innerY - y;
        var visual = new FootnotesSectionVisual
        {
            Source = block,
            Ctx = _context,
            Notes = [.. notes],
            Top = y,
            Left = left,
            Width = width,
            Height = height,
            AnchorId = "footnotes",
        };

        y += height;
        return visual;
    }
}
