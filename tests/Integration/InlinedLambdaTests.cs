using LinqLite.Integration.Tests;
using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration;

// SPIKE: a body written into the loop answers as the delegate does; what cannot be written keeps the call.
public sealed class InlinedLambdaTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        public sealed class Row { public int Value; public string Name { get; set; } = "a"; }

        public static class Program
        {
            private static int _hidden = 3;

            private static void Run(string label, Func<object> query)
            {
                try { Console.WriteLine(label + " " + query()); }
                catch (Exception error) { Console.WriteLine(label + " " + error.GetType().Name); }
            }

            public static void Main()
            {
                const int Limit = 3;
                int[] numbers = [1, 2, 3, 4, 5];
                var list = new List<int> { 7, 0, 9 };
                Row[] rows = [new Row { Value = 4 }, new Row { Value = 6, Name = "bb" }];
                var captured = numbers.Length;

                Run("where", () => numbers.Where(x => x > Limit).Count());
                Run("select", () => numbers.Select(x => x * 2 + 1).Sum());
                Run("both", () => string.Join(",", numbers.Where(x => x % 2 == 1).Select(x => (long)x * x).ToArray()));
                Run("list", () => string.Join(
                    ",", list.Where(x => x != 0).Select(x => x > 8 ? "big" : "small").ToList()));
                Run("divide", () => list.Select(x => 100 / x).Sum());
                Run("checked", () => { checked { return numbers.Select(x => x * 1000000000).ToArray().Length; } });
                Run("unchecked", () => numbers.Select(x => x * 1000000000).ToArray()[4]);
                Run("member", () => rows.Where(r => r.Value > 4).Select(r => r.Name.Length).Sum());
                Run("null", () => new Row[] { null! }.Select(r => r.Value).Sum());
                Run("discard", () => list.Select(x => 100 / x).Count());
                Run("concat", () => string.Join(",", numbers.Select(x => "v" + x).ToArray()));
                Run("captured", () => numbers.Where(x => x < captured).Count());
                Run("private", () => numbers.Where(x => x < _hidden).Count());
                Run("call", () => numbers.Where(x => Math.Abs(x) > 1).Count());
            }
        }
        """;

    private static readonly Dictionary<string, string> Inlining = new()
    {
        ["LinqLiteEnabled"] = "true",
        ["LinqLiteEmbedded"] = "false",
        ["LinqLiteInlineLambdas"] = "true",
    };

    [Fact]
    public void AnInlinedBodyAnswersAsTheDelegateDoes()
    {
        var run = Harness.Run(Source, Inlining, OptimizationLevel.Release);
        var generated = string.Concat(run.GeneratedSources);

        Parity.AssertIntercepted(Harness.Classic(Source), run);
        Assert.Contains("var inlined0 = item;", generated, StringComparison.Ordinal);
        Assert.Contains("checked((inlined0) * (unchecked((int)(1000000000))))", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void ADebugBuildKeepsTheDelegateCall()
    {
        var run = Harness.Run(Source, Inlining, OptimizationLevel.Debug);

        Assert.DoesNotContain("inlined0", string.Concat(run.GeneratedSources), StringComparison.Ordinal);
    }
}
