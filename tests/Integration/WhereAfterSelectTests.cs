using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class WhereAfterSelectTests
{
    private static readonly string[] Chains =
    [
        "a.Select(x => T.F(x)).Where(x => T.Q(x)).Count()",
        "a.Select(x => T.F(x)).Where(x => T.Q(x)).Sum()",
        "string.Join(\",\", a.Select(x => T.F(x)).Where(x => T.Q(x)).ToList())",
        "a.Where(x => T.P(x)).Select(x => T.F(x)).Where(x => T.Q(x)).Count()",
        "string.Join(\",\", a.Select(x => T.F(x)).Where(x => T.Q(x)).Where(x => T.R(x)).ToList())",
        "a.Select(x => T.F(x)).Where(x => T.Q(x)).Select(x => T.G(x)).Sum()",
        "string.Join(\",\", a.Where(x => T.P(x)).Select(x => T.F(x)).Where(x => T.Q(x)).Select(x => T.G(x)).ToList())",
        "a.Select(x => T.F(x)).Select(x => T.G(x)).Where(x => T.Q(x)).Count()",
    ];

    private static readonly string[] Modes = ["none", "selector throws", "predicate throws"];

    public static TheoryData<bool, int, int, int> Cases
    {
        get
        {
            var data = new TheoryData<bool, int, int, int>();
            foreach (var overList in new[] { false, true })
            {
                for (var chain = 0; chain < Chains.Length; chain++)
                {
                    foreach (var length in new[] { 0, 1, 5 })
                    {
                        for (var mode = 0; mode < Modes.Length; mode++)
                        {
                            data.Add(overList, chain, length, mode);
                        }
                    }
                }
            }

            return data;
        }
    }

    private static string Source(bool overList, int chain, int length, int mode)
    {
        var values = string.Join(", ", Enumerable.Range(1, length));
        var declaration = overList ? "List<int> a = new() { " + values + " };" : "int[] a = { " + values + " };";
        return "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n"
            + declaration + "\n"
            + "try { Console.WriteLine(" + Chains[chain] + "); }\n"
            + "catch (InvalidOperationException e) { Console.WriteLine(\"threw \" + e.Message); }\n\n"
            + Tracing(mode);
    }

    private const string Helpers = """
            public static bool P(int x) { Console.WriteLine("p" + x); return x != 2; }
            public static bool Q(int x)
            {
                Console.WriteLine("q" + x);
                if (Mode == 2 && x == 9) throw new InvalidOperationException("q9");
                return x > 3;
            }

            public static bool R(int x) { Console.WriteLine("r" + x); return x % 2 == 1; }
            public static int F(int x)
            {
                Console.WriteLine("f" + x);
                if (Mode == 1 && x == 3) throw new InvalidOperationException("f3");
                return x * 3;
            }
            public static int G(int x) { Console.WriteLine("g" + x); return x + 1; }
        }
        """;

    private static string Tracing(int mode) => """
        static class T
        {
        """ + "    private const int Mode = " + mode + ";\n" + Helpers;

    [Theory]
    [MemberData(nameof(Cases))]
    public void TheLambdasRunInTheOrderOfSystemLinqAndAThrowSurfacesAtTheSameCall(
        bool overList,
        int chain,
        int length,
        int mode)
    {
        var result = Parity.Intercepted(Source(overList, chain, length, mode));

        Assert.Null(result.Failure);
        var threw = result.Output.Contains("threw", StringComparison.Ordinal);
        Assert.Equal(length >= 3 && (mode == 1 || (mode == 2 && chain != 7)), threw);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheSelectorOfTheSourceRunsBeforeThePredicateForEveryElementAndCountStillRunsIt(bool overList)
    {
        var result = Parity.Intercepted(Source(overList, 0, 3, 0));

        var expected = new[] { "f1", "q3", "f2", "q6", "f3", "q9", "2" };
        Assert.Equal(expected, result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CountOverAWhereSelectThenWhereRunsEachLambdaOnTheElementsTheLinksBeforeItLetThrough(bool overList)
    {
        var result = Parity.Intercepted(Source(overList, 3, 3, 0));

        var expected = new[] { "p1", "f1", "q3", "p2", "p3", "f3", "q9", "1" };
        Assert.Equal(expected, result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
    }
}
