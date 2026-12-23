using System.Drawing;
using System.Globalization;
using MdViewer.Core.Diagrams;
using MdViewer.Core.Markdown;
using MdViewer.Render.Rendering;
using MdViewer.Render.Text;

namespace MdViewer.Render.Layout;

/// <summary>erDiagram: entity boxes in a grid with cardinality-labelled relations.</summary>
public sealed class ErVisual : BlockLayout
{
    private readonly Dictionary<string, RectangleF> _boxes = new(StringComparer.Ordinal);
    private float _titleHeight;

    public required LayoutContext Ctx { get; init; }

    public required ErDiagram Diagram { get; init; }

    public static ErVisual Create(LayoutContext ctx, MermaidBlock source, ErDiagram diagram, float left, float top, float width)
    {
        var visual = new ErVisual { Source = source, Ctx = ctx, Diagram = diagram };
        visual.Build(left, top, width);
        return visual;
    }

    private void Build(float left, float top, float width)
    {
        Font titleFont = Ctx.Fonts.UiFont(Ctx.Theme.Type.BaseSize * Ctx.Theme.Scale, FontStyle.Bold);
        _titleHeight = Diagram.Title is { Length: > 0 } ? Ctx.Fonts.Metrics(titleFont).LineSpacing + Ctx.Px(8f) : 0f;

        int count = Math.Max(1, Diagram.Entities.Count);
        int columns = Math.Clamp((int)(width / MathF.Max(1f, Ctx.Px(180f))), 1, count);
        float gap = Ctx.Px(18f);
        float boxWidth = (width - gap * (columns - 1)) / columns;
        Font attrFont = Ctx.Fonts.MonoFont(Ctx.Theme.Type.BaseSize * 0.78f * Ctx.Theme.Scale);
        float attrLine = Ctx.Fonts.Metrics(attrFont).LineSpacing + Ctx.Px(3f);
        float header = Ctx.Px(26f);

        float y = top + _titleHeight;
        int index = 0;
        while (index < Diagram.Entities.Count)
        {
            int rowCount = Math.Min(columns, Diagram.Entities.Count - index);
            float rowHeight = 0f;
            for (int c = 0; c < rowCount; c++)
            {
                ErEntity entity = Diagram.Entities[index + c];
                rowHeight = MathF.Max(rowHeight, header + MathF.Max(1, entity.Attributes.Count) * attrLine + Ctx.Px(8f));
            }

            for (int c = 0; c < rowCount; c++)
            {
                ErEntity entity = Diagram.Entities[index + c];
                float height = header + MathF.Max(1, entity.Attributes.Count) * attrLine + Ctx.Px(8f);
                _boxes[entity.Name] = new RectangleF(left + c * (boxWidth + gap), y, boxWidth, MathF.Max(height, Ctx.Px(40f)));
            }

            y += rowHeight + gap;
            index += rowCount;
        }

        Top = top;
        Left = left;
        Width = width;
        Height = y - top;
    }

