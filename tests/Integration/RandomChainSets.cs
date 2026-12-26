namespace LinqLite.Integration.Tests;

// The calls that join two sequences, drop repeats or put the elements in order.
internal static class RandomChainSets
{
    public static readonly (int Weight, Func<RandomChainScope, string> Write)[] Calls =
    [
        (5, scope => $".Concat({scope.Second()})"),
        (2, scope => $".Union({scope.Second()}{scope.Comparer()})"),
        (2, scope => $".Except({scope.Second()}{scope.Comparer()})"),
        (2, scope => $".Intersect({scope.Second()}{scope.Comparer()})"),
        (2, scope => $".UnionBy({scope.Second()}, {scope.Key()})"),
        (1, scope => $".ExceptBy({scope.Second(RandomChainType.Int)}, {scope.Key()})"),
        (1, scope => $".IntersectBy({scope.Second(RandomChainType.Int)}, {scope.Key()})"),
        (3, _ => ".Distinct()"),
        (1, scope => $".Distinct(new Eq<{scope.Type.Name}>(v => Log.Code(v)))"),
        (2, scope => $".DistinctBy({scope.Key()})"),
        (2, scope => ".Order()" + Then(scope)),
        (1, scope => ".OrderDescending()" + Then(scope)),
        (3, scope => $".OrderBy({scope.Key()})" + Then(scope)),
        (1, scope => $".OrderByDescending({scope.Key()})" + Then(scope)),
    ];

    private static string Then(RandomChainScope scope) => scope.Next(6) switch
    {
        0 => $".ThenBy({scope.Key()})",
        1 => $".ThenByDescending({scope.Key()})",
        _ => string.Empty,
    };
}
