namespace LinqLite.Integration.Tests;

// The calls that chunk, pair, flatten, group or join. Each leaves elements of the type it read, without the null.
internal static class RandomChainShapes
{
    public static readonly (int Weight, Func<RandomChainScope, string> Write)[] Calls =
    [
        (2, scope => Sured(scope, $".Chunk({Size(scope)}).Select(c => {Make(scope)}(c.Length * 7 + Log.Code(c[0])))")),
        (1, scope => $".Chunk({Size(scope)}).SelectMany(c => c)"),
        (2, scope => Sured(scope, Zip(scope))),
        (1, scope => Sured(scope, $".Zip({scope.Second()}).Select(p => {Make(scope)}({Both("p.First", "p.Second")}))")),
        (1, scope => Sured(scope, $".Zip({scope.Second()}, {scope.Second()})"
            + $".Select(p => {Make(scope)}({Both("p.First", "p.Third")}))")),
        (2, scope => $".SelectMany({Fanned(scope)})"),
        (1, scope => $".SelectMany((x, i) => i % 2 == 0 ? Second<{scope.Type.Name}>.{Held(scope)} : "
            + $"(IEnumerable<{scope.Type.Name}>)Array.Empty<{scope.Type.Name}>())"),
        (1, scope => Sured(scope, $".SelectMany({Fanned(scope)}, (x, y) => {Make(scope)}({Both("x", "y")}))")),
        (1, scope => Sured(scope, $".GroupBy({scope.Key()}).Select(g => {Group(scope, "g.Key", "g")})")),
        (1, scope => Sured(scope, $".GroupBy({scope.Key()}, (key, g) => {Group(scope, "key", "g")})")),
        (1, scope => Sured(scope, $".GroupBy({scope.Key()}, {scope.Map(RandomChainType.Int)}, "
            + $"(key, g) => {Group(scope, "key", "g")})")),
        (1, scope => $".GroupBy({scope.Key()}).SelectMany(g => g)"),
        (1, scope => Sured(scope, Joined(scope, "Join"))),
        (1, scope => Sured(scope, Joined(scope, "LeftJoin"))),
        (1, scope => Sured(scope, Joined(scope, "RightJoin"))),
        (1, scope => Sured(scope, GroupJoined(scope))),
    ];

    private static string Size(RandomChainScope scope) => scope.Pick("0", "1", "2", "3", "7", "100", "k");

    private static string Make(RandomChainScope scope) => scope.Type.Sure().Make;

    private static string Both(string left, string right) => $"Log.Code({left}) * 3 + Log.Code({right})";

    private static string Sured(RandomChainScope scope, string text)
    {
        scope.Type = scope.Type.Sure();
        return text;
    }

    private static string Held(RandomChainScope scope)
    {
        scope.Seconds.Add(scope.Type);
        return scope.Pick("Array", "List", "Seq");
    }

    private static string Zip(RandomChainScope scope) => $".Zip({scope.Second()}, "
        + $"(a, b) => {Make(scope)}(Log.Map({scope.Id}, {Both("a", "b")}, 1, 0)))";

    private static string Fanned(RandomChainScope scope)
    {
        var held = $"Second<{scope.Type.Name}>.{Held(scope)}";
        return $"x => Log.Test({scope.Id}, {scope.Code("x")}, {scope.Next(3) + 1}) ? {held} : "
            + $"(IEnumerable<{scope.Type.Name}>)Array.Empty<{scope.Type.Name}>()";
    }

    private static string Group(RandomChainScope scope, string key, string group) =>
        $"{Make(scope)}({key} * 100 + Mk.Total({group}))";

    private static string Joined(RandomChainScope scope, string name)
    {
        var inner = scope.Second();
        var keys = $"{scope.Key()}, {scope.Key()}";
        return $".{name}({inner}, {keys}, (x, y) => {Make(scope)}({Both("x", "y")}))";
    }

    private static string GroupJoined(RandomChainScope scope) =>
        $".GroupJoin({scope.Second()}, {scope.Key()}, {scope.Key()}, "
        + $"(x, g) => {Make(scope)}(Log.Code(x) * 3 + Mk.Total(g)))";
}
