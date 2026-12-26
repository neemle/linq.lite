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

    // Among several shards the last takes the cases of the job of their own; the others share the rest.
    public IReadOnlyList<TestCase> Select(IReadOnlyList<TestCase> listing)
    {
        var apart = listing.Where(test => test.Fixture == ShardApart.OwnJob).ToList();
        if (Count == 1 || apart.Count == 0)
        {
            return Shared(listing);
        }

        return Index == Count - 1 ? apart : new ShardSpec(Index, Count - 1).Shared(listing.Except(apart).ToList());
    }

    // Among several shards the first ones take a lane each; the others deal cases with a turn and hash the rest.
    private IReadOnlyList<TestCase> Shared(IReadOnlyList<TestCase> listing)
    {
        var lanes = ShardApart.Lanes.Where(lane => listing.Any(lane)).Take(Count - 1).ToList();
        var rest = new ShardSpec(Index - lanes.Count, Count - lanes.Count);
        return listing
            .Where(c => lanes.FindIndex(lane => lane(c)) is var at && at >= 0
                ? at == Index
                : rest.Index >= 0 && rest.Takes(c))
            .ToList();
    }

    private bool Takes(TestCase test)
    {
        return test.Turn is { } turn ? turn % Count == Index : Owns(test.ShardKey);
    }

    private static bool Number(string text, out int value)
    {
        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }
}
