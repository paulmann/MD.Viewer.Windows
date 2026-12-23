using MdViewer.Core.Markdown;
using MdViewer.Render.Layout;
using MdViewer.Render.Theming;

namespace MdViewer.Render;

/// <summary>A layout computed on a worker thread together with the renderer that owns its fonts.</summary>
public sealed class BackgroundLayoutResult : IDisposable
{
    public required MarkdownDocument Document { get; init; }

    public required DocumentLayout Layout { get; init; }

    public required MarkdownRenderer Renderer { get; init; }

    public void Dispose() => Renderer.Dispose();
}

/// <summary>
/// Runs a full layout on a background thread with its own font book and image cache,
/// so the UI thread never blocks on a large document. The caller cancels stale jobs
/// and adopts the result through <see cref="MarkdownRenderer.AdoptLayout"/>.
/// </summary>
public static class BackgroundLayout
{
    public static BackgroundLayoutResult Compute(
        MarkdownDocument document,
        Theme theme,
        RenderSettings settings,
        float contentWidth,
        float dpiScale,
        bool allowRemoteImages,
        CancellationToken cancellation = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        cancellation.ThrowIfCancellationRequested();

        var renderer = new MarkdownRenderer(theme, dpiScale) { Settings = settings };
        renderer.Images.AllowRemoteImages = allowRemoteImages;
        renderer.SetDocument(document);
        cancellation.ThrowIfCancellationRequested();
        DocumentLayout? layout = renderer.EnsureLayout(contentWidth);
        cancellation.ThrowIfCancellationRequested();
        if (layout is null)
        {
            renderer.Dispose();
            throw new InvalidOperationException("The document produced no layout.");
        }

        return new BackgroundLayoutResult
        {
            Document = document,
            Layout = layout,
            Renderer = renderer,
        };
    }
}
