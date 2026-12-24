using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed record ShardSpec(int Index, int Count)
{
    public static ShardSpec Parse(string text)
    {
        var parts = text.Split('/');
        if (parts.Length != 2 || !Number(parts[0], out var index) || !Number(parts[1], out var count))
        {
            throw new ToolFailure($"'{text}' is not <index>/<count>");
        }

        if (count < 1 || index >= count)
        {
            throw new ToolFailure($"'{text}': the index must be below the count and the count at least 1");
        }

        return new ShardSpec(index, count);
    }

    public bool Owns(string name)
    {
        return Fnv1a64.Bucket(name, Count) == Index;
    }

    public IReadOnlyList<TestCase> Select(IReadOnlyList<TestCase> listing)
    {
        return listing.Where(c => Owns(c.ShardKey)).ToList();
    }

    private static bool Number(string text, out int value)
    {
        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }
}
