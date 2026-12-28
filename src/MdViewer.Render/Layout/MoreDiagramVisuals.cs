using System.Drawing;
using System.Globalization;
using MdViewer.Core.Diagrams;
using MdViewer.Core.Markdown;
using MdViewer.Render.Rendering;
using MdViewer.Render.Text;

namespace MdViewer.Render.Layout;

/// <summary>W01: native painters for sankey, radar, treemap, kanban, packet, requirement, architecture, C4 and zenuml.</summary>
public sealed class MoreDiagramVisual : BlockLayout
{
    public required LayoutContext Ctx { get; init; }

    public required MermaidDiagram Diagram { get; init; }

    public static MoreDiagramVisual Create(LayoutContext ctx, MermaidBlock source, MermaidDiagram diagram, float left, float top, float width)
    {
        var visual = new MoreDiagramVisual { Source = source, Ctx = ctx, Diagram = diagram };
        visual.Build(left, top, width);
        return visual;
    }

    public override void Paint(PaintContext ctx)
    {
        switch (Diagram)
        {
            case SankeyDiagram sankey:
                PaintSankey(ctx, sankey);
                break;
            case RadarDiagram radar:
                PaintRadar(ctx, radar);
                break;
            case TreemapDiagram treemap:
                PaintTreemap(ctx, treemap);
                break;
            case KanbanDiagram kanban:
                PaintKanban(ctx, kanban);
                break;
            case PacketDiagram packet:
                PaintPacket(ctx, packet);
                break;
            case RequirementDiagram requirement:
                PaintRequirement(ctx, requirement);
                break;
            case ArchitectureDiagram architecture:
                PaintArchitecture(ctx, architecture);
                break;
            case C4Diagram c4:
                PaintC4(ctx, c4);
                break;
            case ZenUmlDiagram zen:
                PaintZenUml(ctx, zen);
                break;
        }
    }

    private void Build(float left, float top, float width)
    {
        Top = top;
        Left = left;
        Width = width;
        Height = Diagram switch
        {
            SankeyDiagram sankey => Ctx.Px((Math.Max(3, Math.Max(sankey.Nodes.Count, 2)) * 26f) + 20f),
            RadarDiagram => Ctx.Px(250f),
            TreemapDiagram => Ctx.Px(180f),
            KanbanDiagram kanban => Ctx.Px(44f + (Math.Max(1, kanban.Columns.Count == 0 ? 1 : kanban.Columns.Max(c => c.Cards.Count)) * 26f) + 12f),
            PacketDiagram => Ctx.Px(96f),
            RequirementDiagram req => Ctx.Px((Math.Max(1, req.Items.Count) * 42f) + 16f),
            ArchitectureDiagram arch => Ctx.Px((Math.Max(2, (arch.Services.Count + 1) / 2) * 34f) + (Math.Max(2, arch.Edges.Count) * 16f) + 16f),
            C4Diagram c4 => Ctx.Px((Math.Max(1, c4.Nodes.Count) * 42f) + (Math.Max(1, c4.Edges.Count) * 16f) + 16f),
            ZenUmlDiagram zen => Ctx.Px(40f + (Math.Max(1, zen.Steps.Count) * 24f) + 10f),
            _ => Ctx.Px(60f),
        };
    }

    private Font LabelFont(PaintContext ctx, float factor = 0.78f, FontStyle style = FontStyle.Regular) =>
        ctx.Fonts.UiFont(Ctx.Theme.Type.BaseSize * factor * Ctx.Theme.Scale, style);

    private Font TitleFont(PaintContext ctx) =>
        ctx.Fonts.UiFont(Ctx.Theme.Type.BaseSize * Ctx.Theme.Scale, FontStyle.Bold);

    private void PaintTitle(PaintContext ctx, string? title)
    {
        if (title is not { Length: > 0 })
        {
            return;
        }

        Font font = TitleFont(ctx);
        float w = ctx.Fonts.Measure(title, font);
        ctx.G.DrawString(title, font, ctx.Brush(Ctx.Colors.Text), Left + ((Width - w) / 2f), Top);
    }

