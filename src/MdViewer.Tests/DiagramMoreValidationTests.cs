using MdViewer.Core.Diagrams;
using MdViewer.Core.Markdown;
using MdViewer.Render;
using MdViewer.Render.Layout;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

/// <summary>W01: checks from branch B for the nine new Mermaid families, adapted to the A models.</summary>
internal static class DiagramMoreValidationTests
{
    public static void Run()
    {
        Harness.Suite("diagrams: new mermaid types (B checks)");

        Harness.Test("sankey-beta parses links and lays out", () =>
        {
            const string source = "sankey-beta\ntitle Energy\nCoal,Electricity,40\nGas,Heating,25\nElectricity,Losses,5";
            Harness.True(MermaidDiagrams.TryParse(source, out MermaidDiagram? model, out string? error), $"parsed ({error})");
            var sankey = (SankeyDiagram)model!;
            Harness.Equal("Energy", sankey.Title ?? string.Empty, "title");
            Harness.Equal(3, sankey.Links.Count, "links");
            HasVisual(source, "sankey");
        });

        Harness.Test("sankey-beta rejects empty and malformed input", () =>
        {
            Harness.False(MermaidDiagrams.TryParse("sankey-beta\n", out _, out string? error), "no links rejected");
            Harness.Contains(error ?? string.Empty, "no links", "reason");
            Harness.False(MermaidDiagrams.TryParse("sankey-beta\nA,B,not-a-number", out _, out _), "bad value rejected");
        });

        Harness.Test("radar-beta parses curves and lays out", () =>
        {
            const string source = "radar-beta\ntitle Skills\naxis a[\"Frontend\"], b[\"Backend\"], c[\"Testing\"]\ncurve one[\"Team A\"]{80, 70, 90}\ncurve two{50, 60, 40}";
            Harness.True(MermaidDiagrams.TryParse(source, out MermaidDiagram? model, out string? error), $"parsed ({error})");
            var radar = (RadarDiagram)model!;
            Harness.Equal(3, radar.Axes.Count, "axes");
            Harness.Equal(2, radar.Series.Count, "series");
            Harness.Equal(80d, radar.Series[0].Values[0], "first value");
            HasVisual(source, "radar");
        });

        Harness.Test("radar-beta needs three axes", () =>
        {
            Harness.False(MermaidDiagrams.TryParse("radar-beta\naxis a, b\ncurve one{1, 2}", out _, out string? error), "two axes rejected");
            Harness.Contains(error ?? string.Empty, "3 axes", "reason");
        });

        Harness.Test("treemap parses positive values and lays out", () =>
        {
            const string source = "treemap-beta\n\"Server\": 30\n\"Client\": 20\n\"Tests\": 10\n\"Invalid\": -5";
            Harness.True(MermaidDiagrams.TryParse(source, out MermaidDiagram? model, out string? error), $"parsed ({error})");
            var treemap = (TreemapDiagram)model!;
            Harness.Equal(3, treemap.Items.Count, "only positive values kept");
            HasVisual(source, "treemap");
        });

        Harness.Test("kanban parses columns and cards and lays out", () =>
        {
            const string source = "kanban\n  Todo\n    t1[Write tests]\n    t2[Fix parser]\n  Done\n    d1[Ship 1.7]";
            Harness.True(MermaidDiagrams.TryParse(source, out MermaidDiagram? model, out string? error), $"parsed ({error})");
            var kanban = (KanbanDiagram)model!;
            Harness.Equal(2, kanban.Columns.Count, "columns");
            Harness.Equal(2, kanban.Columns[0].Cards.Count, "cards");
            Harness.Equal("Write tests", kanban.Columns[0].Cards[0], "card text");
            HasVisual(source, "kanban");
        });

        Harness.Test("packet-beta parses bit ranges and lays out", () =>
        {
            const string source = "packet-beta\ntitle UDP\n0-15: \"Source Port\"\n16-31: \"Destination Port\"\n32-63: \"Length\"";
            Harness.True(MermaidDiagrams.TryParse(source, out MermaidDiagram? model, out string? error), $"parsed ({error})");
            var packet = (PacketDiagram)model!;
            Harness.Equal(3, packet.Fields.Count, "fields");
            Harness.Equal(64, packet.Bits, "total bits");
            HasVisual(source, "packet");
        });

        Harness.Test("packet-beta rejects out-of-range and reversed ranges", () =>
        {
            const string source = "packet-beta\n0-99999: \"Huge\"\n9-2: \"Reversed\"\n-1-4: \"Negative\"\n0-7: \"Ok\"";
            Harness.True(MermaidDiagrams.TryParse(source, out MermaidDiagram? model, out _), "parsed");
            var packet = (PacketDiagram)model!;
            Harness.Equal(1, packet.Fields.Count, "only valid field kept");
            Harness.Equal(8, packet.Bits, "bits");
        });

        Harness.Test("requirementDiagram parses nodes and relations", () =>
        {
            const string source = "requirementDiagram\nrequirement test_req {\n  id: 1\n  text: the test text\n  risk: high\n  verifymethod: test\n}\nelement test_entity {\n  type: simulation\n}\ntest_entity - satisfies -> test_req";
            Harness.True(MermaidDiagrams.TryParse(source, out MermaidDiagram? model, out string? error), $"parsed ({error})");
            var requirement = (RequirementDiagram)model!;
            Harness.Equal(2, requirement.Items.Count, "nodes");
            Harness.Equal("the test text", requirement.Items[0].Text, "text");
            Harness.Equal("high", requirement.Items[0].Risk, "risk");
            Harness.Equal(1, requirement.Edges.Count, "edges");
            Harness.Equal("test_entity", requirement.Edges[0].From, "edge from");
            Harness.Equal("satisfies", requirement.Edges[0].Label, "edge label");
            HasVisual(source, "requirement");
        });

        Harness.Test("architecture-beta parses services and links", () =>
        {
            const string source = "architecture-beta\n  group api(cloud)[API]\n  service db(database)[Database] in api\n  service server(server)[Server] in api\n  server:R --> L:db";
            Harness.True(MermaidDiagrams.TryParse(source, out MermaidDiagram? model, out string? error), $"parsed ({error})");
            var architecture = (ArchitectureDiagram)model!;
            Harness.Equal(1, architecture.Groups.Count, "groups");
            Harness.Equal(2, architecture.Services.Count, "services");
            Harness.Equal("api", architecture.Services[0].Group ?? string.Empty, "group membership");
            Harness.Equal(1, architecture.Edges.Count, "links");
            HasVisual(source, "architecture");
        });

        Harness.Test("C4 diagram parses elements and relationships", () =>
        {
            const string source = "C4Context\nPerson(admin, \"Admin\", \"A user\")\nSystem(sys, \"Viewer\", \"Renders Markdown\")\nSystem_Ext(ext, \"CDN\")\nRel(admin, sys, \"Uses\")\nRel_D(sys, ext, \"Fetches\", \"HTTPS\")";
            Harness.True(MermaidDiagrams.TryParse(source, out MermaidDiagram? model, out string? error), $"parsed ({error})");
            var c4 = (C4Diagram)model!;
            Harness.Equal(3, c4.Nodes.Count, "elements");
            Harness.Equal(2, c4.Edges.Count, "relations");
            Harness.True(c4.Edges[1].Dashed, "Rel_D dashed");
            HasVisual(source, "c4");
        });

        Harness.Test("zenuml parses messages and lays out", () =>
        {
            const string source = "zenuml\ntitle Checkout\nClient->Server: POST /order\nServer-->Client: 201 Created\nServer->Db: save";
            Harness.True(MermaidDiagrams.TryParse(source, out MermaidDiagram? model, out string? error), $"parsed ({error})");
            var zen = (ZenUmlDiagram)model!;
            Harness.Equal(3, zen.Steps.Count, "messages");
            Harness.True(zen.Steps[1].Reply, "reply flag");
            HasVisual(source, "zenuml");
        });

        Harness.Test("unknown mermaid type still falls back to a source card", () =>
        {
            DocumentLayout layout = Layout("unknownchart-beta\n  a: 1");
            Harness.True(layout.Blocks[0] is MermaidVisual, "fallback visual");
            Harness.Contains(((MermaidVisual)layout.Blocks[0]).Message ?? string.Empty, "unknown diagram type", "reason shown");
        });

        Harness.Test("new parsers reject foreign headers", () =>
        {
            (string Keyword, string Header)[] pairs =
            [
                ("sankey-beta", "sankey-beta"), ("radar-beta", "radar-beta"), ("treemap-beta", "treemap-beta"),
                ("kanban", "kanban"), ("packet-beta", "packet-beta"), ("requirementdiagram", "requirementDiagram"),
                ("architecture-beta", "architecture-beta"), ("c4context", "C4Context"), ("zenuml", "zenuml"),
            ];
            foreach ((string keyword, string header) in pairs)
            {
                Harness.False(MermaidMore.TryParse(keyword, "pie\n\"a\": 1", out _, out string? error), $"{header} rejects foreign header");
                Harness.True((error ?? string.Empty).Length > 0, $"{header} reason");
            }
        });
    }


    private static DocumentLayout Layout(string mermaid)
    {
        MarkdownDocument document = new MarkdownParser().Parse("```mermaid\n" + mermaid + "\n```");
        using var renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
        renderer.SetDocument(document);
        return renderer.EnsureLayout(700f)!;
    }

    private static void HasVisual(string source, string what)
    {
        DocumentLayout layout = Layout(source);
        Harness.True(layout.Blocks[0] is MoreDiagramVisual, what + " visual");
        Harness.True(layout.Blocks[0].Height > 40f, what + $" height {layout.Blocks[0].Height}");
    }
}
