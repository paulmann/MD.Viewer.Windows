using System.Drawing;
using System.Windows.Forms;
using MdViewer.Render.Theming;

namespace MdViewer.App;

/// <summary>
/// Flat button painted with the active palette in every state. The stock flat button draws its
/// disabled caption with a dark system colour, which disappears on the dark surface, so the
/// disabled caption is painted here with the theme's muted text instead.
/// </summary>
internal sealed class ThemeButton : Button
{
    private readonly Theme _theme;
    private bool _hover;
    private bool _pressed;

    public ThemeButton(string text, Theme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        _theme = theme;
        Text = text;
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        BackColor = theme.Colors.Elevated;
        ForeColor = theme.Colors.Text;
        UseVisualStyleBackColor = false;
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw,
            true);
    }

    /// <summary>Caption colour for the current enabled state.</summary>
    internal Color CaptionColor => Enabled ? _theme.Colors.Text : _theme.Colors.TextMuted;

    protected override void OnPaint(PaintEventArgs pevent)
    {
        Color back = _theme.Colors.Elevated;
        Color border = Enabled ? _theme.Colors.BorderStrong : _theme.Colors.Border;
        if (Enabled)
        {
            if (_pressed)
            {
                back = _theme.Colors.AccentSoft;
            }
            else if (_hover)
            {
                back = _theme.Colors.Hover;
            }
        }

        using (var fill = new SolidBrush(back))
        {
            pevent.Graphics.FillRectangle(fill, ClientRectangle);
        }

        using (var pen = new Pen(border))
        {
            pevent.Graphics.DrawRectangle(pen, 0, 0, ClientRectangle.Width - 1, ClientRectangle.Height - 1);
        }

        const TextFormatFlags flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
            | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
        TextRenderer.DrawText(pevent.Graphics, Text, Font, ClientRectangle, CaptionColor, flags);

        if (Focused && ShowFocusCues)
        {
            Rectangle focus = Rectangle.Inflate(ClientRectangle, -3, -3);
            ControlPaint.DrawFocusRectangle(pevent.Graphics, focus, CaptionColor, back);
        }
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        _hover = false;
        _pressed = false;
        base.OnEnabledChanged(e);
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        base.OnMouseEnter(e);
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        _pressed = false;
        base.OnMouseLeave(e);
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs mevent)
    {
        if (mevent.Button == MouseButtons.Left)
        {
            _pressed = true;
            Invalidate();
        }

        base.OnMouseDown(mevent);
    }

    protected override void OnMouseUp(MouseEventArgs mevent)
    {
        if (_pressed)
        {
            _pressed = false;
            Invalidate();
        }

        base.OnMouseUp(mevent);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }
}