    private void PaintSankey(PaintContext ctx, SankeyDiagram diagram)
    {
        var sources = new List<string>();
        var targets = new List<string>();
        foreach (SankeyLink link in diagram.Links)
        {
            if (!sources.Contains(link.From))
            {
                sources.Add(link.From);
            }

            if (!targets.Contains(link.To))
            {
                targets.Add(link.To);
            }
        }

        if (sources.Count == 0)
        {
            return;
        }

        float boxWidth = MathF.Min(Ctx.Px(110f), Width * 0.28f);
        float rowHeight = Ctx.Px(26f);
        float top = Top + Ctx.Px(8f);
        var sourceBoxes = new Dictionary<string, RectangleF>(StringComparer.Ordinal);
        var targetBoxes = new Dictionary<string, RectangleF>(StringComparer.Ordinal);
        for (int i = 0; i < sources.Count; i++)
        {
            sourceBoxes[sources[i]] = new RectangleF(Left, top + (i * rowHeight), boxWidth, Ctx.Px(20f));
        }

        for (int i = 0; i < targets.Count; i++)
        {
            targetBoxes[targets[i]] = new RectangleF(Left + Width - boxWidth, top + (i * rowHeight), boxWidth, Ctx.Px(20f));
        }

        double max = diagram.Links.Count > 0 ? Math.Max(1, diagram.Links.Max(l => l.Value)) : 1;
        Font font = LabelFont(ctx, 0.74f);
        foreach (SankeyLink link in diagram.Links)
        {
            if (!sourceBoxes.TryGetValue(link.From, out RectangleF from) || !targetBoxes.TryGetValue(link.To, out RectangleF to))
            {
                continue;
            }

            float thickness = MathF.Max(1.5f, (float)(link.Value / max) * Ctx.Px(10f));
            Color color = ChartPalette.Get(diagram.Links.IndexOf(link), Ctx.Theme.IsDark);
            using var pen = new Pen(Color.FromArgb(150, color), thickness);
            var a = new PointF(from.Right, from.Top + (from.Height / 2f));
            var b = new PointF(to.Left, to.Top + (to.Height / 2f));
            PointF c1 = new(a.X + ((b.X - a.X) * 0.45f), a.Y);
            PointF c2 = new(a.X + ((b.X - a.X) * 0.55f), b.Y);
            ctx.G.DrawBezier(pen, a, c1, c2, b);
        }

        foreach ((string name, RectangleF rect) in sourceBoxes)
        {
            ctx.FillRound(rect, Ctx.Px(4f), Ctx.Colors.AccentSoft);
            ctx.StrokeRound(rect, Ctx.Px(4f), Ctx.Colors.BorderStrong, MathF.Max(1f, Ctx.Scale));
            ctx.G.DrawString(Clip(name, ctx, font, rect.Width - 8f), font, ctx.Brush(Ctx.Colors.Text), rect.Left + 4f, rect.Top + 2f);
        }

        foreach ((string name, RectangleF rect) in targetBoxes)
        {
            ctx.FillRound(rect, Ctx.Px(4f), Ctx.Colors.Surface);
            ctx.StrokeRound(rect, Ctx.Px(4f), Ctx.Colors.BorderStrong, MathF.Max(1f, Ctx.Scale));
            ctx.G.DrawString(Clip(name, ctx, font, rect.Width - 8f), font, ctx.Brush(Ctx.Colors.Text), rect.Left + 4f, rect.Top + 2f);
        }
    }

