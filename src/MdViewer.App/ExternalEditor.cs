using System.Diagnostics;

namespace MdViewer.App;

/// <summary>Start info for "open in external editor": system association or a chosen command.</summary>
public static class ExternalEditor
{
    public static ProcessStartInfo StartInfo(string filePath, string? command)
    {
        if (string.IsNullOrWhiteSpace(command))
        {
            return new ProcessStartInfo(filePath) { UseShellExecute = true };
        }

        var info = new ProcessStartInfo(command.Trim()) { UseShellExecute = false };

        // ArgumentList quotes spaces and embedded quotes for us; never concatenate a command line.
        info.ArgumentList.Add(filePath);
        return info;
    }
}
