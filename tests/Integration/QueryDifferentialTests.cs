using LinqLite.Build;
using Xunit;

namespace LinqLite.Integration.Tests;

// The generated code of a query after the patch step answers as System.Linq does, terminal by terminal.
public sealed class QueryDifferentialTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        public static class Program
        {
            private static readonly int[] a = { 1, 2, 3, 4, 5 };
            private static readonly List<int> list = new() { 5, 4, 3, 2, 1, 0 };
            private static readonly int[] one = { 3 };
            private static readonly int[] none = Array.Empty<int>();
            private static readonly int[] missing = null!;
            private static readonly List<int> gone = null!;

            private static bool P(int x) { Console.WriteLine("p" + x); return x % 2 == 1; }

            private static bool Q(int x) { Console.WriteLine("q" + x); return x > 1; }

            private static int F(int x)
            {
                Console.WriteLine("f" + x);
                return x == 4 ? throw new FormatException() : x * 3;
            }

            private static void Try(Func<object?> call)
            {
                try
                {
                    var result = call();
                    Console.WriteLine(result is System.Collections.IEnumerable all
                        ? result.GetType().Name + ":" + string.Join(",", all.Cast<object>())
                        : result?.ToString() ?? "null");
                }
                catch (Exception e)
                {
                    Console.WriteLine(e.GetType().Name + " " + (e as ArgumentException)?.ParamName);
                }
            }

            public static void Main()
            {
        CALLS
            }
        }
        """;

    private static readonly string[] Sources = ["a", "list", "one", "none", "missing", "gone"];

    private static readonly string[] Terminals =
    [
        "Count()", "Count(y => Q(y))", "Sum()", "Min()", "Max()", "Any()", "Any(y => Q(y))", "All(y => Q(y))",
        "First()", "First(y => Q(y))", "FirstOrDefault()", "Last()", "LastOrDefault()", "Single()", "SingleOrDefault()",
        "ElementAt(1)", "ElementAtOrDefault(9)", "Contains(9)", "ToList()", "ToArray()",
        "Aggregate((l, r) => (l * 31) + r)", "Aggregate(7, (s, y) => (s * 31) + y)",
    ];

    private static readonly Dictionary<string, string> Rewriting = new()
    {
        ["LinqLiteEnabled"] = "true",
        ["LinqLiteEmbedded"] = "false",
        ["LinqLiteQueryRewrite"] = "true",
    };

    // Clause links alone, and method links before and after them.
    public static TheoryData<string> Queries =>
    [
        "from x in SOURCE where P(x) select x",
        "from x in SOURCE select F(x)",
        "from x in SOURCE where P(x) select F(x)",
        "from x in SOURCE where Q(x) where P(x) select x",
        "from x in SOURCE select F(x) into y where P(y) select y",
        "from x in SOURCE.Where(y => Q(y)) where P(x) select x",
        "from x in SOURCE.Skip(1) select F(x)",
        "(from x in SOURCE where P(x) select x).Select(y => F(y))",
        "(from x in SOURCE.Select(y => F(y)) where P(x) select x).Take(2)",
    ];

    [Theory]
    [MemberData(nameof(Queries))]
    public void AnUnpatchedQueryAnswersFailsAndCallsItsLambdasAsSystemLinqDoes(string query)
    {
        var program = Calling(query);

        Parity.AssertSame(Harness.Classic(program), Harness.Run(program, Rewriting));
    }

    // The other roots a query stands over; the generator takes each, so each runs through its gates (LINQ-591).
    [Theory]
    [InlineData("new HashSet<int> { 1, 2, 3, 4, 5 }")]
    [InlineData("new HashSet<int>()")]
    [InlineData("new Queue<int>(a)")]
    [InlineData("((ICollection<int>)list)")]
    [InlineData("((IList<int>)a)")]
    [InlineData("((IReadOnlyList<int>)list)")]
    public void AnUnpatchedQueryOverAnotherRootAnswersAsSystemLinqDoes(string source)
    {
        var calls = from query in Queries
                    from terminal in Terminals
                    select Call(query.Data, source, terminal);
        var program = Program.Replace("CALLS", string.Join('\n', calls), StringComparison.Ordinal);

        var taken = Harness.Generate(program, Rewriting);

        Assert.Contains(taken.Sources, text => text.Contains("QueryGateAttribute(", StringComparison.Ordinal));
        Parity.AssertSame(Harness.Classic(program), Harness.Run(program, Rewriting));
    }

    [Theory]
    [MemberData(nameof(Queries))]
    public void APatchedQueryAnswersFailsAndCallsItsLambdasAsSystemLinqDoes(string query)
    {
        var program = Calling(query);
        var run = Harness.Generate(program, Rewriting);
        var (image, symbols) = QuerySites.Emitted(run.Output);

        var patched = CallPatcher.Patch(image, symbols);

        Assert.NotEmpty(patched.Chains);
        Assert.All(patched.Chains, chain => Assert.Null(chain.Reason));
        var classic = Harness.Classic(program);
        var written = ProgramRunner.Run(new MemoryStream(patched.Image));
        Assert.Equal(classic.Output, written.Output);
        Assert.Equal(classic.Failure, written.Failure);
    }

    private static string Calling(string query)
    {
        var calls = from source in Sources
                    from terminal in Terminals
                    select Call(query, source, terminal);
        return Program.Replace("CALLS", string.Join('\n', calls), StringComparison.Ordinal);
    }

    private static string Call(string query, string source, string terminal)
    {
        var chain = query.StartsWith("from ", StringComparison.Ordinal) ? "(" + query + ")" : query;
        return "        Try(() => " + chain.Replace("SOURCE", source, StringComparison.Ordinal) + "." + terminal + ");";
    }
}
