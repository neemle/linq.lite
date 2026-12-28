// The records by their ids: only the ids are held, a record is read from its file when it is asked for.
using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace LinqLite.Integration.Tests;

internal sealed class RecordsById : IReadOnlyDictionary<string, string>
{
    private readonly IReadOnlyList<string> lines;

    private readonly Dictionary<string, int> places;

    public RecordsById(IReadOnlyList<string> lines)
    {
        this.lines = lines;
        places = new Dictionary<string, int>(lines.Count, StringComparer.Ordinal);
        for (var index = 0; index < lines.Count; index++)
        {
            var line = lines[index];
            places.Add(line[..line.IndexOf('\t')], index);
        }
    }

    public int Count => places.Count;

    public IEnumerable<string> Keys => places.Keys;

    public IEnumerable<string> Values => lines;

    public string this[string key] => lines[places[key]];

    public bool ContainsKey(string key) => places.ContainsKey(key);

    public bool TryGetValue(string key, [MaybeNullWhen(false)] out string value)
    {
        var held = places.TryGetValue(key, out var index);
        value = held ? lines[index] : null;
        return held;
    }

    public IEnumerator<KeyValuePair<string, string>> GetEnumerator() =>
        places.Select(place => KeyValuePair.Create(place.Key, lines[place.Value])).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
