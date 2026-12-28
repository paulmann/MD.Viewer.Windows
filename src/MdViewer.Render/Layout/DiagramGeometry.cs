using System.Drawing;

namespace MdViewer.Render.Layout;

/// <summary>W10: geometry helpers shared by the diagram visuals (was duplicated per painter).</summary>
internal static class DiagramGeometry
{
    public static PointF Center(RectangleF box) =>
        new(box.Left + (box.Width / 2f), box.Top + (box.Height / 2f));

    public static PointF BorderPoint(RectangleF rect, PointF toward)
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
        return new PointF(center.X + (dx * t), center.Y + (dy * t));
    }
}