    private void PaintRadar(PaintContext ctx, RadarDiagram diagram)
    {
        PaintTitle(ctx, diagram.Title);
        int axes = Math.Max(3, diagram.Axes.Count);
        float size = MathF.Min(Width, Height - Ctx.Px(26f));
        var center = new PointF(Left + (Width / 2f), Top + ((Height + Ctx.Px(26f)) / 2f) + Ctx.Px(6f));
        float radius = MathF.Max(Ctx.Px(20f), size * 0.4f);
        Font font = LabelFont(ctx, 0.74f);

        for (int ring = 1; ring <= 3; ring++)
        {
            PointF[] ringPoints = new PointF[axes];
            for (int i = 0; i < axes; i++)
            {
                float angle = (-MathF.PI / 2f) + (i * 2f * MathF.PI / axes);
                float r = radius * ring / 3f;
                ringPoints[i] = new PointF(center.X + (MathF.Cos(angle) * r), center.Y + (MathF.Sin(angle) * r));
            }

            ctx.G.DrawPolygon(ctx.Pen(Ctx.Colors.Border, MathF.Max(1f, Ctx.Scale)), ringPoints);
        }

        double max = 1;
        foreach (RadarSeries series in diagram.Series)
        {
            if (series.Values.Count > 0)
            {
                max = Math.Max(max, series.Values.Max());
            }
        }

        for (int i = 0; i < axes; i++)
        {
            float angle = (-MathF.PI / 2f) + (i * 2f * MathF.PI / axes);
            PointF end = new(center.X + (MathF.Cos(angle) * radius), center.Y + (MathF.Sin(angle) * radius));
            ctx.G.DrawLine(ctx.Pen(Ctx.Colors.Border, MathF.Max(1f, Ctx.Scale)), center, end);
            string label = i < diagram.Axes.Count ? diagram.Axes[i] : (i + 1).ToString(CultureInfo.InvariantCulture);
            ctx.G.DrawString(label, font, ctx.Brush(Ctx.Colors.TextMuted), end.X + 3f, end.Y - 8f);
        }

        for (int s = 0; s < diagram.Series.Count; s++)
        {
            RadarSeries series = diagram.Series[s];
            if (series.Values.Count == 0)
            {
                continue;
            }

            PointF[] points = new PointF[axes];
            for (int i = 0; i < axes; i++)
            {
                float angle = (-MathF.PI / 2f) + (i * 2f * MathF.PI / axes);
                double value = series.Values[i % series.Values.Count];
                float r = radius * (float)(Math.Clamp(value, 0, max) / max);
                points[i] = new PointF(center.X + (MathF.Cos(angle) * r), center.Y + (MathF.Sin(angle) * r));
            }

            Color color = ChartPalette.Get(s, Ctx.Theme.IsDark);
            using var fill = new SolidBrush(Color.FromArgb(40, color));
            ctx.G.FillPolygon(fill, points);
            ctx.G.DrawPolygon(new Pen(color, MathF.Max(1.2f, Ctx.Scale)), points);
        }
    }

    private void PaintTreemap(PaintContext ctx, TreemapDiagram diagram)
    {
        if (diagram.Items.Count == 0)
        {
            return;
        }

        double total = diagram.Items.Sum(item => Math.Max(0.01, item.Value));
        float x = Left;
        Font font = LabelFont(ctx, 0.74f);
        float pad = Ctx.Px(4f);
        for (int i = 0; i < diagram.Items.Count; i++)
        {
            TreemapItem item = diagram.Items[i];
            float w = MathF.Max(Ctx.Px(24f), Width * (float)(Math.Max(0.01, item.Value) / total));
            if (x + w > Left + Width)
            {
                w = MathF.Max(4f, Left + Width - x);
            }

            var rect = new RectangleF(x + (pad / 2f), Top + (pad / 2f), MathF.Max(2f, w - pad), Height - pad);
            Color color = ChartPalette.Get(i, Ctx.Theme.IsDark);
            ctx.FillRound(rect, Ctx.Px(4f), Color.FromArgb(60, color));
            ctx.StrokeRound(rect, Ctx.Px(4f), color, MathF.Max(1f, Ctx.Scale));
            ctx.G.DrawString(Clip(item.Label, ctx, font, rect.Width - 6f), font, ctx.Brush(Ctx.Colors.Text), rect.Left + 3f, rect.Top + 4f);
            x += w;
        }
    }

