using System.Drawing;
using System.Windows.Forms;

namespace MdViewer.App;

/// <summary>W11: background "find in files" dialog with cancellation and a result list.</summary>
public sealed class FindInFilesDialog : Form
{
    private readonly TextBox _query;
    private readonly TextBox _folder;
    private readonly TextBox _pattern;
    private readonly CheckBox _case;
    private readonly CheckBox _word;
    private readonly CheckBox _regex;
    private readonly Button _search;
    private readonly Button _stop;
    private readonly ListBox _results;
    private readonly Label _status;
    private CancellationTokenSource? _cancellation;

    public FindInFilesDialog(string? initialFolder = null)
    {
        Text = L.T("findInFiles.title");
        FormBorderStyle = FormBorderStyle.SizableToolWindow;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        ClientSize = new Size(720, 460);
        Font = new Font("Segoe UI", 9.5f);
        MinimizeBox = false;

        var queryLabel = new Label { Text = L.T("findInFiles.query"), AutoSize = true, Location = new Point(12, 14) };
        _query = new TextBox { Location = new Point(12, 34), Width = 690, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
        var folderLabel = new Label { Text = L.T("findInFiles.folder"), AutoSize = true, Location = new Point(12, 66) };
        _folder = new TextBox { Location = new Point(12, 86), Width = 690, Text = initialFolder ?? string.Empty, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
        var patternLabel = new Label { Text = L.T("findInFiles.pattern"), AutoSize = true, Location = new Point(12, 118) };
        _pattern = new TextBox { Location = new Point(12, 138), Width = 180, Text = "*.md;*.txt" };
        _case = new CheckBox { Text = L.T("findInFiles.case"), AutoSize = true, Location = new Point(210, 140) };
        _word = new CheckBox { Text = L.T("findInFiles.word"), AutoSize = true, Location = new Point(340, 140) };
        _regex = new CheckBox { Text = L.T("findInFiles.regex"), AutoSize = true, Location = new Point(470, 140) };
        _search = new Button { Text = L.T("findInFiles.search"), Location = new Point(12, 172), Width = 110 };
        _stop = new Button { Text = L.T("findInFiles.stop"), Location = new Point(132, 172), Width = 110, Enabled = false };
        _status = new Label { Text = string.Empty, AutoSize = true, Location = new Point(260, 178) };
        _results = new ListBox { Location = new Point(12, 208), Size = new Size(690, 236), Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right, HorizontalScrollbar = true };

        _search.Click += (_, _) => StartSearch();
        _stop.Click += (_, _) => _cancellation?.Cancel();
        FormClosing += (_, _) => _cancellation?.Cancel();

        Controls.AddRange([queryLabel, _query, folderLabel, _folder, patternLabel, _pattern, _case, _word, _regex, _search, _stop, _status, _results]);
    }

    public FindInFilesResult? LastResult { get; private set; }

    public void SetQuery(string query, string folder, string pattern = "*.md;*.txt")
    {
        _query.Text = query;
        _folder.Text = folder;
        _pattern.Text = pattern;
    }

    public void StartSearch()
    {
        if (_cancellation is not null)
        {
            return;
        }

        var options = new FindInFilesOptions(
            _folder.Text.Trim(),
            _query.Text,
            _case.Checked,
            _word.Checked,
            _regex.Checked,
            _pattern.Text.Trim());
        if (options.Root.Length == 0 || options.Query.Length == 0)
        {
            _status.Text = L.T("findInFiles.none");
            return;
        }

        _cancellation = new CancellationTokenSource();
        CancellationToken token = _cancellation.Token;
        _search.Enabled = false;
        _stop.Enabled = true;
        _results.Items.Clear();
        _status.Text = L.T("findInFiles.working");

        Task.Run(() => FindInFiles.Search(options, token), token).ContinueWith(
            task =>
            {
                if (IsDisposed)
                {
                    return;
                }

                try
                {
                    BeginInvoke(() =>
                    {
                        var result = task.IsFaulted || task.IsCanceled
                            ? new FindInFilesResult { Canceled = task.IsCanceled }
                            : task.Result;
                        ShowResult(result);
                    });
                }
                catch (InvalidOperationException)
                {
                    // the dialog closed while the search was running
                }
            },
            CancellationToken.None);
    }

    private void ShowResult(FindInFilesResult result)
    {
        LastResult = result;
        _cancellation?.Dispose();
        _cancellation = null;
        _search.Enabled = true;
        _stop.Enabled = false;
        foreach (FindInFilesHit hit in result.Hits.Take(2000))
        {
            _results.Items.Add($"{hit.Path}:{hit.Line}:{hit.Column}: {hit.Text}");
        }

        _status.Text = result.Hits.Count == 0
            ? L.T("findInFiles.none")
            : string.Format(L.T("findInFiles.results"), result.Hits.Count, result.FilesScanned) + (result.Truncated ? " *" : string.Empty);
        if (result.Canceled)
        {
            _status.Text += " (" + L.T("findInFiles.canceled") + ")";
        }
    }
}