    public override void Paint(PaintContext ctx)
    {
        float scale = Ctx.Scale;
        if (Diagram.Title is { Length: > 0 } title)
        {
            Font titleFont = ctx.Fonts.UiFont(Ctx.Theme.Type.BaseSize * Ctx.Theme.Scale, FontStyle.Bold);
            float tw = ctx.Fonts.Measure(title, titleFont);
            ctx.G.DrawString(title, titleFont, ctx.Brush(Ctx.Colors.Text), Left + (Width - tw) / 2f, Top);
        }

        Font headerFont = ctx.Fonts.UiFont(Ctx.Theme.Type.BaseSize * 0.86f * Ctx.Theme.Scale, FontStyle.Bold);
        Font attrFont = ctx.Fonts.MonoFont(Ctx.Theme.Type.BaseSize * 0.78f * Ctx.Theme.Scale);
        float attrLine = ctx.Fonts.Metrics(attrFont).LineSpacing + Ctx.Px(3f);

        foreach (ErEntity entity in Diagram.Entities)
        {
            if (!_boxes.TryGetValue(entity.Name, out RectangleF box))
            {
                continue;
            }

            ctx.FillRound(box, Ctx.Px(8f), Ctx.Colors.Surface);
            ctx.StrokeRound(box, Ctx.Px(8f), Ctx.Colors.BorderStrong, MathF.Max(1f, scale));
            var headerRect = new RectangleF(box.Left, box.Top, box.Width, Ctx.Px(26f));
            ctx.FillRound(headerRect, Ctx.Px(8f), Ctx.Colors.AccentSoft);
            ctx.G.DrawString(entity.Name, headerFont, ctx.Brush(Ctx.Colors.Text), box.Left + Ctx.Px(10f), box.Top + Ctx.Px(4f));

            float y = box.Top + Ctx.Px(28f);
            foreach (ErAttribute attr in entity.Attributes)
            {
                string text = (attr.Key.Length > 0 ? attr.Key + " " : string.Empty) + attr.Name + " : " + attr.Type;
                ctx.G.DrawString(text, attrFont, ctx.Brush(attr.Key.Length > 0 ? Ctx.Colors.Accent : Ctx.Colors.TextMuted), box.Left + Ctx.Px(10f), y);
                y += attrLine;
            }
        }

        Font labelFont = ctx.Fonts.UiFont(Ctx.Theme.Type.BaseSize * 0.78f * Ctx.Theme.Scale);
        foreach (ErRelation relation in Diagram.Relations)
        {
            if (!_boxes.TryGetValue(relation.From, out RectangleF from) || !_boxes.TryGetValue(relation.To, out RectangleF to))
            {
                continue;
            }

            PointF a = BorderPoint(from, Center(to));
            PointF b = BorderPoint(to, Center(from));
            ctx.G.DrawLine(ctx.Pen(Ctx.Colors.BorderStrong, MathF.Max(1.2f, scale * 1.4f)), a, b);

            if (relation.Label.Length > 0)
            {
                float mx = (a.X + b.X) / 2f;
                float my = (a.Y + b.Y) / 2f;
                float lw = ctx.Fonts.Measure(relation.Label, labelFont);
                var pill = new RectangleF(mx - lw / 2f - Ctx.Px(5f), my - Ctx.Px(9f), lw + Ctx.Px(10f), Ctx.Px(18f));
                ctx.FillRound(pill, Ctx.Px(4f), Ctx.Colors.Surface);
                ctx.G.DrawString(relation.Label, labelFont, ctx.Brush(Ctx.Colors.TextMuted), pill.Left + Ctx.Px(5f), pill.Top + Ctx.Px(1f));
            }

            ctx.G.DrawString(relation.FromCardinality, labelFont, ctx.Brush(Ctx.Colors.Accent), a.X + 4f, a.Y + 2f);
            ctx.G.DrawString(relation.ToCardinality, labelFont, ctx.Brush(Ctx.Colors.Accent), b.X - 26f, b.Y + 2f);
        }
    }

    private static PointF Center(RectangleF rect) => new(rect.Left + rect.Width / 2f, rect.Top + rect.Height / 2f);

    private static PointF BorderPoint(RectangleF rect, PointF toward)
    {
        PointF center = Center(rect);
        float dx = toward.X - center.X;
        float dy = toward.Y - center.Y;
        if (MathF.Abs(dx) < 0.01f && MathF.Abs(dy) < 0.01f)
        {
            return center;
        }

        float sx = dx == 0f ? float.MaxValue : (rect.Width / 2f) / MathF.Abs(dx);
        float sy = dy == 0f ? float.MaxValue : (rect.Height / 2f) / MathF.Abs(dy);
        float t = MathF.Min(sx, sy);
        return new PointF(center.X + dx * t, center.Y + dy * t);
    }
}

/// <summary>gitGraph: lanes per branch with commits, merges and tags.</summary>
public sealed class GitGraphVisual : BlockLayout
{
    private readonly List<PointF> _points = [];
    private float _header;
    private float _laneHeight;
    private float _leftPad;

    public required LayoutContext Ctx { get; init; }

    public required GitGraphDiagram Diagram { get; init; }

    public static GitGraphVisual Create(LayoutContext ctx, MermaidBlock source, GitGraphDiagram diagram, float left, float top, float width)
    {
        var visual = new GitGraphVisual { Source = source, Ctx = ctx, Diagram = diagram };
        visual.Build(left, top, width);
        return visual;
    }

    private void Build(float left, float top, float width)
    {
        Font titleFont = Ctx.Fonts.UiFont(Ctx.Theme.Type.BaseSize * Ctx.Theme.Scale, FontStyle.Bold);
        float titleHeight = Diagram.Title is { Length: > 0 } ? Ctx.Fonts.Metrics(titleFont).LineSpacing + Ctx.Px(8f) : 0f;
        _laneHeight = Ctx.Px(38f);
        _header = titleHeight + Ctx.Px(22f);
        _leftPad = Ctx.Px(86f);
        int lanes = Math.Max(1, Diagram.Branches.Count);
        int commits = Math.Max(1, Diagram.Commits.Count);
        float step = MathF.Max(Ctx.Px(46f), MathF.Min(Ctx.Px(92f), (width - _leftPad - Ctx.Px(24f)) / commits));
        float startX = left + _leftPad + step * 0.5f;

        foreach (GitCommit commit in Diagram.Commits)
        {
            float x = startX + commit.Order * step;
            float y = top + _header + commit.Lane * _laneHeight + _laneHeight / 2f;
            _points.Add(new PointF(x, y));
        }

        Top = top;
        Left = left;
        Width = width;
        Height = _header + lanes * _laneHeight + Ctx.Px(30f);
    }

