using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class RootGenericTests
{
    private const string Repeat = "Enumerable.Repeat(x, n)";

    private const string Range = "Enumerable.Range(1, n)";

    private const string Mapped = Range + ".Select(i => i % 2 == 0 ? x : y)";

    private const string Tail = """


        static class G
        {
            public static void Each(string label, Func<int, object?>[] calls)
            {
                foreach (var count in new[] { -1, 0, 1, 2, 5, 5 })
                {
                    for (var at = 0; at < calls.Length; at++)
                    {
                        var call = calls[at];
                        T.Run(label + " " + at + " of " + count, () => Show(call(count)));
                    }
                }
            }

            private static string Show(object? value) => value is System.Collections.IEnumerable all and not string
                ? string.Join(",", all.Cast<object?>())
                : value + "";
        }

        """;

    public static TheoryData<string> Chains =>
    [
        Repeat + ".Count()", Repeat + ".Any()", Repeat + ".First()", Repeat + ".LastOrDefault()",
        Repeat + ".Single()", Repeat + ".ElementAt(1)", Repeat + ".Contains(x)", Repeat + ".Contains(y)",
        Repeat + ".ToList()", Repeat + ".ToArray()", Repeat + ".Last(v => T.Seen(\"last\", v is not null))",
        Repeat + ".Skip(1).Take(3).ToArray()", Repeat + ".Skip(3).Count()", Repeat + ".Take(1).First()",
        Repeat + ".Where(v => T.Seen(\"kept\", v is not null)).ToList()", Repeat + ".Where(v => true).Skip(1).Count()",
        Repeat + ".Skip(1).Where(v => true).Skip(1).Where(v => true).Take(2).ToList()",
        Repeat + ".Aggregate((left, v) => T.Seen(\"folded\", v))", Repeat + ".Aggregate(0, (sum, v) => sum + 1)",
        Repeat + ".Aggregate(y, (left, v) => v)", Repeat + ".Select(v => T.Seen(\"mapped\", v)).ToList()",
        Repeat + ".Select(v => 1).Sum()", Repeat + ".Select(v => v).Any()", Repeat + ".Select(v => v).Last()",
        Repeat + ".Where(v => true).Select(v => v).ToArray()", Repeat + ".Skip(1).Select(v => v).Take(2).ToList()",
        Repeat + ".Select(v => v).Skip(1).Where(v => true).Select(v => v).Count()",
        Repeat + ".Select(v => v).Skip(1).Aggregate(y, (left, v) => v)",
        Mapped + ".ToList()", Mapped + ".ToArray()", Mapped + ".Count()", Mapped + ".Any()", Mapped + ".First()",
        Mapped + ".Last()", Mapped + ".Single()", Mapped + ".ElementAtOrDefault(2)", Mapped + ".Contains(x)",
        Mapped + ".Skip(1).Take(2).ToList()", Mapped + ".Where(v => true).Skip(1).ToArray()",
        Mapped + ".Select(v => v).ToList()", Mapped + ".Aggregate(y, (left, v) => v)",
        Range + ".Skip(1).Select(i => i > 2 ? x : y).Take(2).ToList()",
        Range + ".Where(i => i > 1).Select(i => x).Count()",
        Range + ".Where(i => i > 1).Take(2).Select(i => x).ToList()",
        Range + ".Aggregate(x, (left, i) => i > 1 ? y : left)", Range + ".Take(3).Aggregate(x, (left, i) => y)",
        Range + ".Where(i => i > 1).Aggregate(x, (left, i) => y)",
        // Min and Max of a bare or windowed Repeat of a V are refused at closed sites too, so they are not here.
        Repeat + ".Select(v => v).Min()", Repeat + ".Select(v => v).Max()", Repeat + ".Where(v => true).Min()",
        Repeat + ".Where(v => true).Max()", Repeat + ".Select(v => n).Min()", Repeat + ".Select(v => n).Max()",
        Mapped + ".Min()", Mapped + ".Max()", Mapped + ".Where(v => true).Min()",
        Mapped + ".Skip(1).Take(2).Max()", Range + ".Select(i => i % 2 == 0 ? y : x).Where(v => false).Min()",
    ];

    [Theory]
    [MemberData(nameof(Chains))]
    public void AChainOverAGeneratedRootAtAGenericSiteIsInterceptedForEveryInstantiation(string chain)
    {
        var source = Program(chain);
        var run = Harness.Report(source);

        Parity.AssertIntercepted(Harness.Classic(source), run.Result);
        var entry = Assert.Single(
            ReportReader.Chains(run.Report),
            entry => !entry.Chain.StartsWith("Cast", StringComparison.Ordinal));
        Assert.Equal(ReportDescriptors.InterceptedId, entry.Id);
        Assert.Equal(entry.Chain.Split('.').Length + 1, Parity.InterceptorCount(run.Result));
    }

    [Theory]
    [InlineData(Repeat + ".Where(fails ? null! : (Func<V, bool>)(v => true)).Count()")]
    [InlineData(Repeat + ".Select(fails ? null! : (Func<V, V>)(v => v)).Count()")]
    [InlineData(Repeat + ".Select(v => v).Select(fails ? null! : (Func<V, V>)(v => v)).Count()")]
    [InlineData(Repeat + ".Select(v => fails ? throw new InvalidCastException() : v).Skip(1).ToList().Count")]
    [InlineData(Range + ".Select(fails ? null! : (Func<int, V>)(i => x)).Count()")]
    [InlineData(Range + ".Select(i => x).Where(fails ? null! : (Func<V, bool>)(v => true)).Count()")]
    [InlineData(Range + ".Select(i => fails ? throw new InvalidCastException() : x).ToList().Count")]
    [InlineData(Range + ".Where(i => i > 0).Select(i => fails ? throw new InvalidCastException() : x).Count()")]
    public void ANullDelegateOrAThrowingLambdaLeavesTheGenericSiteWorking(string chain) =>
        Parity.Intercepted(RootPrograms.Of("""
            for (var round = 0; round < 6; round++)
            {
                var fails = round % 2 == 0;
                T.Run("number" + round, () => Site<int>(3, 4, fails));
                T.Run("text" + round, () => Site<string>("a", 4, fails));
            }

            static int Site<V>(V x, int n, bool fails) =>
            """ + " " + chain + ";\n"));

    [Fact]
    public void ANestedUseOfOneGenericSiteKeepsBothChains() => Parity.Intercepted(RootPrograms.Of("""
        Console.WriteLine(Down(3, "a") + Down(2, 7));
        static int Down<V>(int depth, V x) => depth == 0
            ? 1
            : Enumerable.Range(0, 3).Select(i => i == 0 ? Down(depth - 1, x) : i).Select(i => (i, x).i).Sum()
                + Enumerable.Repeat(x, 2).Where(v => Down(depth - 1, v) > 0).Count();
        """));

    private static string Program(string chain) => RootPrograms.Of(
        "G.Each(\"number\", Calls(3, 4)); G.Each(\"text\", Calls(\"a\", \"b\"));\n"
        + "G.Each(\"none\", Calls<string?>(null, \"b\"));\n"
        + "G.Each(\"wide\", Calls(3L, 4L)); G.Each(\"maybe\", Calls<int?>(null, 1));\n"
        + "static Func<int, object?>[] Calls<V>(V x, V y) => [n => " + chain + "];") + Tail;
}
