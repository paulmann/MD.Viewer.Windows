using System.Windows.Forms;
using MdViewer.Core.Markdown;

namespace MdViewer.App;

/// <summary>Clipboard payloads: CF_HTML plus the plain-HTML UnicodeText companion.</summary>
public static class ClipboardSupport
{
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
        Clipboard.SetDataObject(DocumentHtmlDataObject(fullHtml), copy: true);

    public static void SetFragmentHtml(string fragment) =>
        Clipboard.SetDataObject(FragmentHtmlDataObject(fragment), copy: true);
}
