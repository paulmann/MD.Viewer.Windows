using System.Windows.Forms;
using MdViewer.Core.Markdown;
using MdViewer.Core.Text;

namespace MdViewer.App;

/// <summary>W16: command dispatch, find-in-files, completion context and key-binding entry points.</summary>
public sealed partial class MainForm
{    private void UpdateCompletionContext()
    {
        if (_active is null)
        {
            _editor.CompletionContext = CompletionContext.Empty;
            return;
        }

        var anchors = new List<string>();
        if (_active.Document is not null)
        {
            foreach (HeadingInfo heading in _active.Document.Outline)
            {
                anchors.Add(heading.Id);
            }
        }

        var files = new List<string>();
        if (_active.Path is { Length: > 0 } path && !MdViewer.Core.Text.DocumentSource.IsWebUrl(path))
        {
            try
            {
                string? folder = Path.GetDirectoryName(path);
                if (folder is not null)
                {
                    foreach (string file in Directory.EnumerateFiles(folder).Take(200))
                    {
                        files.Add(Path.GetFileName(file));
                    }
                }
            }
            catch
            {
                // completion files are best effort
            }
        }

        _editor.CompletionContext = new CompletionContext { Anchors = anchors, Files = files };
    }

    public bool ExecuteCommand(string commandId)
    {
        switch (commandId)
        {
            case "open":
                OpenFileDialog();
                return true;
            case "save":
                SaveActive(false);
                return true;
            case "find":
                ShowFind();
                return true;
            case "replace":
                ShowReplace();
                return true;
            case "findInFiles":
                ShowFindInFiles();
                return true;
            case "commandPalette":
                ShowCommandPalette();
                return true;
            case "print":
                PrintDocument();
                return true;
            case "reload":
                ReloadActive();
                return true;
            default:
                return false;
        }
    }

    private void ShowKeyBindings()
    {
        using var dialog = new KeyBindingsDialog(_keyMap, _theme);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.ResultMap is null)
        {
            return;
        }

        _keyMap = dialog.ResultMap;
        _settings.KeyBindingsJson = _keyMap.ToJson();
        _settings.Save();
        Toast(L.T("keys.saved"));
    }

    private void ShowFindInFiles()
    {
        string? folder = _active?.Path is { Length: > 0 } path && !MdViewer.Core.Text.DocumentSource.IsWebUrl(path)
            ? Path.GetDirectoryName(path)
            : null;
        using var dialog = new FindInFilesDialog(folder);
        dialog.ShowDialog(this);
    }
}