    public override void Paint(PaintContext ctx)
    {
        float scale = Ctx.Scale;
        if (Diagram.Title is { Length: > 0 } title)
        {
            Font titleFont = ctx.Fonts.UiFont(Ctx.Theme.Type.BaseSize * Ctx.Theme.Scale, FontStyle.Bold);
            float tw = ctx.Fonts.Measure(title, titleFont);
            ctx.G.DrawString(title, titleFont, ctx.Brush(Ctx.Colors.Text), Left + (Width - tw) / 2f, Top);
        }

        Font laneFont = ctx.Fonts.UiFont(Ctx.Theme.Type.BaseSize * 0.82f * Ctx.Theme.Scale);
        float laneTop = Top + _header;
        for (int i = 0; i < Diagram.Branches.Count; i++)
        {
            float y = laneTop + i * _laneHeight + _laneHeight / 2f;
            ctx.G.DrawLine(ctx.Pen(Ctx.Colors.Border, MathF.Max(1f, scale)), Left + _leftPad, y, Left + Width - Ctx.Px(12f), y);
            ctx.G.DrawString(Diagram.Branches[i], laneFont, ctx.Brush(Ctx.Colors.TextMuted), Left + Ctx.Px(8f), y - ctx.Fonts.Metrics(laneFont).LineSpacing / 2f);
        }

        // lines between commits
        var lastByLane = new Dictionary<int, PointF>();
        foreach (GitCommit commit in Diagram.Commits)
        {
            if (commit.Order < 0 || commit.Order >= _points.Count)
            {
                continue;
            }

            PointF p = _points[commit.Order];
            if (commit.IsMerge && lastByLane.TryGetValue(commit.SourceLane, out PointF source))
            {
                ctx.G.DrawLine(ctx.Pen(Ctx.Colors.Accent, MathF.Max(1.4f, scale * 1.6f)), source, p);
            }

            if (lastByLane.TryGetValue(commit.Lane, out PointF previous))
            {
                ctx.G.DrawLine(ctx.Pen(Ctx.Colors.TextFaint, MathF.Max(1f, scale)), previous, p);
            }

            lastByLane[commit.Lane] = p;
        }

        Font labelFont = ctx.Fonts.UiFont(Ctx.Theme.Type.BaseSize * 0.76f * Ctx.Theme.Scale);
        float radius = Ctx.Px(7f);
        foreach (GitCommit commit in Diagram.Commits)
        {
            if (commit.Order < 0 || commit.Order >= _points.Count)
            {
                continue;
            }

            PointF p = _points[commit.Order];
            ctx.G.FillEllipse(ctx.Brush(Ctx.Colors.Surface), p.X - radius, p.Y - radius, radius * 2f, radius * 2f);
            ctx.G.DrawEllipse(ctx.Pen(commit.IsMerge ? Ctx.Colors.Accent : Ctx.Colors.BorderStrong, MathF.Max(1.4f, scale * 1.6f)), p.X - radius, p.Y - radius, radius * 2f, radius * 2f);

            if (commit.Label.Length > 0)
            {
                float lw = ctx.Fonts.Measure(commit.Label, labelFont);
                ctx.G.DrawString(commit.Label, labelFont, ctx.Brush(Ctx.Colors.Text), p.X - lw / 2f, p.Y + radius + Ctx.Px(2f));
            }

            if (commit.Tag is { Length: > 0 } tag)
            {
                float tw = ctx.Fonts.Measure(tag, labelFont);
                var pill = new RectangleF(p.X - tw / 2f - Ctx.Px(5f), p.Y - radius - Ctx.Px(21f), tw + Ctx.Px(10f), Ctx.Px(17f));
                ctx.FillRound(pill, Ctx.Px(4f), Ctx.Colors.AccentSoft);
                ctx.G.DrawString(tag, labelFont, ctx.Brush(Ctx.Colors.Accent), pill.Left + Ctx.Px(5f), pill.Top + Ctx.Px(1f));
            }
        }
    }
}

/// <summary>mindmap: a left-to-right tree of rounded nodes.</summary>
public sealed class MindmapVisual : BlockLayout
{
    private readonly List<(MindNode Node, RectangleF Box)> _nodes = [];
    private readonly List<(RectangleF Parent, RectangleF Child)> _edges = [];
    private float _rowHeight;

    public required LayoutContext Ctx { get; init; }

    public required MindmapDiagram Diagram { get; init; }

    public static MindmapVisual Create(LayoutContext ctx, MermaidBlock source, MindmapDiagram diagram, float left, float top, float width)
    {
        var visual = new MindmapVisual { Source = source, Ctx = ctx, Diagram = diagram };
        visual.Build(left, top, width);
        return visual;
    }

