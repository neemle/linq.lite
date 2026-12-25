using Xunit;

namespace LinqLite.Integration.Tests;

// A program of one statement per chain: each prints its answer or its exception after the lambdas it ran.
internal static class LaterOperatorPrograms
{
    public static string Wrap(IEnumerable<string> chains, string locals = "") =>
        """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] a = { 1, 2, 3, 4, 5, 2, 1 };
        int[] none = Array.Empty<int>();
        int[] fresh = new int[0];
        List<int> l = new() { 1, 2, 3, 4, 5, 2, 1 };
        List<int> ln = new();
        Func<int, bool> p = x => { Console.Write("p" + x + " "); return x % 2 == 1; };
        Func<int, bool> q = x => { Console.Write("q" + x + " "); return x < 4; };
        Func<int, int> f = x => { Console.Write("f" + x + " "); return x * 3; };
        Func<int, bool> boom = x => x == 3 ? throw new InvalidOperationException("boom") : true;

        """
        + locals
        + string.Concat(chains.Select((chain, number) =>
            "try { Console.WriteLine(\"" + number + ":\" + S.Text(" + chain + ")); }\n"
            + "catch (Exception e) { Console.WriteLine(\"" + number
            + "!\" + e.GetType().Name + (e is ArgumentException g ? g.ParamName : \"\")); }\n"))
        + """

        static class S
        {
            public static string Text(object? value) => value switch
            {
                null => "null",
                System.Collections.IList list when value.GetType().GetProperty("Capacity") is { } capacity =>
                    "L" + capacity.GetValue(value) + "[" + string.Join(",", list.Cast<object>().Select(Item)) + "]",
                string text => text,
                System.Collections.IEnumerable all =>
                    Key(all) + "[" + string.Join(",", all.Cast<object>().Select(Text)) + "]",
                _ => value.ToString() ?? "",
            };

            // A grouping's ToString names its type, which a generated grouping cannot share: its elements are compared.
            private static object Item(object item) =>
                item is System.Collections.IEnumerable && Key(item) != "" ? Text(item) : item;

            private static string Key(object value) =>
                value.GetType().GetProperty("Key") is { } key ? Text(key.GetValue(value)) + "=" : "";
        }

        """;

    public static IReadOnlyList<string> Terminals { get; } =
    [
        ".Count()", ".Count(q)", ".Sum()", ".Min()", ".Max()", ".Any()", ".Any(q)", ".All(q)", ".First()",
        ".First(q)", ".FirstOrDefault()", ".FirstOrDefault(q)", ".Last()", ".Last(q)", ".LastOrDefault()",
        ".Single()", ".SingleOrDefault()", ".Single(q)", ".ElementAt(1)", ".ElementAtOrDefault(9)",
        ".ElementAt(-1)", ".Contains(2)", ".ToList()", ".ToArray()", ".Aggregate((s, x) => s * 7 + x)",
        ".Aggregate(1, (s, x) => s * 7 + x)", ".Aggregate(1, (s, x) => s * 7 + x, s => s + 1)",
    ];

    public static void AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(string source, string operatorName)
    {
        var run = Harness.Report(source);
        var chains = ReportReader.Chains(run.Report)
            .Where(chain => chain.Chain.Contains(operatorName, StringComparison.Ordinal))
            .ToList();

        Assert.NotEmpty(chains);
        Assert.All(chains, chain => Assert.Equal("Intercepted", chain.Outcome));
        Parity.AssertIntercepted(Harness.Classic(source), run.Result);
    }
}
