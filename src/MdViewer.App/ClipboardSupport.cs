using System.Windows.Forms;
using MdViewer.Core.Markdown;

namespace MdViewer.App;

/// <summary>Clipboard payloads: CF_HTML plus the plain-HTML UnicodeText companion.</summary>
public static class ClipboardSupport
{
    // Another process may hold the clipboard open for a moment; retry briefly instead of failing.
    private const int Retries = 8;

    private const int RetryDelayMs = 40;

    public static DataObject DocumentHtmlDataObject(string fullHtml)
    {
        var data = new DataObject();
        data.SetData(DataFormats.Html, CfHtml.FromDocument(fullHtml));
        data.SetData(DataFormats.UnicodeText, fullHtml);
        return data;
    }

    public static DataObject FragmentHtmlDataObject(string fragment)
    {
        var data = new DataObject();
        data.SetData(DataFormats.Html, CfHtml.FromFragment(fragment));
        data.SetData(DataFormats.UnicodeText, fragment);
        return data;
    }

    public static void SetDocumentHtml(string fullHtml) =>
        Clipboard.SetDataObject(DocumentHtmlDataObject(fullHtml), true, Retries, RetryDelayMs);

    /// <summary>Writes plain UnicodeText, retrying while another process holds the clipboard open.</summary>
    public static void SetTextWithRetry(string text) =>
        Clipboard.SetDataObject(text, true, Retries, RetryDelayMs);

    public static void SetFragmentHtml(string fragment) =>
        Clipboard.SetDataObject(FragmentHtmlDataObject(fragment), true, Retries, RetryDelayMs);
}
