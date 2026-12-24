using Xunit;

namespace LinqLite.Integration.Tests;

// Concat of an empty array hands on the other side, so every later link and the terminal answer as the chain without
// it: the calls of the lambdas tell that chain from a walk over an empty part.
public sealed class EmptyOperandChoiceTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var l2 = new List<int> { 9, 1 };
        foreach (var a in new[] { new[] { 1, 2, 3 }, new int[0], new[] { 4 } })
        {
            var l = new List<int>(a);
            foreach (var none in new[] { new int[0], new[] { 8 } })
            {
        ROWS
            }
        }

        static void Row(Func<object?> go)
        {
            try { Console.Write(go()); }
            catch (Exception e) { Console.Write(e.GetType().Name); }
            Console.WriteLine(" " + T.Taken());
        }

        static class T
        {
            private static string s_calls = "";
            public static bool P(int x) { s_calls += "p" + x; return x > 1; }
            public static int F(int x) { s_calls += "f" + x; return x * 2; }
            public static string Taken() { var calls = s_calls; s_calls = ""; return calls; }
        }
        """;

    private static readonly string[] Terminals =
    [
        ".Count()", ".Sum()", ".Any()", ".First()", ".FirstOrDefault()", ".Last()", ".LastOrDefault()",
        ".ElementAt(0)", ".ElementAt(2)", ".ElementAtOrDefault(3)", ".Contains(8)", ".Min()", ".Max()",
        ".Single()", ".SingleOrDefault()", ".Aggregate((s, x) => s * 10 + x)", ".Count(x => T.P(x))",
        ".Any(x => T.P(x))", ".All(x => T.P(x))", ".First(x => T.P(x))", ".Last(x => T.P(x))",
    ];

    private static readonly string[] Collections = [".ToList()", ".ToArray()"];

    [Theory]
    [InlineData("l.Append(5).Concat(none)")]
    [InlineData("l.Concat(none).Select(x => T.F(x))")]
    [InlineData("a.Concat(none).Skip(1).Where(x => T.P(x))")]
    [InlineData("l.Append(5).Concat(none).Select(x => T.F(x))")]
    [InlineData("a.Where(x => T.P(x)).Concat(none).Where(x => T.P(x))")]
    [InlineData("a.Select(x => T.F(x)).Concat(none).Append(7)")]
    [InlineData("a.Where(x => T.P(x)).Concat(none).Concat(l2)")]
    [InlineData("l.Concat(l2).Concat(none).Select(x => T.F(x))")]
    [InlineData("a.Select(x => T.F(x)).Concat(none).Skip(1)")]
    [InlineData("l.Append(5).Concat(none).Take(2)")]
    [InlineData("a.Where(x => T.P(x)).Concat(none).Skip(1).Take(2).Select(x => T.F(x))")]
    public void EveryTerminalOverAnEmptyArrayOperandAnswersAsSystemLinqDoes(string chain) =>
        Parity.Intercepted(Program(chain, Terminals));

    [Theory]
    [InlineData("l.Select(x => T.F(x)).Concat(none)")]
    [InlineData("l.Concat(none).Select(x => T.F(x))")]
    [InlineData("l.Where(x => T.P(x)).Concat(none)")]
    [InlineData("l.Append(5).Concat(none).Select(x => T.F(x))")]
    [InlineData("a.Select(x => T.F(x)).Concat(none).Where(x => T.P(x))")]
    [InlineData("a.Select(x => T.F(x)).Concat(none).Skip(1)")]
    public void ACollectedChainOverAnEmptyArrayOperandHoldsWhatSystemLinqCollects(string chain) =>
        Parity.Intercepted(Program(chain, Collections));

    private static string Program(string chain, string[] terminals)
    {
        var rows = terminals.Select(terminal => Collections.Contains(terminal)
            ? "        Row(() => string.Join(\",\", " + chain + terminal + "));"
            : "        Row(() => " + chain + terminal + ");");
        return Source.Replace("ROWS", string.Join("\n", rows), StringComparison.Ordinal);
    }
}
