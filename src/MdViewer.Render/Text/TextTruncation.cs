namespace MdViewer.Render.Text;

/// <summary>Single place for ellipsis truncation so every view measures text the same way.</summary>
public static class TextTruncation
{
    public static string Fit(string? text, Func<string, float> measure, float maxWidth)
    {
        if (string.IsNullOrEmpty(text) || maxWidth <= 0f)
        {
            return string.Empty;
        }

        if (measure(text) <= maxWidth)
        {
            return text;
        }

        string trimmed = text;
        while (trimmed.Length > 1 && measure(trimmed + "…") > maxWidth)
        {
            trimmed = trimmed[..^1];
        }

        return trimmed + "…";
    }
}
