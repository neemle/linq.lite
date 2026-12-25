using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// One cell of a family: a value for each of the dimensions of its kind.
internal sealed record LedgerCell(string Family, IReadOnlyDictionary<string, string> Values)
{
    public const string None = "none";

    public string Key => string.Join(' ', Values.OrderBy(pair => pair.Key, System.StringComparer.Ordinal)
        .Select(pair => $"{pair.Key}={pair.Value}")
        .Prepend(Family));
}
