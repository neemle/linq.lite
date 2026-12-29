using Xunit;

namespace LinqLite.Integration.Tests;

// Throwing calls over element types no generated file can write, over T[] and List<T>: bytes and frames.
public sealed class CarriedThrowTests
{
    private const string Raise = "Calls.Hit(1) == 3 ? throw new InvalidOperationException(\"boom\") : ";

    private static readonly (string Name, string Root, string Call, string Classic, int Links)[] Calls =
    [
        ("no First", "rows", "@.Where(x => Calls.Hit(0) < 0).First()",
            "Enumerable.First(Enumerable.Where(@, x => Calls.Hit(0) < 0))", 2),
        ("throwing Count", "rows", "@.Where(x => " + Raise + "true).Count()",
            "Enumerable.Count(Enumerable.Where(@, x => " + Raise + "true))", 2),
        ("throwing ToList", "rows", "@.Skip(1).Where(x => " + Raise + "true).ToList()",
            "Enumerable.ToList(Enumerable.Where(Enumerable.Skip(@, 1), x => " + Raise + "true))", 3),
        ("no First selected", "numbers", "@.Select(x => new { W = x }).First(y => y.W < 0)",
            "Enumerable.First(Enumerable.Select(@, x => new { W = x }), y => y.W < 0)", 2),
        ("throwing selected ToList", "numbers", "@.Select(x => new { W = " + Raise + "x }).ToList()",
            "Enumerable.ToList(Enumerable.Select(@, x => new { W = " + Raise + "x }))", 2),
        ("no First hidden", "numbers", "@.Select(x => new { x }).Select(a => a.x).First(v => v < 0)",
            "Enumerable.First(Enumerable.Select(Enumerable.Select(@, x => new { x }), a => a.x), v => v < 0)", 3),
        ("throwing hidden ToArray", "numbers",
            "@.Select(x => new { x }).Select(a => " + Raise + "a.x).ToArray()",
            "Enumerable.ToArray(Enumerable.Select(Enumerable.Select(@, x => new { x }), a => " + Raise + "a.x))", 3),
    ];

    [Theory]
    [InlineData(false, "-p:Configuration=Release")]
    [InlineData(true, "-p:Configuration=Release")]
    [InlineData(false, "-p:Configuration=Debug")]
    [InlineData(true, "-p:Configuration=Debug")]
    public void NoThrowOverACarriedTypeCostsMoreThanTheSameSystemLinqCall(bool list, string configuration)
    {
        // The last call over an array is a frame above System.Linq in a Release build (LINQ-435): no row for it here.
        var over = !list && configuration.EndsWith("Release", StringComparison.Ordinal) ? Calls[..^1] : Calls;

        ThrowComparison.Holds(
            [.. over.Select(call => new ThrowRow(
                (list ? "list " : "array ") + call.Name,
                call.Links,
                Members(list, call.Root, call.Call, call.Classic)))],
            configuration);
    }

    private static string Members(bool list, string root, string call, string classic)
    {
        var source = list ? "new List<int>(Items())" : "Items()";
        var rows = "Array.ConvertAll(Items(), x => new { V = x })";
        var made = root == "numbers" ? source : list ? "Listed(" + rows + ")" : rows;
        return $$"""
            private static int[] Items() => new[] { 1, 2, 3, 4, 5 };

            private static List<T> Listed<T>(T[] items) => new(items);

            public static Probe Make()
            {
                var source = {{made}};
                return new Probe(
                    () => _ = {{call.Replace("@", "source", StringComparison.Ordinal)}},
                    () => _ = {{classic.Replace("@", "source", StringComparison.Ordinal)}});
            }

            """;
    }
}
