using LinqLite.Build;
using Xunit;

namespace LinqLite.Integration.Tests;

// Range and Repeat of a query chain, as its root or an operand, are System.Linq's own calls until the step (LINQ-606).
public sealed class QueryGeneratedRootTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        public static class Program
        {
            private static readonly int[] a = { 1, 2, 3, 4 };

            private static bool P(int x) { Console.WriteLine("p" + x); return x % 2 == 1; }

            private static int F(int x) { Console.WriteLine("f" + x); return x * 3; }

            private static int N(int value) { Console.WriteLine("n" + value); return value; }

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

    private static readonly string[] Terminals = ["Sum()", "Count()", "ToList()", "ToArray()", "First()"];

    private static readonly Dictionary<string, string> Rewriting = new()
    {
        ["LinqLiteEnabled"] = "true",
        ["LinqLiteEmbedded"] = "false",
        ["LinqLiteQueryRewrite"] = "true",
    };

    // A root of each kind, with its failures, and an operand of each kind behind a query.
    public static TheoryData<string> Queries =>
    [
        "from x in Enumerable.Range(N(1), N(4)) select F(x)",
        "from x in Enumerable.Range(N(1), N(4)) where P(x) select F(x)",
        "from x in Enumerable.Range(N(1), N(0)) where P(x) select x",
        "from x in Enumerable.Range(N(1), N(-1)) where P(x) select x",
        "from x in Enumerable.Range(N(int.MaxValue), N(2)) select F(x)",
        "from x in Enumerable.Repeat(N(3), N(2)) where P(x) select F(x)",
        "from x in Enumerable.Repeat(N(3), N(-1)) select F(x)",
        "(from x in a where P(x) select x).Concat(Enumerable.Range(N(5), N(3)))",
        "(from x in a where P(x) select x).Concat(Enumerable.Range(N(5), N(-1)))",
        "(from x in a where P(x) select x).Concat(Enumerable.Repeat(N(7), N(2)))",
    ];

    [Theory]
    [MemberData(nameof(Queries))]
    public void AnUnpatchedQueryOverAGeneratedSourceAnswersAsSystemLinqDoes(string query)
    {
        var program = Calling(query);

        Parity.AssertSame(Harness.Classic(program), Harness.Run(program, Rewriting));
    }

    [Theory]
    [MemberData(nameof(Queries))]
    public void APatchedQueryOverAGeneratedSourceAnswersAsSystemLinqDoes(string query)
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
        var source = query.StartsWith("from ", StringComparison.Ordinal) ? "(" + query + ")" : query;
        var calls = Terminals.Select(terminal => "        Try(() => " + source + "." + terminal + ");");
        return Program.Replace("CALLS", string.Join('\n', calls), StringComparison.Ordinal);
    }
}
