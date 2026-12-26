namespace LinqLite.Integration.Tests;

// The arguments of one call of a random chain, every one drawn from the call's own seed, so that a shorter chain
// writes the calls it keeps as they were.
internal sealed class RandomChainScope(int seed, int id, RandomChainType type, bool captures)
{
    private readonly Random random = new(seed);

    public RandomChainType Type { get; set; } = type;

    public List<RandomChainType> Seconds { get; } = [];

    public int Id => id;

    public int Next(int limit) => random.Next(limit);

    public bool Chance(int one) => random.Next(one) == 0;

    public T Pick<T>(params T[] all) => all[random.Next(all.Length)];

    public string Code(string name) => captures && Chance(3) ? $"Log.Code({name}) + k" : $"Log.Code({name})";

    // Now and then the delegate is null, which the call refuses with its parameter's name.
    public string Lambda(string types, string text) => Chance(60) ? $"(Func<{types}>)null!" : text;

    public string Predicate() =>
        Lambda($"{Type.Name}, bool", $"x => Log.Test({id}, {Code("x")}, {random.Next(1, 5)})");

    public string Indexed() =>
        Lambda($"{Type.Name}, int, bool", $"(x, i) => Log.Test({id}, {Code("x")} + i, {random.Next(1, 5)})");

    public string Key() =>
        Lambda($"{Type.Name}, int", $"x => Log.Map({id}, {Code("x")}, 1, 0) % {random.Next(2, 6)}");

    public string Map(RandomChainType to) => Lambda($"{Type.Name}, {to.Name}",
        $"x => {to.Make}(Log.Map({id}, {Code("x")}, {random.Next(1, 3)}, {random.Next(-2, 3)}))");

    public string IndexedMap(RandomChainType to) => Lambda($"{Type.Name}, int, {to.Name}",
        $"(x, i) => {to.Make}(Log.Map({id}, {Code("x")}, 3, i))");

    public string Value() => $"{Type.Make}({random.Next(-4, 9)})";

    public string Count() => Pick("-1", "0", "1", "2", "3", "5", "7", "9", "99", "100", "101", "k", "n", "n - 1",
        "int.MaxValue");

    // The other sequence of a call that reads two: a held one, a user-written one, a generated one or null.
    public string Second(RandomChainType of)
    {
        Seconds.Add(of);
        var held = $"Second<{of.Name}>.";
        return random.Next(16) switch
        {
            < 4 => held + "Array",
            < 8 => held + "List",
            < 11 => held + "Seq",
            < 13 => $"Array.Empty<{of.Name}>()",
            13 => $"Enumerable.Repeat({of.Make}(3), 2)",
            14 when of == RandomChainType.Int => "Enumerable.Range(2, 4)",
            14 => held + "Seq",
            _ => Chance(2) ? $"(IEnumerable<{of.Name}>)null!" : held + "Array",
        };
    }

    public string Second() => Second(Type);

    public string Comparer() => Chance(3) ? $", new Eq<{Type.Name}>(v => Log.Code(v))" : string.Empty;
}
