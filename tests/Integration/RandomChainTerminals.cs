namespace LinqLite.Integration.Tests;

// The last call of a random chain and the type it hands back.
internal static class RandomChainTerminals
{
    private static readonly string[] Matching = ["Count", "LongCount", "Any"];

    private static readonly string[] Finding = ["First", "Last", "Single"];

    public static readonly (int Weight, Func<RandomChainScope, (string Text, string Result)> Write)[] Calls =
    [
        (6, scope => Counted(scope, scope.Pick(Matching), string.Empty)),
        (5, scope => Counted(scope, scope.Pick(Matching), scope.Predicate())),
        (2, scope => ($".All({scope.Predicate()})", "bool")),
        (2, scope => ($".Contains({scope.Value()}{scope.Comparer()})", "bool")),
        (2, scope => ($".SequenceEqual({scope.Second()}{scope.Comparer()})", "bool")),
        (5, scope => Found(scope, string.Empty, string.Empty)),
        (4, scope => Found(scope, string.Empty, scope.Predicate())),
        (5, scope => Found(scope, "OrDefault", string.Empty)),
        (4, scope => Found(scope, "OrDefault", scope.Predicate())),
        (2, scope => ($".ElementAt({Place(scope)})", scope.Type.Name)),
        (2, scope => ($".ElementAtOrDefault({Place(scope)})", scope.Type.Maybe().Name)),
        (10, scope => (".ToArray()", scope.Type.Name + "[]")),
        (8, scope => (".ToList()", $"List<{scope.Type.Name}>")),
        (2, scope => ($".ToHashSet({scope.Comparer().TrimStart(',', ' ')})", $"HashSet<{scope.Type.Name}>")),
        (2, scope => ($".ToDictionary({scope.Key()})", $"Dictionary<int, {scope.Type.Name}>")),
        (1, scope => ($".ToDictionary({scope.Key()}, {scope.Map(RandomChainType.Int)})", "Dictionary<int, int>")),
        (2, Folded),
        (1, scope => ($".Aggregate(0L, {Seeded(scope)})", "long")),
        (1, scope => ($".Aggregate(1L, {Seeded(scope)}, total => unchecked((int)total))", "int")),
        (4, scope => Numbered(scope, "Sum")),
        (2, scope => Numbered(scope, "Average")),
        (3, scope => Extreme(scope, scope.Pick("Min", "Max"))),
        (1, scope => ($".{scope.Pick("Min", "Max")}By({scope.Key()})", scope.Type.Maybe().Name)),
    ];

    private static (string, string) Counted(RandomChainScope scope, string name, string argument) =>
        ($".{name}({argument})", name == "Count" ? "int" : name == "LongCount" ? "long" : "bool");

    private static (string, string) Found(RandomChainScope scope, string fallback, string argument)
    {
        var result = fallback.Length == 0 ? scope.Type : scope.Type.Maybe();
        return ($".{scope.Pick(Finding)}{fallback}({argument})", result.Name);
    }

    private static string Place(RandomChainScope scope) =>
        scope.Pick("-1", "0", "1", "2", "5", "99", "100", "k", "n - 1", "^0", "^1", "^3", "^100");

    private static (string, string) Folded(RandomChainScope scope)
    {
        var type = scope.Type.Name;
        var fold = $"(a, b) => {scope.Type.Sure().Make}(Log.Map({scope.Id}, Log.Code(a) * 3 + Log.Code(b), 1, 0))";
        return ($".Aggregate({scope.Lambda($"{type}, {type}, {type}", fold)})", type);
    }

    private static string Seeded(RandomChainScope scope) => scope.Lambda($"long, {scope.Type.Name}, long",
        $"(a, x) => unchecked(a * 31 + Log.Map({scope.Id}, {scope.Code("x")}, 1, 0))");

    // Sum and Average: of the element itself where it is a number, else or by choice of a selected number.
    private static (string, string) Numbered(RandomChainScope scope, string name)
    {
        var own = scope.Type.Maker is "I" or "L" or "D" or "N" && !scope.Chance(3);
        var of = own ? scope.Type : scope.Pick(RandomChainType.All[..4]);
        var result = name == "Sum" ? of.Name : of.Maker == "N" ? "double?" : "double";
        return ($".{name}({(own ? string.Empty : scope.Map(of))})", result);
    }

    private static (string, string) Extreme(RandomChainScope scope, string name)
    {
        var own = !scope.Chance(3);
        var of = own ? scope.Type : scope.Pick(RandomChainType.All);
        var result = own ? scope.Type.Maybe() : of.Maybe();
        return ($".{name}({(own ? string.Empty : scope.Map(of))})", result.Name);
    }
}
