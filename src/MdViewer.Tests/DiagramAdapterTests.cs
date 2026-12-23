using MdViewer.Core.Diagrams;
using MdViewer.Core.Markdown;
using MdViewer.Render;
using MdViewer.Render.Layout;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

/// <summary>Graphviz DOT, D2 and PlantUML adapters feeding the native diagram renderer.</summary>
public static class DiagramAdapterTests
{
    public static void Run()
    {
        Harness.Suite("diagram adapters");

        Harness.Test("Graphviz DOT converts to a flowchart with labels", () =>
        {
            const string dot = """
                digraph G {
                    A [label="Start"];
                    B [label="Finish"];
                    A -> B [label="go"];
                    // comment
                }
                """;
            Harness.True(DiagramAdapters.TryConvert("dot", dot, out string mermaid, out string? error), $"converted ({error})");
            Harness.True(MermaidDiagrams.TryParse(mermaid, out MermaidDiagram? model, out string? parseError), $"parsed ({parseError})");
            var flow = (FlowchartDiagram)model!;
            Harness.True(flow.Chart.Nodes.Any(n => n.Label == "Start"), "node label kept");
            Harness.Equal(1, flow.Chart.Edges.Count, "edge count");
        });

        Harness.Test("D2 edges and node labels convert", () =>
        {
            const string d2 = """
                a: Input
                b: Output
                a -> b: process
                """;
            Harness.True(DiagramAdapters.TryConvert("d2", d2, out string mermaid, out string? error), $"converted ({error})");
            Harness.True(MermaidDiagrams.TryParse(mermaid, out MermaidDiagram? model, out _), "parsed");
            var flow = (FlowchartDiagram)model!;
            Harness.Equal("Input", flow.Chart.Nodes.First(n => n.Id == "a").Label, "d2 node label");
            Harness.Equal("process", flow.Chart.Edges[0].Label ?? string.Empty, "edge label");
        });

        Harness.Test("PlantUML sequence converts messages and participants", () =>
        {
            const string plant = """
                @startuml
                Alice -> Bob: hello
                Bob --> Alice: hi
                @enduml
                """;
            Harness.True(DiagramAdapters.TryConvert("puml", plant, out string mermaid, out string? error), $"converted ({error})");
            Harness.True(MermaidDiagrams.TryParse(mermaid, out MermaidDiagram? model, out string? parseError), $"parsed ({parseError})");
            var sequence = (SequenceDiagram)model!;
            Harness.Equal(2, sequence.Actors.Count, "actors");
            Harness.Equal(2, sequence.Steps.OfType<SequenceMessageStep>().Count(), "messages");
            Harness.True(sequence.Steps.OfType<SequenceMessageStep>().Any(m => m.Dashed), "dashed reply");
        });

        Harness.Test("PlantUML class subset converts to a class diagram", () =>
        {
            const string plant = """
                @startuml
                class Animal {
                    +name
                }
                class Dog
                Animal <|-- Dog
                @enduml
                """;
            Harness.True(DiagramAdapters.TryConvert("plantuml", plant, out string mermaid, out string? error), $"converted ({error})");
            Harness.True(MermaidDiagrams.TryParse(mermaid, out MermaidDiagram? model, out string? parseError), $"parsed ({parseError})");
            var classes = (ClassDiagram)model!;
            Harness.Equal(2, classes.Classes.Count, "classes");
            Harness.True(classes.Relations.Any(r => r.Kind == RelationKind.Inheritance), "inheritance relation");
        });

        Harness.Test("dot code fence renders as a diagram, broken dot falls back to code", () =>
        {
            MarkdownDocument document = new MarkdownParser().Parse("```dot\ndigraph { A -> B }\n```\n\n```dot\nnot a graph\n```\n");
            using var renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
            renderer.SetDocument(document);
            DocumentLayout layout = renderer.EnsureLayout(700f)!;
            Harness.True(layout.Blocks[0] is DiagramVisual, "diagram visual for valid DOT");
            Harness.True(layout.Blocks[1] is CodeVisual, "fallback code card for invalid DOT");
        });

        Harness.Test("unknown diagram language stays a code block", () =>
        {
            Harness.False(DiagramAdapters.IsDiagramLanguage("python"), "python not a diagram");
            MarkdownDocument document = new MarkdownParser().Parse("```ascii\n+---+\n| A |\n+---+\n```\n");
            using var renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
            renderer.SetDocument(document);
            DocumentLayout layout = renderer.EnsureLayout(700f)!;
            Harness.True(layout.Blocks[0] is CodeVisual, "ascii art stays a code card");
        });
    }
}
