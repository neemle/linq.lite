using System;
using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// The methods that write the chains: a listed method with the helpers and lambdas of its class, up to the next listed.
internal sealed class CallerCode
{
    private readonly IlImage _image;

    private readonly ImageAnalysis _analysis;

    private readonly Dictionary<ChainEntry, List<int>> _listed;

    private readonly HashSet<int> _entries;

    public CallerCode(IlImage image, ImageAnalysis analysis, IEnumerable<ChainEntry> entries)
    {
        _image = image;
        _analysis = analysis;
        var wanted = entries.ToHashSet();
        _listed = image.Methods.Values
            .Select(method => (Entry: new ChainEntry(image.Types[method.Type].Name, method.Name), method.Id))
            .Where(method => wanted.Contains(method.Entry))
            .GroupBy(method => method.Entry, method => method.Id)
            .ToDictionary(group => group.Key, group => group.ToList());
        _entries = [.. _listed.Values.SelectMany(methods => methods)];
    }

    public int? Find(ChainEntry entry) =>
        _listed.TryGetValue(entry, out var methods) && methods.Count == 1 ? methods[0] : null;

    public IReadOnlyList<int> Generated(int entry)
    {
        var seen = new HashSet<int> { entry };
        var order = new List<int> { entry };
        for (var next = 0; next < order.Count; next++)
        {
            order.AddRange(_analysis.Referenced(order[next])
                .Where(method => Outermost(method) == Outermost(entry) && !_entries.Contains(method))
                .Where(seen.Add)
                .ToList());
        }

        return [.. order.SelectMany(_analysis.Called).Distinct()];
    }

    private string Outermost(int method)
    {
        var name = _image.Types[_image.Methods[method].Type].Name;
        var nested = name.IndexOf('+', StringComparison.Ordinal);
        return nested < 0 ? name : name[..nested];
    }
}
