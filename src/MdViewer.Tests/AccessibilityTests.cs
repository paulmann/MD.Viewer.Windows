using System.Drawing;
using System.Windows.Forms;
using MdViewer.App;
using MdViewer.Core.Markdown;
using MdViewer.Render;
using MdViewer.Render.Layout;
using MdViewer.Render.Text;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

/// <summary>Accessibility objects and keyboard link navigation.</summary>
public static class AccessibilityTests
{
    public static void Run()
    {
        Harness.Suite("accessibility");

        Harness.Test("rendered view exposes a document accessible object with its text", () =>
        {
            var renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
            renderer.SetDocument(new MarkdownParser().Parse("# Title\n\nReadable text.\n"));
            var view = new DocumentView { Renderer = renderer, Size = new Size(900, 600) };
            view.RebindLayout();
            try
            {
                AccessibleObject accessible = view.AccessibilityObject;
                Harness.Equal(AccessibleRole.Document, accessible.Role, "role");
                Harness.Equal("Rendered document", accessible.Name ?? string.Empty, "name");
                Harness.Contains(accessible.Value ?? string.Empty, "Readable text.", "value exposes the text");
                Harness.True((accessible.State & AccessibleStates.ReadOnly) != 0, "read-only state");
            }
            finally
            {
                view.Dispose();
                renderer.Dispose();
            }
        });

        Harness.Test("editor exposes its text through the accessible object", () =>
        {
            var editor = new MarkdownEditor { Size = new Size(500, 300) };
            editor.ApplyTheme(ThemeCatalog.Light, new FontBook(1f));
            editor.Text = "# Draft\n\nBody";
            Harness.Equal(AccessibleRole.Text, editor.AccessibilityObject.Role, "role");
            Harness.Equal(editor.Text, editor.AccessibilityObject.Value ?? string.Empty, "value");
            editor.IsReadOnly = true;
            Harness.True((editor.AccessibilityObject.State & AccessibleStates.ReadOnly) != 0, "read-only state reflected");
            editor.Dispose();
        });

        Harness.Test("Tab focus cycles links and Enter activates the focused one", () =>
        {
            var renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
            renderer.SetDocument(new MarkdownParser().Parse("First [one](https://one.example) then [two](https://two.example).\n"));
            var view = new DocumentView { Renderer = renderer, Size = new Size(900, 600) };
            view.RebindLayout();
            try
            {
                string? activated = null;
                view.LinkActivated += (_, target) => activated = target;

                LinkRegion? first = view.FocusNextLink();
                Harness.True(first is not null, "first link focused");
                Harness.Equal("https://one.example", first!.Target, "first target");
                LinkRegion? second = view.FocusNextLink();
                Harness.Equal("https://two.example", second!.Target, "second target");
                LinkRegion? wrapped = view.FocusNextLink();
                Harness.Equal("https://one.example", wrapped!.Target, "wraps around");

                view.ActivateFocusedLink();
                Harness.Equal("https://one.example", activated ?? string.Empty, "activated");
            }
            finally
            {
                view.Dispose();
                renderer.Dispose();
            }
        });
    }
}
