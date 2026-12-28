using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using MdViewer.Render.Theming;

namespace MdViewer.App;

/// <summary>Theme-aware renderer for context menus so dark mode stays dark.</summary>
internal sealed class ThemeMenuRenderer : ToolStripProfessionalRenderer
{
    private readonly Theme _theme;

    private ThemeMenuRenderer(Theme theme)
        : base(new ThemeMenuColorTable(theme))
    {
        _theme = theme;
        RoundedEdges = false;
    }

    /// <summary>Applies the current theme to a menu and all of its submenus.</summary>
    public static void Apply(ContextMenuStrip menu, Theme theme)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(theme);

        var renderer = new ThemeMenuRenderer(theme);
        menu.Renderer = renderer;
        menu.BackColor = theme.Colors.Elevated;
        menu.ForeColor = theme.Colors.Text;
        ApplyToItems(menu.Items, renderer, theme);
    }

    private static void ApplyToItems(ToolStripItemCollection items, ThemeMenuRenderer renderer, Theme theme)
    {
        foreach (ToolStripItem item in items)
        {
            item.ForeColor = item.Enabled ? theme.Colors.Text : theme.Colors.TextFaint;
            if (item is ToolStripMenuItem menuItem)
            {
                menuItem.DropDown.BackColor = theme.Colors.Elevated;
                menuItem.DropDown.ForeColor = theme.Colors.Text;
                menuItem.DropDown.Renderer = renderer;
                ApplyToItems(menuItem.DropDownItems, renderer, theme);
            }
        }
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        e.TextColor = e.Item.Enabled ? _theme.Colors.Text : _theme.Colors.TextFaint;
        base.OnRenderItemText(e);
    }

    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        e.ArrowColor = _theme.Colors.TextMuted;
        base.OnRenderArrow(e);
    }

    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        Rectangle area = e.Item.Bounds;
        var box = new Rectangle(area.Left + 5, area.Top + ((area.Height - 14) / 2), 14, 14);
        using (var fill = new SolidBrush(_theme.Colors.AccentSoft))
        using (var border = new Pen(_theme.Colors.Accent, 1.2f))
        {
            e.Graphics.FillRectangle(fill, box);
            e.Graphics.DrawRectangle(border, box);
        }

        using var pen = new Pen(_theme.Colors.Accent, MathF.Max(1.6f, 1.8f))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round,
        };
        e.Graphics.DrawLines(
            pen,
            [
                new Point(box.Left + 3, box.Top + 7),
                new Point(box.Left + 6, box.Top + 10),
                new Point(box.Left + 11, box.Top + 4),
            ]);
    }

    private sealed class ThemeMenuColorTable : ProfessionalColorTable
    {
        private readonly Theme _theme;

        public ThemeMenuColorTable(Theme theme)
        {
            _theme = theme;
        }

        private Color Surface => _theme.Colors.Elevated;

        private Color Hover => _theme.Colors.Hover;

        private Color Selected => _theme.Colors.AccentSoft;

        private Color Border => _theme.Colors.Border;

        private Color BorderStrong => _theme.Colors.BorderStrong;

        public override Color ToolStripDropDownBackground => Surface;

        public override Color MenuBorder => BorderStrong;

        public override Color MenuItemBorder => Selected;

        public override Color MenuItemSelected => Selected;

        public override Color MenuItemSelectedGradientBegin => Selected;

        public override Color MenuItemSelectedGradientEnd => Selected;

        public override Color MenuItemPressedGradientBegin => Hover;

        public override Color MenuItemPressedGradientMiddle => Hover;

        public override Color MenuItemPressedGradientEnd => Hover;

        public override Color MenuStripGradientBegin => _theme.Colors.Surface;

        public override Color MenuStripGradientEnd => _theme.Colors.Surface;

        public override Color ImageMarginGradientBegin => Surface;

        public override Color ImageMarginGradientMiddle => Surface;

        public override Color ImageMarginGradientEnd => Surface;

        public override Color SeparatorDark => Border;

        public override Color SeparatorLight => Border;

        public override Color CheckBackground => Selected;

        public override Color CheckSelectedBackground => Selected;

        public override Color CheckPressedBackground => Selected;

        public override Color ButtonSelectedHighlight => Selected;

        public override Color ButtonSelectedHighlightBorder => BorderStrong;

        public override Color ButtonSelectedGradientBegin => Selected;

        public override Color ButtonSelectedGradientEnd => Selected;

        public override Color ButtonPressedGradientBegin => Hover;

        public override Color ButtonPressedGradientEnd => Hover;

        public override Color GripDark => Border;

        public override Color GripLight => Surface;

        public override Color OverflowButtonGradientBegin => Surface;

        public override Color OverflowButtonGradientMiddle => Surface;

        public override Color OverflowButtonGradientEnd => Surface;

        public override Color ToolStripGradientBegin => Surface;

        public override Color ToolStripGradientMiddle => Surface;

        public override Color ToolStripGradientEnd => Surface;
    }
}