    private void PaintKanban(PaintContext ctx, KanbanDiagram diagram)
    {
        if (diagram.Columns.Count == 0)
        {
            return;
        }

        float gap = Ctx.Px(8f);
        float columnWidth = (Width - (gap * (diagram.Columns.Count - 1))) / diagram.Columns.Count;
        Font header = LabelFont(ctx, 0.8f, FontStyle.Bold);
        Font cardFont = LabelFont(ctx, 0.74f);
        float cardHeight = Ctx.Px(22f);
        for (int c = 0; c < diagram.Columns.Count; c++)
        {
            KanbanColumn column = diagram.Columns[c];
            float x = Left + (c * (columnWidth + gap));
            var body = new RectangleF(x, Top, columnWidth, Height);
            ctx.FillRound(body, Ctx.Px(6f), Ctx.Colors.Surface);
            ctx.StrokeRound(body, Ctx.Px(6f), Ctx.Colors.Border, MathF.Max(1f, Ctx.Scale));
            var headerRect = new RectangleF(x, Top, columnWidth, Ctx.Px(26f));
            ctx.FillRound(headerRect, Ctx.Px(6f), Ctx.Colors.AccentSoft);
            ctx.G.DrawString(Clip(column.Title, ctx, header, columnWidth - 8f), header, ctx.Brush(Ctx.Colors.Text), x + 4f, Top + 4f);
            float y = Top + Ctx.Px(32f);
            for (int i = 0; i < column.Cards.Count; i++)
            {
                var card = new RectangleF(x + Ctx.Px(4f), y, columnWidth - Ctx.Px(8f), cardHeight);
                Color color = ChartPalette.Get(i, Ctx.Theme.IsDark);
                ctx.FillRound(card, Ctx.Px(4f), Color.FromArgb(40, color));
                ctx.G.DrawString(Clip(column.Cards[i], ctx, cardFont, card.Width - 6f), cardFont, ctx.Brush(Ctx.Colors.Text), card.Left + 3f, card.Top + 2f);
                y += cardHeight + Ctx.Px(4f);
            }
        }
    }

    private void PaintPacket(PaintContext ctx, PacketDiagram diagram)
    {
        PaintTitle(ctx, diagram.Title);
        if (diagram.Fields.Count == 0)
        {
            return;
        }

        int totalBits = Math.Max(1, diagram.Fields.Max(f => f.End + 1));
        float y = Top + Ctx.Px(26f);
        float height = Ctx.Px(42f);
        Font font = LabelFont(ctx, 0.72f);
        float x = Left;
        for (int i = 0; i < diagram.Fields.Count; i++)
        {
            PacketField field = diagram.Fields[i];
            float w = MathF.Max(Ctx.Px(20f), Width * field.Bits / totalBits);
            if (x + w > Left + Width)
            {
                w = MathF.Max(4f, Left + Width - x);
            }

            var rect = new RectangleF(x, y, w, height);
            Color color = ChartPalette.Get(i, Ctx.Theme.IsDark);
            ctx.FillRound(rect, Ctx.Px(3f), Color.FromArgb(36, color));
            ctx.StrokeRound(rect, Ctx.Px(3f), color, MathF.Max(1f, Ctx.Scale));
            ctx.G.DrawString(Clip(field.Label, ctx, font, w - 6f), font, ctx.Brush(Ctx.Colors.Text), x + 3f, y + 4f);
            string range = field.Start == field.End ? field.Start.ToString(CultureInfo.InvariantCulture) : $"{field.Start}-{field.End}";
            ctx.G.DrawString(range, font, ctx.Brush(Ctx.Colors.TextFaint), x + 3f, y + 24f);
            x += w;
        }
    }

