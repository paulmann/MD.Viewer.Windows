using System.Drawing;
using System.Runtime.InteropServices;

namespace MdViewer.App;

/// <summary>Native window polish: dark title bar, rounded corners, taskbar name.</summary>
internal static partial class WindowChrome
{
    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwaBorderColor = 34;
    private const int DwmwaCaptionColor = 35;
    private const int DwmwaTextColor = 36;

    private const int DwmwcpRound = 2;

    private const int WmSetRedraw = 0x000B;

    public static void Apply(nint handle, bool dark, Color caption, Color text)
    {
        if (handle == nint.Zero)
        {
            return;
        }

        try
        {
            int darkMode = dark ? 1 : 0;
            _ = DwmSetWindowAttribute(handle, DwmwaUseImmersiveDarkMode, ref darkMode, sizeof(int));

            int corners = DwmwcpRound;
            _ = DwmSetWindowAttribute(handle, DwmwaWindowCornerPreference, ref corners, sizeof(int));

            int border = ToColorRef(caption);
            _ = DwmSetWindowAttribute(handle, DwmwaBorderColor, ref border, sizeof(int));

            int captionColor = ToColorRef(caption);
            _ = DwmSetWindowAttribute(handle, DwmwaCaptionColor, ref captionColor, sizeof(int));

            int textColor = ToColorRef(text);
            _ = DwmSetWindowAttribute(handle, DwmwaTextColor, ref textColor, sizeof(int));
        }
        catch (DllNotFoundException)
        {
            // Windows 10 pre-1809: no dark title bar support, carry on
        }
        catch (EntryPointNotFoundException)
        {
            // older dwmapi: ignore
        }
    }

    public static void SuspendRedraw(nint handle)
    {
        if (handle != nint.Zero)
        {
            SendMessageW(handle, WmSetRedraw, nint.Zero, nint.Zero);
        }
    }

    public static void ResumeRedraw(nint handle)
    {
        if (handle != nint.Zero)
        {
            SendMessageW(handle, WmSetRedraw, new nint(1), nint.Zero);
            InvalidateRect(handle, nint.Zero, true);
        }
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint hwnd, int attribute, ref int value, int size);

    private static int ToColorRef(Color color) => color.R | (color.G << 8) | (color.B << 16);

    [DllImport("user32.dll")]
    private static extern nint SendMessageW(nint hWnd, int msg, nint wParam, nint lParam);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool InvalidateRect(nint hWnd, nint rect, [MarshalAs(UnmanagedType.Bool)] bool erase);
}
