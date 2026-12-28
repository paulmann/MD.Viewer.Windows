using MdViewer.Core.Diagrams;
using MdViewer.Core.Markdown;
using MdViewer.Render;
using MdViewer.Render.Layout;
using MdViewer.Render.Theming;

namespace MdViewer.Tests;

/// <summary>W01: the nine Mermaid families that used to be rejected as unsupported.</summary>
public static class MoreDiagramTests
{
    public static void Run()
    {
        Harness.Suite("mermaid: more types");

        Harness.Test("sankey parses links and nodes", () =>
            Parses<SankeyDiagram>("sankey-beta\nA,B,10\nB,C,5\nA,C,2.5\n", d =>
            {
                Harness.Equal(3, d.Links.Count, "links");
                Harness.Equal(3, d.Nodes.Count, "nodes");
                Harness.Equal(10, d.Links[0].Value, "first value");
            }));

        Harness.Test("radar parses axes and curves", () =>
            Parses<RadarDiagram>("radar-beta\ntitle Skills\naxis a[\"Code\"]\naxis b[\"Tests\"]\naxis c[\"Docs\"]\ncurve now[\"Now\"]{80, 60, 70}\n", d =>
            {
                Harness.Equal("Skills", d.Title ?? string.Empty, "title");
                Harness.Equal(3, d.Axes.Count, "axes");
                Harness.Equal(1, d.Series.Count, "series");
                Harness.Equal(3, d.Series[0].Values.Count, "values");
            }));

        Harness.Test("treemap parses weighted items", () =>
            Parses<TreemapDiagram>("treemap-beta\n\"Docs\": 40\n\"Code\": 60\n", d =>
            {
                Harness.Equal(2, d.Items.Count, "items");
                Harness.Equal(60, d.Items[1].Value, "value");
            }));

        Harness.Test("kanban parses columns and cards", () =>
            Parses<KanbanDiagram>("kanban\nTodo[Todo]\n  task1[Write tests]\n  task2[Ship]\nDone[Done]\n  task3[Review]\n", d =>
            {
                Harness.Equal(2, d.Columns.Count, "columns");
                Harness.Equal(2, d.Columns[0].Cards.Count, "cards");
                Harness.Equal("Write tests", d.Columns[0].Cards[0], "card label");
            }));

        Harness.Test("packet parses bit ranges", () =>
            Parses<PacketDiagram>("packet-beta\ntitle TCP\n0-15: \"Source Port\"\n16-31: \"Dest Port\"\n", d =>
            {
                Harness.Equal(2, d.Fields.Count, "fields");
                Harness.Equal(16, d.Fields[0].Bits, "width");
                Harness.Equal("Dest Port", d.Fields[1].Label, "label");
            }));

        Harness.Test("requirement parses items", () =>
            Parses<RequirementDiagram>("requirementDiagram\nrequirement test_req {\nid: 1\ntext: the system shall work\nrisk: low\nverifymethod: test\n}\n", d =>
            {
                Harness.Equal(1, d.Items.Count, "items");
                Harness.Equal("1", d.Items[0].Id, "id");
                Harness.Equal("test", d.Items[0].VerifyMethod, "verify");
                Harness.Equal("requirement", d.Items[0].Kind, "kind");
            }));

        Harness.Test("architecture parses services and edges", () =>
            Parses<ArchitectureDiagram>("architecture-beta\nservice api(server)[API]\nservice db(database)[DB]\napi --> db\n", d =>
            {
                Harness.Equal(2, d.Services.Count, "services");
                Harness.Equal(1, d.Edges.Count, "edges");
                Harness.Equal("api", d.Edges[0].From, "from");
            }));

        Harness.Test("C4 parses nodes and relations", () =>
            Parses<C4Diagram>("C4Context\ntitle System\nPerson(user, \"User\", \"A person\")\nSystem(sys, \"System\", \"Core\")\nRel(user, sys, \"Uses\")\n", d =>
            {
                Harness.Equal(2, d.Nodes.Count, "nodes");
                Harness.Equal(1, d.Edges.Count, "edges");
                Harness.Equal("Uses", d.Edges[0].Label, "label");
            }));

        Harness.Test("zenuml parses participants and messages", () =>
            Parses<ZenUmlDiagram>("zenuml\ntitle Login\n@Alice\nAlice -> Bob: hello\nBob -> Alice: hi\n", d =>
            {
                Harness.Equal("Login", d.Title ?? string.Empty, "title");
                Harness.True(d.Participants.Contains("Alice"), "participant");
                Harness.Equal(2, d.Steps.Count, "steps");
                Harness.Equal("hello", d.Steps[0].Text, "text");
            }));

        Harness.Test("all nine new diagram types lay out as drawings", () =>
        {
            Layouts<SankeyDiagram>("sankey-beta\nA,B,10\nB,C,5\n");
            Layouts<RadarDiagram>("radar-beta\naxis a[\"One\"]\naxis b[\"Two\"]\naxis c[\"Three\"]\ncurve s{\"S\"}{1,2,3}\n");
            Layouts<TreemapDiagram>("treemap-beta\n\"A\": 10\n\"B\": 20\n");
            Layouts<KanbanDiagram>("kanban\nTodo\n  one\nDone\n  two\n");
            Layouts<PacketDiagram>("packet-beta\n0-15: \"A\"\n16-31: \"B\"\n");
            Layouts<RequirementDiagram>("requirementDiagram\nrequirement r {\nid: 1\ntext: x\n}\n");
            Layouts<ArchitectureDiagram>("architecture-beta\nservice api(server)[API]\napi --> api\n");
            Layouts<C4Diagram>("C4Context\nPerson(u, \"U\", \"d\")\n");
            Layouts<ZenUmlDiagram>("zenuml\nA -> B: hi\n");
        });

        Harness.Test("unknown diagrams still fall back with a reason", () =>
        {
            Harness.False(MermaidDiagrams.TryParse("mysteryDiagram\n  x", out _, out string? error), "rejected");
            Harness.Contains(error ?? string.Empty, "unknown diagram type", "reason");
        });
    }


    private static void Parses<T>(string source, Action<T> check)
        where T : MermaidDiagram
    {
        bool ok = MermaidDiagrams.TryParse(source, out MermaidDiagram? diagram, out string? error);
        Harness.True(ok, "parsed: " + error);
        Harness.True(diagram is T, $"expected {typeof(T).Name}, got {diagram?.GetType().Name}");
        check((T)diagram!);
    }

    private static void Layouts<T>(string source)
        where T : MermaidDiagram
    {
        var document = new MarkdownParser().Parse("```mermaid\n" + source + "\n```");
        using var renderer = new MarkdownRenderer(ThemeCatalog.Light, 1f);
        renderer.SetDocument(document);
        DocumentLayout layout = renderer.EnsureLayout(700f)!;
        Harness.True(layout.Blocks[0] is MoreDiagramVisual, $"visual for {typeof(T).Name}: {layout.Blocks[0].GetType().Name}");
        Harness.True(layout.Blocks[0].Height > 40f, $"height {layout.Blocks[0].Height}");
        Harness.True(MermaidDiagrams.TryParse(source, out MermaidDiagram? parsed, out _) && parsed is T, "parsed type");
    }
}