    private void PaintRequirement(PaintContext ctx, RequirementDiagram diagram)
    {
        Font title = LabelFont(ctx, 0.8f, FontStyle.Bold);
        Font detail = LabelFont(ctx, 0.72f);
        float y = Top;
        foreach (RequirementItem item in diagram.Items)
        {
            var rect = new RectangleF(Left, y + Ctx.Px(2f), Width, Ctx.Px(36f));
            ctx.FillRound(rect, Ctx.Px(5f), Ctx.Colors.Surface);
            ctx.StrokeRound(rect, Ctx.Px(5f), Ctx.Colors.BorderStrong, MathF.Max(1f, Ctx.Scale));
            string head = $"{item.Kind}: {item.Name}" + (item.Id.Length > 0 ? $" [{item.Id}]" : string.Empty);
            ctx.G.DrawString(Clip(head, ctx, title, Width - 12f), title, ctx.Brush(Ctx.Colors.Text), rect.Left + 6f, rect.Top + 3f);
            string line = item.Text + (item.Risk.Length > 0 ? $"  risk: {item.Risk}" : string.Empty) + (item.VerifyMethod.Length > 0 ? $"  verify: {item.VerifyMethod}" : string.Empty);
            if (line.Length > 0)
            {
                ctx.G.DrawString(Clip(line, ctx, detail, Width - 12f), detail, ctx.Brush(Ctx.Colors.TextMuted), rect.Left + 6f, rect.Top + 19f);
            }

            y += Ctx.Px(42f);
        }
    }

    private void PaintArchitecture(PaintContext ctx, ArchitectureDiagram diagram)
    {
        PaintTitle(ctx, null);
        int columns = Math.Clamp((int)(Width / MathF.Max(1f, Ctx.Px(180f))), 1, 2);
        float gap = Ctx.Px(10f);
        float boxWidth = (Width - (gap * (columns - 1))) / columns;
        float boxHeight = Ctx.Px(24f);
        Font font = LabelFont(ctx, 0.76f);
        var boxes = new Dictionary<string, RectangleF>(StringComparer.Ordinal);
        for (int i = 0; i < diagram.Services.Count; i++)
        {
            int col = i % columns;
            int row = i / columns;
            var rect = new RectangleF(Left + (col * (boxWidth + gap)), Top + (row * (boxHeight + Ctx.Px(16f))), boxWidth, boxHeight);
            boxes[diagram.Services[i].Id] = rect;
            ctx.FillRound(rect, Ctx.Px(4f), Ctx.Colors.AccentSoft);
            ctx.StrokeRound(rect, Ctx.Px(4f), Ctx.Colors.BorderStrong, MathF.Max(1f, Ctx.Scale));
            ctx.G.DrawString(Clip(diagram.Services[i].Label, ctx, font, boxWidth - 8f), font, ctx.Brush(Ctx.Colors.Text), rect.Left + 4f, rect.Top + 4f);
        }

        float baseY = Top + (Math.Max(1, (diagram.Services.Count + columns - 1) / columns) * (boxHeight + Ctx.Px(16f)));
        foreach (ArchEdge edge in diagram.Edges)
        {
            if (!boxes.TryGetValue(edge.From, out RectangleF from) || !boxes.TryGetValue(edge.To, out RectangleF to))
            {
                continue;
            }

            PointF a = new(from.Left + (from.Width / 2f), from.Bottom);
            PointF b = new(to.Left + (to.Width / 2f), to.Bottom);
            ctx.G.DrawLine(ctx.Pen(Ctx.Colors.BorderStrong, MathF.Max(1f, Ctx.Scale)), a, b);
            string label = $"{edge.From} → {edge.To}";
            ctx.G.DrawString(label, font, ctx.Brush(Ctx.Colors.TextMuted), Left + Ctx.Px(4f), baseY);
            baseY += Ctx.Px(16f);
        }
    }

