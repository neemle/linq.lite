using Xunit;

namespace LinqLite.Integration.Tests;

// A Take and a later Skip past it, with an operand that may be empty between them: System.Linq then has no element
// and calls no lambda, whatever the terminal.
public sealed class EmptiedPartitionPartsTests
{
    private const string Head = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] a = [1, 2, 3, 4];
        var list = new List<int>(a);
        int[] none = [];
        int[] more = [7, 8];
        var noneList = new List<int>();
        var log = new System.Text.StringBuilder();
        Func<int, bool> p = x => { log.Append('p').Append(x); return x > 1; };
        Func<int, int> f = x => { log.Append('f').Append(x); return x * 10; };

        void Run(string name, Func<int, int, int, string> go)
        {
            var text = new System.Text.StringBuilder(name);
            foreach (var m in new[] { 0, 1, 2, 5 })
            foreach (var n in new[] { 0, 1, 2, 5 })
            foreach (var i in new[] { 0, 1 })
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

    private static readonly string[] Shapes =
    [
        "Take(m).Concat(none).Skip(n)", "Take(m).Concat(noneList).Skip(n)", "Take(m).Concat(more).Skip(n)",
        "Take(m).Concat(none).Skip(n).Take(2)", "Concat(none).Take(m).Skip(n)",
    ];

    private static readonly string[] Terminals =
    [
        "First()", "FirstOrDefault()", "Any()", "ElementAt(i)", "ElementAtOrDefault(i)", "Count()", "Last()",
        "LastOrDefault()", "Sum()", "ToList().Count", "ToArray().Length",
    ];

    [Fact]
    public void AnEmptiedPartitionHasNoElementAndCallsNoLambda()
    {
        var chains =
            from root in new[] { "a", "list" }
            from inner in new[] { "Where(p)", "Where(p).Select(f)" }
            from shape in Shapes
            from terminal in Terminals
            select $"{root}.{inner}.{shape}.{terminal}";
        var source = Head + string.Concat(chains.Select(chain =>
            "Run(\"" + chain + "\", (m, n, i) => \"\" + " + chain + ");\n"));

        var result = Parity.Intercepted(source);

        Assert.True(Parity.InterceptorCount(result) > 1000);
    }
}
