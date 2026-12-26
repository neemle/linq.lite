using System.Text;
using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

// LINQ-648: the carrier names its interface by the key or the selected value, not by the delegate that reads it.
public sealed class KeyedReductionBehindSelectTests
{
    private static readonly string[] Chains =
    [
        "Select(x => x)", "Select((x, i) => x)", "Where(x => true).Select(x => x)",
        "Where((x, i) => true).Select((x, i) => x)", "Select(x => x).Skip(1)", "Select(x => x).Take(2)",
        "Select(x => x).Append(s[0])", "Select(x => x).Concat(s)",
    ];

    private static readonly string[] Terminals =
    [
        "MinBy(x => 0)", "MaxBy(x => 0)", "MinBy(x => 0, Comparer<int>.Default)",
        "MaxBy(x => 0, Comparer<int>.Default)", "Min(x => \"a\")", "Max(x => \"a\")", "Min(x => x)",
        "MaxBy(x => x!.ToString())",
    ];

    [Theory]
    [InlineData(OptimizationLevel.Release)]
    [InlineData(OptimizationLevel.Debug)]
    public void EveryKeyedOrProjectedReductionBehindASelectInAGenericMethodCompilesAndAnswersAsSystemLinq(
        OptimizationLevel level)
    {
        var source = Source();

        Parity.AssertIntercepted(Harness.Classic(source), Harness.Run(source, level));
    }

    private static string Source()
    {
        var calls = new StringBuilder("using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n");
        var methods = new StringBuilder("\nstatic class G\n{\n");
        var index = 0;
        foreach (var root in new[] { "List<T>", "T[]" })
        {
            var made = root == "T[]" ? "new[] { 3, 1, 2 }" : "new List<int> { 3, 1, 2 }";
            foreach (var chain in Chains)
            {
                foreach (var terminal in Terminals)
                {
                    calls.Append("Console.WriteLine(G.M").Append(index).Append('(').Append(made).Append("));\n");
                    methods.Append("    public static object? M").Append(index++).Append("<T>(").Append(root)
                        .Append(" s) =>\n        s.").Append(chain).Append('.').Append(terminal).Append(";\n");
                }
            }
        }

        return calls.Append(methods).Append("}\n").ToString();
    }
}
