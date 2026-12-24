using System.Globalization;
using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class RaisingPathsAllocationTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Runtime.ExceptionServices;

        try { _ = Enumerable.First(Enumerable.Where(new int[1], x => false)); }
        catch (InvalidOperationException raised) { _ = raised.Message; }

        try { _ = Enumerable.ElementAt(Array.Empty<int>(), 0); }
        catch (ArgumentOutOfRangeException raised) { _ = raised.Message; }

        @CALLS@

        static class Cost
        {
            private static int s_raised;

            public static void Compare(string name, Action generated, Action next, Action linq, Action linqNext)
            {
                var (raise, after, text) = Of(generated, next);
                var (expected, expectedAfter, message) = Of(linq, linqNext);
                Console.WriteLine(string.Join('|', name, raise, expected, after, expectedAfter, text, message));
            }

            private static (long Raise, long After, string Text) Of(Action go, Action next)
            {
                var text = "answered";
                var counts = "";
                var least = long.MaxValue;
                var after = long.MaxValue;
                for (var round = 0; round < 40; round++)
                {
                    var counted = round < 2;
                    if (counted) AppDomain.CurrentDomain.FirstChanceException += Count;
                    s_raised = 0;
                    Exception? caught = null;
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    try { go(); }
                    catch (InvalidOperationException raised) { caught = raised; }
                    catch (ArgumentOutOfRangeException raised) { caught = raised; }
                    var middle = GC.GetAllocatedBytesForCurrentThread();
                    next();
                    var end = GC.GetAllocatedBytesForCurrentThread();
                    if (counted) AppDomain.CurrentDomain.FirstChanceException -= Count;
                    if (counted) counts += " " + s_raised;
                    if (round >= 20) least = Math.Min(least, middle - before);
                    if (round >= 20) after = Math.Min(after, end - middle);
                    if (caught is not null)
                    {
                        text = caught.GetType().Name + " " + (caught as ArgumentException)?.ParamName
                            + (caught.Message.Length > 0 ? "" : " with no message");
                    }
                }

                return (least, after, text + " raised" + counts);
            }

            private static void Count(object? sender, FirstChanceExceptionEventArgs raised) => s_raised++;
        }

        @CHAINS@
        """;

    private static readonly string[] Layouts = ["W", "S", "WS", "SW", "SS", "WW", "SWS", "WSWS"];

    // Every pair of adjacent links with an index form, ending in every state such a form leads to; at a generic site
    // without the Selects that stay on System.Linq behind an earlier Select.
    private static readonly string[] IndexLayouts = ["X", "Y", "SXXYW", "WYYXS", "WXW", "SYS"];

    private static readonly string[] GenericIndexLayouts = ["XS", "WXXYX", "SXW", "WYW"];

    private static readonly (string Element, string One, string Three)[] Elements =
    [
        ("int", "1", "1, 2, 3"),
        ("string", "\"a\"", "\"a\", \"b\", \"c\""),
    ];

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=true")]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false", "-p:UseSystemResourceKeys=true")]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=true", "-p:UseSystemResourceKeys=true")]
    public void NoRaiseAndNoCallAfterARaiseAllocatesMoreThanTheSameSystemLinqCall(params string[] properties)
    {
        var (source, links, sites) = Source();

        var result = AllocationConsumer.Run(source, properties);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.Equal(links, result.GeneratedFiles.Sum(text => text.Split("[InterceptsLocation(").Length - 1));
        var rows = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToArray();
        Assert.Equal(sites, rows.Length);
        Assert.All(rows, row => Assert.Equal(row[6], row[5]));
        Assert.All(rows, row => Assert.EndsWith(" raised 1 1", row[5], StringComparison.Ordinal));
        var over = rows.Where(row => Bytes(row[1]) > Bytes(row[2]) || Bytes(row[3]) > Bytes(row[4]))
            .Select(row => row[0] + " raise " + row[1] + "/" + row[2] + " next " + row[3] + "/" + row[4])
            .ToList();
        Assert.True(over.Count == 0, over.Count + " over:" + Environment.NewLine
            + string.Join(Environment.NewLine, over.Take(60)));
    }

    private static long Bytes(string text) => long.Parse(text, CultureInfo.InvariantCulture);

    private static (string Source, int Links, int Sites) Source()
    {
        var calls = new StringBuilder();
        var chains = new StringBuilder();
        var links = 0;
        var index = 0;
        var shapes =
            from site in Sites()
            from list in new[] { false, true }
            from terminal in RaisingShape.Terminals
            from outcome in RaisingShape.Outcomes
            select (site.Element, Shape: new RaisingShape(
                terminal.Terminal, terminal.Takes, outcome, list, site.Layout, site.Generic, site.Element.Element));
        foreach (var (element, shape) in shapes.Where(row => row.Shape.Raises))
        {
            calls.Append("S" + index + ".Run(\"" + shape.Name + "\");\n");
            chains.Append(Site(index++, shape, element.One, element.Three));
            links += shape.Links;
        }

        var source = Program
            .Replace("@CALLS@", calls.ToString(), StringComparison.Ordinal)
            .Replace("@CHAINS@", chains.ToString(), StringComparison.Ordinal);
        return (source, links, index);
    }

    private static IEnumerable<((string Element, string One, string Three) Element, bool Generic, string Layout)>
        Sites() =>
    [
        .. from element in Elements
           from generic in new[] { false, true }
           from layout in Layouts
           select (element, generic, layout),
        .. IndexLayouts.Select(layout => (Elements[0], false, layout)),
        .. GenericIndexLayouts.Select(layout => (Elements[1], true, layout)),
    ];

    private static string Site(int index, RaisingShape shape, string one, string three)
    {
        var element = shape.Element;
        return "static class S" + index + "\n{\n" + shape.Methods(element, element)
            + "    public static void Run(string name)\n    {\n        var keep = true;\n"
            + shape.Inputs(element, string.Empty, one, three)
            + shape.Lambdas(element, string.Empty)
            + "        Cost.Compare(\n            name,\n            "
            + shape.Call("Fused", element, string.Empty, true) + ",\n            "
            + shape.Call("Fused", element, string.Empty, false) + ",\n            "
            + shape.Call("Linq", element, string.Empty, true) + ",\n            "
            + shape.Call("Linq", element, string.Empty, false) + ");\n    }\n}\n";
    }
}
