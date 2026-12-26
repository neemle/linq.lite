using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

// Take and Skip before and after Distinct, Union, Except, Intersect and their By forms: a window below the set link
// limits what it walks, and a Skip that counts nothing leaves the terminal of the set link itself.
public sealed class SetLinkPartitionTests
{
    private const string Head = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] a = [5, 2, 8, 2, 5, 3, 9, 1, 8, 4];
        var list = new List<int>(a);
        int[] other = [2, 9, 7];
        var log = new System.Text.StringBuilder();
        Func<int, int> f = x => { log.Append('f').Append(x); return x % 4; };

        void Run(string name, Func<int, int, int, string> go)
        {
            var written = new System.Text.StringBuilder(name);
            foreach (var m in new[] { -1, 0, 1, 6, 20 })
            foreach (var n in new[] { -1, 0, 1, 3, 20 })
            foreach (var i in new[] { -1, 0, 3 })
            {
                log.Clear();
                string outcome;
                try { outcome = go(m, n, i); }
                catch (Exception e) { outcome = e.GetType().Name + (e as ArgumentException)?.ParamName; }
                written.Append(' ').Append(outcome).Append(':').Append(log);
            }

            Console.WriteLine(written);
        }

        """;

    private static readonly string[] Links =
    [
        "Distinct()", "Union(other)", "Except(other)", "Intersect(other)", "DistinctBy(f)", "UnionBy(other, f)",
        "ExceptBy(other, f)", "IntersectBy(other, f)", "Distinct().Select(f)", "Select(f).Distinct()",
        "Distinct().Where(x => x > 1)",
    ];

    private static readonly string[] Terminals =
    [
        "First()", "FirstOrDefault()", "Last()", "LastOrDefault()", "ElementAt(i)", "ElementAtOrDefault(i)", "Any()",
        "Count()", "Sum()", "ToList().Count", "ToArray().Length",
    ];

    [Theory]
    [InlineData("a")]
    [InlineData("list")]
    public void ACutAfterASetLinkAnswersAsSystemLinqDoes(string root) => Check(
        from before in new[] { "", ".Take(m)", ".Skip(m)" }
        from link in Links
        from after in new[] { ".Skip(n)", ".Take(n)" }
        from terminal in Terminals
        select $"{root}{before}.{link}{after}.{terminal}");

    [Fact]
    public void TwoCutsAroundASetLinkAnswerAsSystemLinqDoes() => Check(
        from root in new[] { "a", "list" }
        from cuts in new[]
        {
            (Before: ".Take(6)", After: ".Skip(n).Take(2)"), (Before: ".Take(6)", After: ".Take(m).Skip(n)"),
            (Before: ".Skip(1).Take(m)", After: ".Skip(n)"), (Before: ".Take(m).Skip(1)", After: ""),
        }
        from link in new[] { "Distinct()", "Except(other)", "Distinct().Select(f)" }
        from terminal in Terminals
        select $"{root}{cuts.Before}.{link}{cuts.After}.{terminal}");

    private static void Check(IEnumerable<string> chains)
    {
        var source = new StringBuilder(Head);
        foreach (var chain in chains)
        {
            source.Append("Run(\"").Append(chain).Append("\", (m, n, i) => \"\" + ").Append(chain).Append(");\n");
        }

        var result = Parity.Intercepted(source.ToString());

        Assert.True(Parity.InterceptorCount(result) > 200);
    }
}
