namespace MdViewer.Core.Diagrams;

/// <summary>
/// W07: bounded LRU cache of parsed Mermaid models (including parse errors), so a
/// re-layout does not re-parse the same diagram source. Thread-safe: background
/// layouts and the UI thread share one instance.
/// </summary>
public sealed class DiagramModelCache
{
    private readonly System.Threading.Lock _gate = new();
    private readonly int _capacity;
    private readonly Dictionary<string, LinkedListNode<Entry>> _index = new(StringComparer.Ordinal);
    private readonly LinkedList<Entry> _order = new();

    public DiagramModelCache(int capacity = 32)
    {
        _capacity = Math.Max(1, capacity);
    }

    public int Capacity => _capacity;

    public int Count
    {
        get
        {
            lock (_gate)
            {
                return _index.Count;
            }
        }
    }

    public long Hits { get; private set; }

    public long Misses { get; private set; }

    public bool TryParse(string source, out MermaidDiagram? diagram, out string? error)
    {
        lock (_gate)
        {
            if (_index.TryGetValue(source, out LinkedListNode<Entry>? node))
            {
                Hits++;
                _order.Remove(node);
                _order.AddFirst(node);
                diagram = node.Value.Diagram;
                error = node.Value.Error;
                return node.Value.Ok;
            }

            Misses++;
        }

        bool ok = MermaidDiagrams.TryParse(source, out diagram, out error);
        lock (_gate)
        {
            if (_index.TryGetValue(source, out LinkedListNode<Entry>? existing))
            {
                existing.Value = new Entry(source, diagram, error, ok);
                _order.Remove(existing);
                _order.AddFirst(existing);
                return ok;
            }

            var created = new Entry(source, diagram, error, ok);
            LinkedListNode<Entry> entryNode = _order.AddFirst(created);
            _index[source] = entryNode;
            while (_index.Count > _capacity && _order.Last is { } last)
            {
                _order.RemoveLast();
                _index.Remove(last.Value.Source);
            }
        }

        return ok;
    }

    public void Clear()
    {
        lock (_gate)
        {
            _index.Clear();
            _order.Clear();
        }
    }

    private readonly record struct Entry(string Source, MermaidDiagram? Diagram, string? Error, bool Ok);
}