    private void Build(float left, float top, float width)
    {
        if (Diagram.Root is null)
        {
            Top = top;
            Left = left;
            Width = width;
            Height = 0f;
            return;
        }

        Font font = Ctx.Fonts.UiFont(Ctx.Theme.Type.BaseSize * 0.9f * Ctx.Theme.Scale);
        Font rootFont = Ctx.Fonts.UiFont(Ctx.Theme.Type.BaseSize * Ctx.Theme.Scale, FontStyle.Bold);
        float line = Ctx.Fonts.Metrics(font).LineSpacing;
        _rowHeight = line + Ctx.Px(16f);
        float padX = Ctx.Px(10f);

        var depthWidths = new Dictionary<int, float>();
        void Measure(MindNode node, int depth)
        {
            Font f = depth == 0 ? rootFont : font;
            float w = Ctx.Fonts.Measure(node.Text, f) + padX * 2f;
            depthWidths[depth] = MathF.Max(depthWidths.GetValueOrDefault(depth), MathF.Min(w, width * 0.42f));
            foreach (MindNode child in node.Children)
            {
                Measure(child, depth + 1);
            }
        }

        Measure(Diagram.Root, 0);

        var depthX = new Dictionary<int, float>();
        float x = left;
        for (int depth = 0; depth < 16; depth++)
        {
            if (!depthWidths.TryGetValue(depth, out float w))
            {
                break;
            }

            depthX[depth] = x;
            x += w + Ctx.Px(26f);
        }

        int leafRow = 0;
        float Assign(MindNode node, int depth)
        {
            float centerY;
            if (node.Children.Count == 0)
            {
                centerY = top + leafRow * _rowHeight + _rowHeight / 2f;
                leafRow++;
            }
            else
            {
                float first = 0f;
                float last = 0f;
                for (int i = 0; i < node.Children.Count; i++)
                {
                    float cy = Assign(node.Children[i], depth + 1);
                    if (i == 0)
                    {
                        first = cy;
                    }

                    last = cy;
                }

                centerY = (first + last) / 2f;
            }

            Font f = depth == 0 ? rootFont : font;
            float nodeWidth = MathF.Min(Ctx.Fonts.Measure(node.Text, f) + padX * 2f, width * 0.42f);
            float nodeHeight = (depth == 0 ? Ctx.Fonts.Metrics(rootFont).LineSpacing : line) + Ctx.Px(10f);
            var box = new RectangleF(depthX.GetValueOrDefault(depth, left), centerY - nodeHeight / 2f, nodeWidth, nodeHeight);
            _nodes.Add((node, box));
            return centerY;
        }

        Assign(Diagram.Root, 0);
        for (int i = 0; i < _nodes.Count; i++)
        {
            foreach (MindNode child in _nodes[i].Node.Children)
            {
                (MindNode Node, RectangleF Box) entry = _nodes.FirstOrDefault(n => ReferenceEquals(n.Node, child));
                if (entry.Box != RectangleF.Empty)
                {
                    _edges.Add((_nodes[i].Box, entry.Box));
                }
            }
        }

        Top = top;
        Left = left;
        Width = width;
        Height = MathF.Max(_rowHeight, leafRow * _rowHeight) + Ctx.Px(8f);
    }

    public override void Paint(PaintContext ctx)
    {
        float scale = Ctx.Scale;
        foreach ((RectangleF parent, RectangleF child) in _edges)
        {
            float x1 = parent.Right;
            float y1 = parent.Top + parent.Height / 2f;
            float x2 = child.Left;
            float y2 = child.Top + child.Height / 2f;
            float mid = (x1 + x2) / 2f;
            ctx.G.DrawLines(ctx.Pen(Ctx.Colors.BorderStrong, MathF.Max(1.1f, scale * 1.2f)),
            [
                new PointF(x1, y1), new PointF(mid, y1), new PointF(mid, y2), new PointF(x2, y2),
            ]);
        }

        Font font = ctx.Fonts.UiFont(Ctx.Theme.Type.BaseSize * 0.9f * Ctx.Theme.Scale);
        Font rootFont = ctx.Fonts.UiFont(Ctx.Theme.Type.BaseSize * Ctx.Theme.Scale, FontStyle.Bold);
        foreach ((MindNode node, RectangleF box) in _nodes)
        {
            bool root = ReferenceEquals(node, Diagram.Root);
            ctx.FillRound(box, Ctx.Px(8f), root ? Ctx.Colors.AccentSoft : Ctx.Colors.Surface);
            ctx.StrokeRound(box, Ctx.Px(8f), root ? Ctx.Colors.Accent : Ctx.Colors.BorderStrong, MathF.Max(1f, scale));
            Font f = root ? rootFont : font;
            ctx.G.DrawString(node.Text, f, ctx.Brush(root ? Ctx.Colors.Accent : Ctx.Colors.Text), box.Left + Ctx.Px(10f), box.Top + Ctx.Px(4f));
        }
    }
}

/// <summary>timeline: a vertical rail with period cards and event lines.</summary>
public sealed class TimelineVisual : BlockLayout
{
    private readonly List<(TimelinePeriod Period, float Top, float Height)> _rows = [];
    private float _labelWidth;

