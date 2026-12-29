using Xunit;

namespace LinqLite.Integration.Tests;

// Skip or Take, an added value or operand, Skip or Take again, then a terminal that stops at a position: the scan of
// the outer cut stands around the scan of the inner one in one generated method.
public sealed class NestedPartitionPartsTests
{
    private const string Head = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] a = [1, 2, 3, 4];
        var list = new List<int>(a);
        int[] more = [7, 8];
        var log = new System.Text.StringBuilder();
        Func<int, bool> p = x => { log.Append('p').Append(x); return x > 1; };
        Func<int, int> f = x => { log.Append('f').Append(x); return x * 10; };

        void Run(string name, Func<int, int, int, string> go)
        {
            var text = new System.Text.StringBuilder(name);
            foreach (var m in new[] { -1, 0, 1, 3 })
            foreach (var n in new[] { -1, 0, 1, 3 })
            foreach (var i in new[] { -1, 0, 1 })
            {
                log.Clear();
                string outcome;
                try { outcome = go(m, n, i); }
                catch (Exception e) { outcome = e.GetType().Name + (e as ArgumentException)?.ParamName; }
                text.Append(' ').Append(outcome).Append(':').Append(log);
            }

            Console.WriteLine(text);
        }

        """;

    private static readonly string[] Roots = ["a", "list"];

    private static readonly string[] Inners = ["Where(p)", "Where(p).Select(f)"];

    private static readonly string[] Cuts = ["Skip", "Take"];

    private static readonly string[] Terminals =
    [
        "First()", "FirstOrDefault()", "Any()", "ElementAt(i)", "ElementAtOrDefault(i)", "Last()", "LastOrDefault()",
    ];

    [Fact]
    public void ACutBehindAnAddedValueAroundAnotherCutCompilesAndAnswersAsSystemLinqDoes() => Check(
        from root in Roots
        from inner in Inners
        from first in Cuts
        from add in new[] { "Append(9)", "Prepend(9)" }
        from second in Cuts
        from terminal in Terminals
        select $"{root}.{inner}.{first}(m).{add}.{second}(n).{terminal}");

    [Fact]
    public void ACutAroundAnOperandOrBehindTwoCutsCompilesAndAnswersAsSystemLinqDoes() => Check(
        from root in Roots
        from middle in new[] { "Concat(more).Skip(n)", "Concat(more).Take(n)", "Append(9).Skip(n).Take(2)" }
        from terminal in Terminals
        select $"{root}.Where(p).Take(m).{middle}.{terminal}");

    private static void Check(IEnumerable<string> chains)
    {
        var source = Head + string.Concat(chains.Select(chain =>
            "Run(\"" + chain + "\", (m, n, i) => \"\" + " + chain + ");\n"));

        Parity.Intercepted(source);

        var entries = ReportReader.Chains(Harness.Report(source).Report);
        Assert.NotEmpty(entries);
        Assert.All(entries, entry => Assert.True(entry.Reason.Length == 0, entry.Chain + ": " + entry.Reason));
    }
}
