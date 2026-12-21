using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class JitInformational
{
    public const string Reason =
        "generator on above off in untiered JIT, a finding for LINQ-218 and LINQ-301, not gated";

    private static readonly string[] Listed =
    [
        "empty-where-select-any",
        "empty-any-select",
        "empty-fod-where",
        "empty-where-select-count",
        "empty-where-select-sum",
        "empty-where-select-all",
        "empty-where-select-tolist",
        "empty-lod-where",
        "empty-any-where",
        "hundred-list-where-select-count",
        "hundred-where-select-count",
        "generic-comparable-where-count",
        "elementat-where",
        "group-elementat-where",
        "generic-elementat-where",
        "eaod-where",
        "group-eaod-where",
        "generic-eaod-where",
        "contains-where",
        "group-contains-where",
        "generic-contains-where",
        "contains-select",
        "group-contains-select",
        "generic-capture-where-count",
        "list-select-tolist",
        "generic-spare-last-of-256",
    ];

    public static IReadOnlyCollection<string> All => Listed;

    public static bool Contains(string name)
    {
        return Listed.Any(listed => listed == name);
    }
}
