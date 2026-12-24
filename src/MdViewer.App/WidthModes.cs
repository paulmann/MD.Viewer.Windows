namespace MdViewer.App;

/// <summary>Width-mode normalization shared by settings, CLI and MainForm.</summary>
public static class WidthModes
{
    public static string Normalize(string? mode) => mode switch
    {
        "75" or "three-quarters" => "75",
        "50" or "half" => "50",
        _ => "full",
    };
}
