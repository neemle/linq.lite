using Xunit;

namespace LinqLite.Integration.Tests;

// A Select first over a collection interface asks at run time what the source is, also for a tuple element (LINQ-646).
public sealed class TupleInterfaceRootTests
{
    private const string Chains = """
        Console.WriteLine(s.Select(x => KEY).Count());
        Console.WriteLine(s.Select(x => KEY).First());
        Console.WriteLine(s.Select(x => KEY).Last());
        Console.WriteLine(s.Select(x => KEY).Max());
        Console.WriteLine(string.Join(",", s.Select(x => KEY).ToArray()));
        Console.WriteLine(s.Select(x => KEY).MinBy(v => v));
        Console.WriteLine(s.Select(x => KEY).MaxBy(v => v));
        Console.WriteLine(s.Select(x => KEY).Max(Comparer<int>.Default));
        Console.WriteLine(s.Select(x => KEY).Contains(2, EqualityComparer<int>.Default));
        """;

    private const int Links = 2 * 9;

    public static TheoryData<string> Interfaces =>
        new(["IList", "IReadOnlyList", "ICollection", "IReadOnlyCollection"]);

    [Theory]
    [MemberData(nameof(Interfaces))]
    public void ASelectOverATupleElementIsGenerated(string type) =>
        AssertGenerated(type, "(int Id, string Name)", "x.Id", "(2, \"b\"), (1, \"a\")");

    [Theory]
    [MemberData(nameof(Interfaces))]
    public void ASelectOverAnArrayOfTuplesElementIsGenerated(string type) =>
        AssertGenerated(type, "(int, int)[]", "x[0].Item1", "new[] { (2, 3) }, new[] { (1, 4) }");

    [Theory]
    [MemberData(nameof(Interfaces))]
    public void ASelectOverANullableTupleElementIsGenerated(string type) =>
        AssertGenerated(type, "(int Id, string Name)?", "x?.Id ?? 2", "(3, \"b\"), null");

    // An array, a list and a collection that is neither take the three ways the generated code reads the source.
    private static void AssertGenerated(string type, string element, string key, string items)
    {
        var program = "using System;\nusing System.Collections.Generic;\nusing System.Collections.ObjectModel;\n"
            + "using System.Linq;\n\n"
            + "Run(new " + element + "[] { " + items + " });\n"
            + "Run(new List<" + element + "> { " + items + " });\n"
            + "Run(new Collection<" + element + "> { " + items + " });\n\n"
            + "static void Run(" + type + "<" + element + "> s)\n{\n"
            + Chains.Replace("KEY", key, StringComparison.Ordinal) + "\n}\n";

        var run = Parity.Intercepted(program);

        Assert.Equal(Links, Parity.InterceptorCount(run));
    }
}