    public required LayoutContext Ctx { get; init; }

    public required TimelineDiagram Diagram { get; init; }

    public static TimelineVisual Create(LayoutContext ctx, MermaidBlock source, TimelineDiagram diagram, float left, float top, float width)
    {
        var visual = new TimelineVisual { Source = source, Ctx = ctx, Diagram = diagram };
        visual.Build(left, top, width);
        return visual;
    }

    private void Build(float left, float top, float width)
    {
        Font titleFont = Ctx.Fonts.UiFont(Ctx.Theme.Type.BaseSize * Ctx.Theme.Scale, FontStyle.Bold);
        float titleHeight = Diagram.Title is { Length: > 0 } ? Ctx.Fonts.Metrics(titleFont).LineSpacing + Ctx.Px(8f) : 0f;
        _labelWidth = MathF.Min(Ctx.Px(130f), width * 0.28f);
        Font eventFont = Ctx.Fonts.UiFont(Ctx.Theme.Type.BaseSize * 0.88f * Ctx.Theme.Scale);
        float rowHeight = Ctx.Fonts.Metrics(eventFont).LineSpacing + Ctx.Px(10f);

        float y = top + titleHeight + Ctx.Px(8f);
        foreach (TimelinePeriod period in Diagram.Periods)
        {
            int events = Math.Max(1, period.Events.Count);
            float height = events * rowHeight + Ctx.Px(8f);
            _rows.Add((period, y, height));
            y += height;
        }

        Top = top;
        Left = left;
        Width = width;
        Height = y - top + Ctx.Px(8f);
        _ = rowHeight;
    }

    public override void Paint(PaintContext ctx)
    {
        float scale = Ctx.Scale;
        if (Diagram.Title is { Length: > 0 } title)
        {
            Font titleFont = ctx.Fonts.UiFont(Ctx.Theme.Type.BaseSize * Ctx.Theme.Scale, FontStyle.Bold);
            float tw = ctx.Fonts.Measure(title, titleFont);
            ctx.G.DrawString(title, titleFont, ctx.Brush(Ctx.Colors.Text), Left + (Width - tw) / 2f, Top);
        }

        Font periodFont = ctx.Fonts.UiFont(Ctx.Theme.Type.BaseSize * 0.9f * Ctx.Theme.Scale, FontStyle.Bold);
        Font eventFont = ctx.Fonts.UiFont(Ctx.Theme.Type.BaseSize * 0.88f * Ctx.Theme.Scale);
        float rowHeight = ctx.Fonts.Metrics(eventFont).LineSpacing + Ctx.Px(10f);
        float railX = Left + _labelWidth + Ctx.Px(14f);

        if (_rows.Count > 0)
        {
            ctx.G.DrawLine(ctx.Pen(Ctx.Colors.Accent, MathF.Max(2f, scale * 2.2f)), railX, _rows[0].Top, railX, _rows[^1].Top + _rows[^1].Height - Ctx.Px(8f));
        }

        foreach ((TimelinePeriod period, float rowTop, float height) in _rows)
        {
            float dotY = rowTop + Ctx.Px(10f);
            ctx.G.FillEllipse(ctx.Brush(Ctx.Colors.Accent), railX - Ctx.Px(5f), dotY - Ctx.Px(5f), Ctx.Px(10f), Ctx.Px(10f));
            float pw = ctx.Fonts.Measure(period.Period, periodFont);
            ctx.G.DrawString(period.Period, periodFont, ctx.Brush(Ctx.Colors.Text), railX - Ctx.Px(14f) - pw, rowTop);

            float eventTop = rowTop;
            for (int i = 0; i < period.Events.Count; i++)
            {
                string text = period.Events[i];
                var card = new RectangleF(railX + Ctx.Px(14f), eventTop, Left + Width - (railX + Ctx.Px(14f)), rowHeight);
                ctx.FillRound(card, Ctx.Px(6f), Ctx.Colors.QuoteBg);
                ctx.G.DrawString(text, eventFont, ctx.Brush(Ctx.Colors.Text), card.Left + Ctx.Px(8f), card.Top + Ctx.Px(3f));
                eventTop += rowHeight;
            }

            _ = height;
        }
    }
}

/// <summary>quadrantChart: a 2×2 plane with labelled points.</summary>
public sealed class QuadrantVisual : BlockLayout
{
    private RectangleF _chart;
    private float _titleHeight;

    public required LayoutContext Ctx { get; init; }

    public required QuadrantDiagram Diagram { get; init; }

    public static QuadrantVisual Create(LayoutContext ctx, MermaidBlock source, QuadrantDiagram diagram, float left, float top, float width)
    {
        var visual = new QuadrantVisual { Source = source, Ctx = ctx, Diagram = diagram };
        visual.Build(left, top, width);
        return visual;
    }

