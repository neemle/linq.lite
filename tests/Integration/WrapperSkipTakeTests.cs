using Xunit;

namespace LinqLite.Integration.Tests;

// Skip and Take over Append, Prepend and Concat: the reference's skip-take asks the wrapper for a first, a last or a
// placed element and walks it for the rest, so the calls of the lambdas tell the two apart.
public sealed class WrapperSkipTakeTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var b = new[] { 7, 8 };
        var l = new List<int> { 9, 1 };
        foreach (var a in new[] { new[] { 1, 2, 3 }, new int[0], new[] { 4 } })
        {
            foreach (var n in new[] { COUNTS })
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

    // Each chain is written with every terminal, so one program holds one kind of source.
    private static readonly string[] Terminals =
    [
        ".Count()", ".Sum()", ".Any()", ".First()", ".FirstOrDefault()", ".Last()", ".LastOrDefault()",
        ".ElementAt(0)", ".ElementAt(n)", ".ElementAtOrDefault(3)", ".Contains(8)", ".Min()", ".Max()",
        ".Single()", ".SingleOrDefault()", ".Aggregate((s, x) => s * 10 + x)", ".Count(x => T.P(x))",
        ".Any(x => T.P(x))", ".All(x => T.P(x))", ".First(x => T.P(x))", ".Last(x => T.P(x))",
    ];

    private static readonly string[] Collections = [".ToList()", ".ToArray()"];

    [Theory]
    [InlineData("a.Concat(b).Skip(n)")]
    [InlineData("a.Concat(l).Take(n)")]
    [InlineData("a.Append(5).Prepend(6).Skip(n).Take(2)")]
    [InlineData("a.Select(x => T.F(x)).Append(5).Skip(n)")]
    [InlineData("a.Where(x => T.P(x)).Concat(l).Take(n)")]
    [InlineData("a.Concat(b).Where(x => T.P(x)).Skip(n)")]
    [InlineData("a.Concat(b).Select(x => T.F(x)).Skip(n)")]
    [InlineData("a.Append(5).Select(x => T.F(x)).Take(n)")]
    [InlineData("a.Concat(l).Where(x => T.P(x)).Select(x => T.F(x)).Skip(1).Take(n)")]
    [InlineData("a.Prepend(6).Take(n).Select(x => T.F(x))")]
    [InlineData("a.Skip(1).Append(5).Take(n)")]
    [InlineData("a.Concat(b).Skip(1).Skip(n).Take(n)")]
    [InlineData("a.Take(2).Concat(l).Skip(n).Take(2).Select(x => T.F(x))")]
    [InlineData("a.Concat(b).Skip(n).Select(x => T.F(x))")]
    [InlineData("a.Where(x => T.P(x)).Append(5).Skip(n).Select(x => T.F(x)).Select(x => T.F(x))")]
    [InlineData("a.Prepend(6).Select(x => T.F(x)).Skip(n).Select(x => T.F(x))")]
    [InlineData("a.Concat(l).Where(x => T.P(x)).Skip(n).Skip(1).Select(x => T.F(x))")]
    [InlineData("a.Concat(b).Take(n).Where(x => T.P(x))")]
    [InlineData("a.Prepend(6).Append(5).Skip(n).Where(x => T.P(x)).Select(x => T.F(x))")]
    [InlineData("a.Concat(l).Select(x => T.F(x)).Skip(1).Take(n).Where(x => T.P(x))")]
    [InlineData("a.Append(5).Skip(n).Where(x => T.P(x)).Take(2)")]
    [InlineData("a.Select((x, i) => T.F(x + i)).Append(5).Skip(n)")]
    [InlineData("a.Where((x, i) => T.P(x + i)).Concat(l).Take(n)")]
    [InlineData("a.Where((x, i) => T.P(x + i)).Prepend(6).Skip(1).Take(n).Select(x => T.F(x))")]
    public void EveryTerminalOverASkipTakenWrapperAnswersAsSystemLinqDoes(string chain) =>
        Parity.Intercepted(Program(chain, Terminals));

    [Theory]
    [InlineData("a.Concat(b).Skip(n)")]
    [InlineData("a.Concat(l).Take(n)")]
    [InlineData("a.Where(x => T.P(x)).Append(5).Skip(n)")]
    [InlineData("a.Where(x => T.P(x)).Concat(b).Take(n)")]
    [InlineData("a.Append(5).Select(x => T.F(x)).Take(n)")]
    [InlineData("a.Concat(l).Skip(n).Select(x => T.F(x))")]
    [InlineData("a.Prepend(6).Skip(1).Take(n).Where(x => T.P(x))")]
    [InlineData("a.Concat(b).Skip(n).Where(x => T.P(x)).Select(x => T.F(x))")]
    [InlineData("a.Select((x, i) => T.F(x + i)).Concat(l).Skip(n).Take(2)")]
    public void ACollectedSkipTakenWrapperHoldsWhatSystemLinqCollects(string chain) =>
        Parity.Intercepted(Program(chain, Collections));

    // Cuts that sum past the int range are a cut of a cut in System.Linq, which has no count to answer from and walks:
    // the calls show it. The library the program runs on decides, so CI runs this on .NET 10 and on .NET 11.
    [Theory]
    [InlineData("a.Select(x => T.F(x)).Append(5).Skip(n).Skip(int.MaxValue)")]
    [InlineData("a.Select(x => T.F(x)).Prepend(6).Skip(int.MaxValue).Skip(n)")]
    [InlineData("a.Select(x => T.F(x)).Concat(l).Skip(n).Skip(n).Skip(int.MaxValue)")]
    [InlineData("l.Select(x => T.F(x)).Append(5).Skip(1).Skip(n)")]
    [InlineData("a.Append(5).Select(x => T.F(x)).Skip(n).Skip(int.MaxValue)")]
    [InlineData("a.Select(x => T.F(x)).Append(5).Skip(n).Take(int.MaxValue)")]
    [InlineData("a.Select(x => T.F(x)).Concat(b).Skip(2).Take(int.MaxValue).Skip(n)")]
    [InlineData("a.Select(x => T.F(x)).Append(5).Skip(n).Take(2).Skip(int.MaxValue)")]
    [InlineData("a.Select(x => T.F(x)).Append(5).Skip(n).Take(int.MaxValue).Take(9)")]
    [InlineData("a.Select(x => T.F(x)).Append(5).Skip(n).Take(int.MaxValue).Take(2)")]
    [InlineData("a.Select(x => T.F(x)).Prepend(6).Skip(1).Skip(n).Take(int.MaxValue).Skip(1).Take(9)")]
    [InlineData("a.Select(x => T.F(x)).Concat(l).Skip(2).Take(int.MaxValue).Take(int.MaxValue).Take(n)")]
    [InlineData("a.Select(x => T.F(x)).Append(5).Skip(n).Take(int.MaxValue).Skip(int.MaxValue)")]
    [InlineData("a.Select(x => T.F(x)).Append(5).Skip(n).Take(int.MaxValue).Take(0)")]
    [InlineData("a.Select(x => T.F(x)).Append(5).Take(int.MaxValue).Skip(n).Take(int.MaxValue).Take(9)")]
    [InlineData("a.Select(x => T.F(x)).Append(5).Skip(n).Skip(-5).Take(int.MaxValue).Take(9)")]
    [InlineData("a.Select(x => T.F(x)).Append(5).Take(9).Skip(n)")]
    [InlineData("a.Append(5).Skip(n).Select(x => T.F(x)).Skip(1)")]
    [InlineData("a.Append(5).Skip(1).Select(x => T.F(x)).Take(n)")]
    public void TheLastOfACutPastTheIntRangeCallsWhatSystemLinqCalls(string chain) => Parity.Intercepted(Program(
        chain, [".Last()", ".LastOrDefault()"], "-1, 0, 1, 2, 4, 9, int.MaxValue - 1, int.MaxValue"));

    private static string Program(string chain, string[] terminals, string counts = "-1, 0, 1, 2, 4, 9")
    {
        var rows = terminals.Select(terminal => Collections.Contains(terminal)
            ? "            Row(() => string.Join(\",\", " + chain + terminal + "));"
            : "            Row(() => " + chain + terminal + ");");
        return Source.Replace("COUNTS", counts, StringComparison.Ordinal)
            .Replace("ROWS", string.Join("\n", rows), StringComparison.Ordinal);
    }
}
