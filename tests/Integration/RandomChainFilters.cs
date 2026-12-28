namespace LinqLite.Integration.Tests;

// The calls that keep, drop, project or add elements of one sequence, each with how often it is drawn.
internal static class RandomChainFilters
{
    public static readonly (int Weight, Func<RandomChainScope, string> Write)[] Calls =
    [
        (14, scope => $".Where({scope.Predicate()})"),
        (3, scope => $".Where({scope.Indexed()})"),
        (10, scope => Retype(scope, scope.Type.Sure())),
        (5, scope => Retype(scope, scope.Pick(RandomChainType.All))),
        (3, scope => Retyped(scope, scope.Type.Sure(), $".Select({scope.IndexedMap(scope.Type.Sure())})")),
        (6, scope => $".Skip({scope.Count()})"),
        (6, scope => $".Take({scope.Count()})"),
        (3, scope => $".Take({Range(scope)})"),
        (2, scope => $".SkipLast({scope.Count()})"),
        (2, scope => $".TakeLast({scope.Count()})"),
        (2, scope => $".SkipWhile({scope.Predicate()})"),
        (1, scope => $".SkipWhile({scope.Indexed()})"),
        (2, scope => $".TakeWhile({scope.Predicate()})"),
        (1, scope => $".TakeWhile({scope.Indexed()})"),
        (3, scope => $".Append({scope.Value()})"),
        (3, scope => $".Prepend({scope.Value()})"),
        // On an array or a list itself the name binds to the span's or the list's own void method.
        (2, scope => scope.Id == 0 ? ".Skip(1).Reverse()" : ".Reverse()"),
        (2, Defaulted),
        (2, scope => $".DefaultIfEmpty({scope.Value()})"),
        (1, scope => $".Cast<{scope.Type.Name}>()"),
        (2, Typed),
        (1, scope => $".Index().Select(p => {scope.Type.Sure().Make}(p.Index * 3 + Log.Code(p.Item)))"),
    ];

    private static string Retype(RandomChainScope scope, RandomChainType to) =>
        Retyped(scope, to, $".Select({scope.Map(to)})");

    // The text is written while the scope still has the call's input type; the type changes behind it.
    private static string Retyped(RandomChainScope scope, RandomChainType to, string text)
    {
        scope.Type = to;
        return text;
    }

    private static string Range(RandomChainScope scope)
    {
        var from = scope.Next(4);
        var to = scope.Next(9);
        return scope.Pick($"{from}..{to}", $"^{to}..^{from}", $"{from}..^{from}", $"^{to}..{to}", $"{from}..", "..^1",
            "k..n");
    }

    private static string Defaulted(RandomChainScope scope)
    {
        scope.Type = scope.Type.Maybe();
        return ".DefaultIfEmpty()";
    }

    private static string Typed(RandomChainScope scope)
    {
        scope.Type = scope.Type.Sure();
        return $".OfType<{scope.Type.Name}>()";
    }
}
