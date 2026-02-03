namespace TinyDictEditor.Core;

public sealed class TinyDict
{
    private readonly Dictionary<string, List<string>> _data;

    public TinyDict()
    {
        _data = new Dictionary<string, List<string>>(StringComparer.Ordinal);
    }

    public TinyDict(IEnumerable<KeyValuePair<string, IEnumerable<string>>> seed)
    {
        _data = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var pair in seed)
        {
            _data[pair.Key] = pair.Value.ToList();
        }
    }

    internal Dictionary<string, List<string>> Data => _data;

    public IReadOnlyDictionary<string, IReadOnlyList<string>> Snapshot
    {
        get
        {
            var copy = new Dictionary<string, IReadOnlyList<string>>(_data.Count, StringComparer.Ordinal);
            foreach (var pair in _data)
            {
                copy[pair.Key] = pair.Value.ToList();
            }
            return copy;
        }
    }
}
