using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

// A generated root at a generic site: a null delegate and a throwing lambda at every link and at the terminal, so
// every link behind the conversion to the generic layout returns its carriers with nothing kept (LINQ-399).
public sealed class GeneratedRootReleaseTests
{
    private const string Repeat = "Enumerable.Repeat(x, 8)";

    private const string Range = "Enumerable.Range(1, 8)";

    // Name, links, terminal as ReleaseInvariantRuntime names it, result, root, delegate types and chain of the site.
    private static readonly (string Name, string Links, string Term, string Result, string Root,
        string[] Delegates, string Chain)[] Shapes =
    [
        ("repeat.sws.count", "SWS", "", "int", Repeat,
            ["Func<E, E>", "Func<E, bool>", "Func<E, E>"],
            ".Select(d0).Where(d1).Select(d2).Count()"),
        ("repeat.wss.tolist", "WSS", "", "List<E>", Repeat,
            ["Func<E, bool>", "Func<E, E>", "Func<E, E>"],
            ".Where(d0).Select(d1).Select(d2).ToList()"),
        ("repeat.ssw.aggregate", "SSW", "Aggregate", "E", Repeat,
            ["Func<E, E>", "Func<E, E>", "Func<E, bool>", "Func<E, E, E>"],
            ".Select(d0).Select(d1).Where(d2).Aggregate(d3)"),
        ("range.sws.countpredicate", "SWS", "Count", "int", Range,
            ["Func<int, E>", "Func<E, bool>", "Func<E, E>", "Func<E, bool>"],
            ".Select(d0).Where(d1).Select(d2).Count(d3)"),
        ("range.wsws.tolist", "WSWS", "", "List<E>", Range,
            ["Func<int, bool>", "Func<int, E>", "Func<E, bool>", "Func<E, E>"],
            ".Where(d0).Select(d1).Where(d2).Select(d3).ToList()"),
        ("range.sss.count", "SSS", "", "int", Range,
            ["Func<int, E>", "Func<E, E>", "Func<E, E>"],
            ".Select(d0).Select(d1).Select(d2).Count()"),
    ];

    [Fact]
    public void EveryFailureBehindTheConversionEqualsSystemLinqAndLeavesEveryCarrierFreeWithNothingKept()
    {
        var source = Source();

        var classic = Harness.Classic(source);
        var generated = Harness.Run(source);

        Assert.Empty(classic.Diagnostics);
        Assert.Empty(generated.Diagnostics);
        Assert.Null(classic.Failure);
        Assert.Null(generated.Failure);
        // The root, every link and the terminal of every chain.
        Assert.Equal(Shapes.Sum(shape => shape.Links.Length + 2), Parity.InterceptorCount(generated));
        var outcomes = Outcomes(generated.Output);
        Assert.Equal(Outcomes(classic.Output), outcomes);
        Assert.All(Shapes, shape => Assert.All(
            Faults(shape.Name, shape.Links.Length + (shape.Term.Length == 0 ? 0 : 1)),
            fault => Assert.Contains(outcomes, line => line.StartsWith(fault + " threw ", StringComparison.Ordinal))));
        var lines = generated.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        var carriers = lines.Where(line => line.StartsWith("~CARRIERS", StringComparison.Ordinal)).ToArray();
        Assert.Equal(Shapes.Length, carriers.Length);
        Assert.All(carriers, line => Assert.NotEqual("0", line.Split(' ')[2]));
        Assert.DoesNotContain(lines, line => line.StartsWith("~LEAK", StringComparison.Ordinal)
            || line.StartsWith("~POOL", StringComparison.Ordinal));
    }

    private static IEnumerable<string> Faults(string name, int delegates) =>
        from link in Enumerable.Range(0, delegates)
        from fault in new[] { "Null", "Throw1" }
        select name + " " + fault + "@" + link;

    private static string[] Outcomes(string output) =>
    [
        .. output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Where(line => !line.StartsWith('~')),
    ];

    private static string Source()
    {
        var text = new StringBuilder(ReleaseInvariantRuntime.Header);
        for (var index = 0; index < Shapes.Length; index++)
        {
            var shape = Shapes[index];
            text.Append("P.Shape(\"" + shape.Name + "\", \"" + shape.Links + "\", "
                + (shape.Result.StartsWith("List", StringComparison.Ordinal) ? "true" : "false") + ", false, \""
                + shape.Term + "\", S" + index + ".Go);\n");
        }

        text.Append('\n').Append(ReleaseInvariantRuntime.Support).Append(ReleaseInvariantRuntime.Checks);
        for (var index = 0; index < Shapes.Length; index++)
        {
            text.Append(Declaration(index));
        }

        return text.ToString();
    }

    // The site is generic; the program instantiates it at int, which is what the shared checks print and compare.
    private static string Declaration(int index)
    {
        var shape = Shapes[index];
        var repeated = shape.Root == Repeat;
        var parameters = string.Join(", ", shape.Delegates.Select((type, at) => type + " d" + at));
        var arguments = string.Join(", ", shape.Delegates.Select((type, at) =>
            "(" + type.Replace("E", "int", StringComparison.Ordinal) + ")d[" + at + "]!"));
        return "static class S" + index + "\n{\n"
            + "    public static " + shape.Result + " Run<E>(" + (repeated ? "E x, " : string.Empty) + parameters
            + ")\n        => " + shape.Root + shape.Chain + ";\n\n"
            + "    public static string Go(R r, Delegate?[] d)\n        => P.Fmt(Run<int>("
            + (repeated ? "3, " : string.Empty) + arguments + "));\n}\n";
    }
}
