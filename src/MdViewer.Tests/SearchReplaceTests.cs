using System.Drawing;
using MdViewer.App;
using MdViewer.Render.Text;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

/// <summary>Search modes, find-next and replace in the editor and matcher.</summary>
public static class SearchReplaceTests
{
    public static void Run()
    {
        Harness.Suite("search & replace");

        Harness.Test("literal search is case-insensitive by default and respects options", () =>
        {
            const string text = "Alpha alpha ALPHA alphabet";
            Harness.Equal(4, SearchMatcher.FindAll(text, "alpha").Count, "all four");
            Harness.Equal(2, SearchMatcher.FindAll(text, "alpha", new SearchOptions(CaseSensitive: true)).Count, "case-sensitive includes the prefix");
            Harness.Equal(3, SearchMatcher.FindAll(text, "alpha", new SearchOptions(WholeWord: true)).Count, "whole word excludes alphabet");
            Harness.Equal(1, SearchMatcher.FindAll(text, "alpha", new SearchOptions(CaseSensitive: true, WholeWord: true)).Count, "both");
        });

        Harness.Test("regex search supports boundaries and survives bad patterns", () =>
        {
            const string text = "cat catalog cats";
            Harness.Equal(1, SearchMatcher.FindAll(text, @"cat\b", new SearchOptions(Regex: true)).Count, "regex word boundary");
            Harness.Equal(0, SearchMatcher.FindAll(text, "(", new SearchOptions(Regex: true)).Count, "invalid regex is empty");
            Harness.False(SearchMatcher.IsValidRegex("("), "invalid regex reported");
            Harness.True(SearchMatcher.Matches("abc123", @"[a-z]+\d+", new SearchOptions(Regex: true)), "full match");
            Harness.False(SearchMatcher.Matches("abc123!", @"[a-z]+\d+", new SearchOptions(Regex: true)), "partial match rejected");
        });

        Harness.Test("find next walks matches forward and wraps", () =>
        {
            using MarkdownEditor editor = MakeEditor("one two one");
            editor.GoToOffset(0);
            Harness.True(editor.FindNext("one"), "first");
            Harness.Equal("one", editor.SelectedText, "first match");
            Harness.True(editor.FindNext("one"), "second");
            Harness.Equal(8, editor.CaretIndex - 3, "second match start");
            Harness.True(editor.FindNext("one"), "wrapped");
            Harness.Equal("one", editor.SelectedText, "back to first");
        });

        Harness.Test("replace selection and replace all use the chosen options", () =>
        {
            using MarkdownEditor editor = MakeEditor("Cat cat CAT");
            editor.GoToOffset(0);
            editor.FindNext("cat", new SearchOptions(CaseSensitive: true));
            Harness.True(editor.SelectionMatches("cat"), "selection matches");
            editor.ReplaceSelection("dog");
            Harness.Equal("Cat dog CAT", editor.Text, "one replaced");

            int count = editor.ReplaceAll("cat", "fox", new SearchOptions(CaseSensitive: false));
            Harness.Equal(2, count, "two remaining");
            Harness.Equal("fox dog fox", editor.Text, "all replaced");
            Harness.Equal(3, editor.HitCount + 3, "editor remains consistent");
        });

        Harness.Test("rendered search finds text split by formatting", () =>
        {
            var renderer = new MdViewer.Render.MarkdownRenderer(ThemeCatalog.Light, 1f);
            renderer.SetDocument(new MdViewer.Core.Markdown.MarkdownParser().Parse("Hello **bold** world\n"));
            var view = new DocumentView { Renderer = renderer, Size = new Size(1000, 700) };
            view.RebindLayout();
            try
            {
                var map = view.SelectionMap!;
                Harness.Contains(map.Text, "Hello bold world", "flattened text");
                var matches = SearchMatcher.FindAll(map.Text, "Hello bold", SearchOptions.Default);
                Harness.Equal(1, matches.Count, "match across runs");
                var rects = view.RectanglesForRange(matches[0].Start, matches[0].End);
                Harness.True(rects.Count >= 1, "rectangles produced");
            }
            finally
            {
                view.Dispose();
                renderer.Dispose();
            }
        });
    }


    private static MarkdownEditor MakeEditor(string text)
    {
        var editor = new MarkdownEditor { Size = new Size(700, 400) };
        editor.ApplyTheme(ThemeCatalog.Light, new FontBook(1f));
        editor.Text = text;
        editor.GoToOffset(0);
        return editor;
    }
}