    private void Build(float left, float top, float width)
    {
        Font titleFont = Ctx.Fonts.UiFont(Ctx.Theme.Type.BaseSize * Ctx.Theme.Scale, FontStyle.Bold);
        _titleHeight = Diagram.Title is { Length: > 0 } ? Ctx.Fonts.Metrics(titleFont).LineSpacing + Ctx.Px(8f) : 0f;
        float size = MathF.Min(width, Ctx.Px(430f));
        float chartLeft = left + MathF.Max(Ctx.Px(34f), (width - size) / 2f);
        _chart = new RectangleF(chartLeft, top + _titleHeight + Ctx.Px(10f), size, size);

        Top = top;
        Left = left;
        Width = width;
        Height = _titleHeight + Ctx.Px(10f) + size + Ctx.Px(36f);
    }

    public override void Paint(PaintContext ctx)
    {
        float scale = Ctx.Scale;
        if (Diagram.Title is { Length: > 0 } title)
        {
            Font titleFont = ctx.Fonts.UiFont(Ctx.Theme.Type.BaseSize * Ctx.Theme.Scale, FontStyle.Bold);
            float tw = ctx.Fonts.Measure(title, titleFont);
            ctx.G.DrawString(title, titleFont, ctx.Brush(Ctx.Colors.Text), Left + (Width - tw) / 2f, Top);
        }

        float half = _chart.Width / 2f;
        Color[] tints =
        [
            Color.FromArgb(26, ChartPalette.Get(0, Ctx.Theme.IsDark)),
            Color.FromArgb(26, ChartPalette.Get(1, Ctx.Theme.IsDark)),
            Color.FromArgb(26, ChartPalette.Get(2, Ctx.Theme.IsDark)),
            Color.FromArgb(26, ChartPalette.Get(3, Ctx.Theme.IsDark)),
        ];

        // quadrant-1 is top-right, -2 top-left, -3 bottom-left, -4 bottom-right
        ctx.Fill(new RectangleF(_chart.Left + half, _chart.Top, half, half), tints[0]);
        ctx.Fill(new RectangleF(_chart.Left, _chart.Top, half, half), tints[1]);
        ctx.Fill(new RectangleF(_chart.Left, _chart.Top + half, half, half), tints[2]);
        ctx.Fill(new RectangleF(_chart.Left + half, _chart.Top + half, half, half), tints[3]);

        ctx.G.DrawRectangle(ctx.Pen(Ctx.Colors.BorderStrong, MathF.Max(1f, scale)), _chart.X, _chart.Y, _chart.Width, _chart.Height);
        ctx.G.DrawLine(ctx.Pen(Ctx.Colors.BorderStrong, MathF.Max(1f, scale)), _chart.Left + half, _chart.Top, _chart.Left + half, _chart.Bottom);
        ctx.G.DrawLine(ctx.Pen(Ctx.Colors.BorderStrong, MathF.Max(1f, scale)), _chart.Left, _chart.Top + half, _chart.Right, _chart.Top + half);

        Font qFont = ctx.Fonts.UiFont(Ctx.Theme.Type.BaseSize * 0.78f * Ctx.Theme.Scale, FontStyle.Bold);
        (string? Text, RectangleF Rect)[] quadrants =
        [
            (Diagram.Quadrants[0], new RectangleF(_chart.Left + half + 6f, _chart.Top + 6f, half - 12f, 18f)),
            (Diagram.Quadrants[1], new RectangleF(_chart.Left + 6f, _chart.Top + 6f, half - 12f, 18f)),
            (Diagram.Quadrants[2], new RectangleF(_chart.Left + 6f, _chart.Top + half + 6f, half - 12f, 18f)),
            (Diagram.Quadrants[3], new RectangleF(_chart.Left + half + 6f, _chart.Top + half + 6f, half - 12f, 18f)),
        ];

        foreach ((string? text, RectangleF rect) in quadrants)
        {
            if (text is { Length: > 0 })
            {
                ctx.G.DrawString(text, qFont, ctx.Brush(Ctx.Colors.TextMuted), rect.Left, rect.Top);
            }
        }

        Font axisFont = ctx.Fonts.UiFont(Ctx.Theme.Type.BaseSize * 0.76f * Ctx.Theme.Scale);
        if (Diagram.XLow is { Length: > 0 } xl)
        {
            ctx.G.DrawString(xl, axisFont, ctx.Brush(Ctx.Colors.TextFaint), _chart.Left, _chart.Bottom + Ctx.Px(4f));
        }

        if (Diagram.XHigh is { Length: > 0 } xh)
        {
            float w = ctx.Fonts.Measure(xh, axisFont);
            ctx.G.DrawString(xh, axisFont, ctx.Brush(Ctx.Colors.TextFaint), _chart.Right - w, _chart.Bottom + Ctx.Px(4f));
        }

        if (Diagram.YHigh is { Length: > 0 } yh)
        {
            ctx.G.DrawString(yh, axisFont, ctx.Brush(Ctx.Colors.TextFaint), Left + Ctx.Px(2f), _chart.Top);
        }

        if (Diagram.YLow is { Length: > 0 } yl)
        {
            ctx.G.DrawString(yl, axisFont, ctx.Brush(Ctx.Colors.TextFaint), Left + Ctx.Px(2f), _chart.Bottom - Ctx.Px(18f));
        }

        Font pointFont = ctx.Fonts.UiFont(Ctx.Theme.Type.BaseSize * 0.78f * Ctx.Theme.Scale);
        float r = Ctx.Px(4.5f);
        for (int i = 0; i < Diagram.Points.Count; i++)
        {
            QuadrantPoint point = Diagram.Points[i];
            float px = _chart.Left + point.X * _chart.Width;
            float py = _chart.Bottom - point.Y * _chart.Height;
            Color color = ChartPalette.Get(i, Ctx.Theme.IsDark);
            ctx.G.FillEllipse(ctx.Brush(color), px - r, py - r, r * 2f, r * 2f);
            ctx.G.DrawString(point.Label, pointFont, ctx.Brush(Ctx.Colors.Text), px + r + 3f, py - r - 2f);
        }
    }
}