    private void PaintC4(PaintContext ctx, C4Diagram diagram)
    {
        PaintTitle(ctx, diagram.Title);
        Font title = LabelFont(ctx, 0.78f, FontStyle.Bold);
        Font detail = LabelFont(ctx, 0.72f);
        float y = Top + (diagram.Title is { Length: > 0 } ? Ctx.Px(22f) : 0f);
        foreach (C4Node node in diagram.Nodes)
        {
            var rect = new RectangleF(Left, y, Width, Ctx.Px(36f));
            ctx.FillRound(rect, Ctx.Px(6f), Ctx.Colors.Surface);
            ctx.StrokeRound(rect, Ctx.Px(6f), Ctx.Colors.BorderStrong, MathF.Max(1f, Ctx.Scale));
            ctx.G.DrawString(Clip($"{node.Kind}: {node.Label}", ctx, title, Width - 10f), title, ctx.Brush(Ctx.Colors.Text), rect.Left + 5f, rect.Top + 3f);
            if (node.Description.Length > 0)
            {
                ctx.G.DrawString(Clip(node.Description, ctx, detail, Width - 10f), detail, ctx.Brush(Ctx.Colors.TextMuted), rect.Left + 5f, rect.Top + 19f);
            }

            y += Ctx.Px(42f);
        }

        foreach (C4Edge edge in diagram.Edges)
        {
            string label = edge.Label.Length > 0 ? $"{edge.From} → {edge.To}: {edge.Label}" : $"{edge.From} → {edge.To}";
            ctx.G.DrawString(Clip(label, ctx, detail, Width - 8f), detail, ctx.Brush(Ctx.Colors.Accent), Left + 4f, y);
            y += Ctx.Px(16f);
        }
    }

    private void PaintZenUml(PaintContext ctx, ZenUmlDiagram diagram)
    {
        PaintTitle(ctx, diagram.Title);
        int count = Math.Max(1, diagram.Participants.Count);
        float step = Width / count;
        Font font = LabelFont(ctx, 0.78f);
        float y = Top + (diagram.Title is { Length: > 0 } ? Ctx.Px(22f) : 0f);
        var columns = new Dictionary<string, float>(StringComparer.Ordinal);
        for (int i = 0; i < diagram.Participants.Count; i++)
        {
            float x = Left + (step * i) + (step / 2f);
            columns[diagram.Participants[i]] = x;
            var rect = new RectangleF(x - (step / 2f) + Ctx.Px(4f), y, step - Ctx.Px(8f), Ctx.Px(20f));
            ctx.FillRound(rect, Ctx.Px(4f), Ctx.Colors.AccentSoft);
            ctx.StrokeRound(rect, Ctx.Px(4f), Ctx.Colors.Border, MathF.Max(1f, Ctx.Scale));
            ctx.G.DrawString(Clip(diagram.Participants[i], ctx, font, rect.Width - 4f), font, ctx.Brush(Ctx.Colors.Text), rect.Left + 3f, rect.Top + 2f);
            ctx.G.DrawLine(ctx.Pen(Ctx.Colors.Border, 1f), x, y + Ctx.Px(20f), x, y + Height - Ctx.Px(10f));
        }

        float lineY = y + Ctx.Px(34f);
        foreach (ZenUmlStep item in diagram.Steps)
        {
            if (columns.TryGetValue(item.From, out float fromX) && columns.TryGetValue(item.To, out float toX))
            {
                ctx.G.DrawLine(ctx.Pen(Ctx.Colors.TextMuted, MathF.Max(1f, Ctx.Scale)), fromX, lineY, toX, lineY);
            }

            string label = $"{item.From} → {item.To}: {item.Text}";
            ctx.G.DrawString(Clip(label, ctx, font, Width - 8f), font, ctx.Brush(Ctx.Colors.Text), Left + 4f, lineY - Ctx.Px(16f));
            lineY += Ctx.Px(24f);
        }
    }

    private string Clip(string text, PaintContext ctx, Font font, float maxWidth) =>
        TextTruncation.Fit(text, t => ctx.Fonts.Measure(t, font), maxWidth);
}