/// <summary>xychart-beta: category bars and/or a line plot.</summary>
public sealed class XyChartVisual : BlockLayout
{
    private RectangleF _plot;
    private float _titleHeight;

    public required LayoutContext Ctx { get; init; }

    public required XyChartDiagram Diagram { get; init; }

    public static XyChartVisual Create(LayoutContext ctx, MermaidBlock source, XyChartDiagram diagram, float left, float top, float width)
    {
        var visual = new XyChartVisual { Source = source, Ctx = ctx, Diagram = diagram };
        visual.Build(left, top, width);
        return visual;
    }

    private void Build(float left, float top, float width)
    {
        Font titleFont = Ctx.Fonts.UiFont(Ctx.Theme.Type.BaseSize * Ctx.Theme.Scale, FontStyle.Bold);
        _titleHeight = Diagram.Title is { Length: > 0 } ? Ctx.Fonts.Metrics(titleFont).LineSpacing + Ctx.Px(8f) : 0f;
        float plotLeft = left + Ctx.Px(56f);
        float plotTop = top + _titleHeight + Ctx.Px(12f);
        float plotWidth = MathF.Max(Ctx.Px(120f), width - Ctx.Px(70f));
        float plotHeight = Ctx.Px(210f);
        _plot = new RectangleF(plotLeft, plotTop, plotWidth, plotHeight);

        Top = top;
        Left = left;
        Width = width;
        Height = _titleHeight + Ctx.Px(12f) + plotHeight + Ctx.Px(48f);
    }

    public override void Paint(PaintContext ctx)
    {
        float scale = Ctx.Scale;
        if (Diagram.Title is { Length: > 0 } title)
        {
            Font titleFont = ctx.Fonts.UiFont(Ctx.Theme.Type.BaseSize * Ctx.Theme.Scale, FontStyle.Bold);
            float tw = ctx.Fonts.Measure(title, titleFont);
            ctx.G.DrawString(title, titleFont, ctx.Brush(Ctx.Colors.Text), Left + (Width - tw) / 2f, Top);
        }

        float min = Diagram.Min;
        float max = Diagram.Max;
        float range = MathF.Max(0.0001f, max - min);
        Font axisFont = ctx.Fonts.UiFont(Ctx.Theme.Type.BaseSize * 0.74f * Ctx.Theme.Scale);

        // grid + y labels
        for (int i = 0; i <= 4; i++)
        {
            float value = min + range * i / 4f;
            float y = _plot.Bottom - _plot.Height * i / 4f;
            ctx.G.DrawLine(ctx.Pen(Ctx.Colors.Border, MathF.Max(1f, scale * 0.8f)), _plot.Left, y, _plot.Right, y);
            string label = value.ToString("0.##", CultureInfo.InvariantCulture);
            float lw = ctx.Fonts.Measure(label, axisFont);
            ctx.G.DrawString(label, axisFont, ctx.Brush(Ctx.Colors.TextFaint), _plot.Left - lw - Ctx.Px(6f), y - Ctx.Px(8f));
        }

        ctx.G.DrawLine(ctx.Pen(Ctx.Colors.BorderStrong, MathF.Max(1f, scale)), _plot.Left, _plot.Top, _plot.Left, _plot.Bottom);
        ctx.G.DrawLine(ctx.Pen(Ctx.Colors.BorderStrong, MathF.Max(1f, scale)), _plot.Left, _plot.Bottom, _plot.Right, _plot.Bottom);

        int categories = Math.Max(1, Diagram.Categories.Count);
        float slot = _plot.Width / categories;

        for (int i = 0; i < categories; i++)
        {
            string category = i < Diagram.Categories.Count ? Diagram.Categories[i] : string.Empty;
            float cw = ctx.Fonts.Measure(category, axisFont);
            float cx = _plot.Left + slot * (i + 0.5f);
            ctx.G.DrawString(category, axisFont, ctx.Brush(Ctx.Colors.TextMuted), cx - cw / 2f, _plot.Bottom + Ctx.Px(6f));
        }

        if (Diagram.Bars.Count > 0)
        {
            float barWidth = MathF.Max(Ctx.Px(4f), slot * 0.56f);
            for (int i = 0; i < Diagram.Bars.Count && i < categories; i++)
            {
                float value = Math.Clamp(Diagram.Bars[i], min, max);
                float h = _plot.Height * (value - min) / range;
                float x = _plot.Left + slot * (i + 0.5f) - barWidth / 2f;
                Color color = ChartPalette.Get(0, Ctx.Theme.IsDark);
                ctx.FillRound(new RectangleF(x, _plot.Bottom - h, barWidth, MathF.Max(1f, h)), Ctx.Px(3f), color);
            }
        }

        if (Diagram.Lines.Count > 0)
        {
            var points = new List<PointF>();
            for (int i = 0; i < Diagram.Lines.Count && i < categories; i++)
            {
                float value = Math.Clamp(Diagram.Lines[i], min, max);
                float x = _plot.Left + slot * (i + 0.5f);
                float y = _plot.Bottom - _plot.Height * (value - min) / range;
                points.Add(new PointF(x, y));
            }

            if (points.Count >= 2)
            {
                Color lineColor = ChartPalette.Get(1, Ctx.Theme.IsDark);
                ctx.G.DrawLines(ctx.Pen(lineColor, MathF.Max(1.8f, scale * 2f)), points.ToArray());
            }

            foreach (PointF p in points)
            {
                float r = Ctx.Px(3.5f);
                ctx.G.FillEllipse(ctx.Brush(ChartPalette.Get(1, Ctx.Theme.IsDark)), p.X - r, p.Y - r, r * 2f, r * 2f);
            }
        }

        if (Diagram.YLabel is { Length: > 0 } yLabel)
        {
            ctx.G.DrawString(yLabel, axisFont, ctx.Brush(Ctx.Colors.TextFaint), _plot.Left - Ctx.Px(46f), _plot.Top - Ctx.Px(16f));
        }
    }
}

/// <summary>block-beta: labelled blocks arranged in a grid.</summary>
public sealed class BlockGridVisual : BlockLayout
{
    private readonly List<(BlockItem Item, RectangleF Rect)> _cells = [];

    public required LayoutContext Ctx { get; init; }

    public required BlockDiagram Diagram { get; init; }

    public static BlockGridVisual Create(LayoutContext ctx, MermaidBlock source, BlockDiagram diagram, float left, float top, float width)
    {
        var visual = new BlockGridVisual { Source = source, Ctx = ctx, Diagram = diagram };
        visual.Build(left, top, width);
        return visual;
    }

    private void Build(float left, float top, float width)
    {
        int columns = Math.Max(1, Diagram.Columns);
        float gap = Ctx.Px(10f);
        float cellWidth = (width - gap * (columns - 1)) / columns;
        float boxHeight = Ctx.Px(46f);
        float x = left;
        float y = top;
        int column = 0;

        foreach (BlockItem item in Diagram.Blocks)
        {
            int span = Math.Clamp(item.Span, 1, columns);
            if (column + span > columns)
            {
                column = 0;
                x = left;
                y += boxHeight + gap;
            }

            float w = span * cellWidth + (span - 1) * gap;
            _cells.Add((item, new RectangleF(x, y, w, boxHeight)));
            x += w + gap;
            column += span;
        }

        Top = top;
        Left = left;
        Width = width;
        Height = y - top + boxHeight;
    }

    public override void Paint(PaintContext ctx)
    {
        Font font = ctx.Fonts.UiFont(Ctx.Theme.Type.BaseSize * 0.88f * Ctx.Theme.Scale);
        foreach ((BlockItem item, RectangleF rect) in _cells)
        {
            ctx.FillRound(rect, Ctx.Px(8f), Ctx.Colors.QuoteBg);
            ctx.StrokeRound(rect, Ctx.Px(8f), Ctx.Colors.BorderStrong, MathF.Max(1f, Ctx.Scale));
            string text = item.Label;
            float tw = ctx.Fonts.Measure(text, font);
            if (tw > rect.Width - Ctx.Px(12f))
            {
                text = text.Length > 1 ? text[..Math.Max(1, (int)(text.Length * (rect.Width - Ctx.Px(12f)) / tw))] + "…" : text;
                tw = ctx.Fonts.Measure(text, font);
            }

            ctx.G.DrawString(text, font, ctx.Brush(Ctx.Colors.Text), rect.Left + (rect.Width - tw) / 2f, rect.Top + (rect.Height - ctx.Fonts.Metrics(font).LineSpacing) / 2f);
        }
    }
}
