using System.Text;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

// Several Append and Prepend links in any order give what System.Linq gives: order, counts, identity and moments.
public sealed class WrapperOrderTests
{
    private const string LongMix = "APAPP";

    private const string List = "global::System.Collections.Generic.List<";

    private const string Support = """

        static class T
        {
            public static string Show<TValue>(IEnumerable<TValue> values) =>
                "[" + string.Join(",", values.Select(value => value?.ToString() ?? "null")) + "]";

            public static int Add(List<int> list, int value)
            {
                list.Add(value);
                return value * 10;
            }

            public static int Item(int value)
            {
                Console.WriteLine("item " + value);
                return value;
            }

            public static void Write<R>(Func<R> go)
            {
                try { Console.WriteLine(go()); }
                catch (Exception e) { Console.WriteLine(e.GetType().Name + " " + (e as ArgumentException)?.ParamName); }
            }
        }

        readonly struct Wide(long number)
        {
            public readonly long First = number;
            public readonly long Second = number + 1;
            public readonly long Third = number + 2;

            public override string ToString() => First + ":" + Second + ":" + Third;
        }
        """;

    private const string Moments = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        // The terminal reads the root, so an item expression that changes the list is seen.
        var grown = new List<int> { 1 };
        T.Write(() => T.Show(grown.Append(T.Add(grown, 2)).Prepend(T.Add(grown, 3)).ToList()));
        T.Write(() => grown.Prepend(T.Add(grown, 4)).Append(T.Add(grown, 5)).Count());
        T.Write(() => grown.Append(T.Add(grown, 6)).Append(7).Prepend(T.Add(grown, 8)).Sum());

        // A null source raises at the first link, before a later item runs, and the site then works.
        foreach (var source in new[] { null, new[] { 1 }, null, new[] { 2 } })
        {
            T.Write(() => source!.Append(T.Item(8)).Prepend(T.Item(9)).Count());
            T.Write(() => T.Show(source!.Prepend(T.Item(8)).Append(T.Item(9)).ToList()));
        }

        foreach (var source in new[] { null, new List<int> { 1 }, null, new List<int> { 2 } })
        {
            T.Write(() => source!.Append(T.Item(8)).Append(T.Item(9)).Sum());
            T.Write(() => T.Show(source!.Prepend(T.Item(8)).Prepend(T.Item(9)).ToList()));
        }

        // The sum overflows at the element that overflows, in the order of the parts.
        var swing = new[] { 1, -1 };
        T.Write(() => swing.Append(int.MaxValue).Append(1).Append(-5).Sum());
        T.Write(() => swing.Prepend(-5).Append(int.MaxValue).Append(1).Sum());
        T.Write(() => swing.Append(-5).Prepend(1).Prepend(int.MaxValue).Sum());

        // A subclass of List<T> is System.Linq's from the first link on.
        foreach (var fail in new[] { false, true })
        {
            Own.Fail = fail;
            T.Write(() => Own.Made().Append(7).Prepend(8).Count());
            T.Write(() => Own.Made().Prepend(7).Append(8).Append(9).Sum());
            T.Write(() => T.Show(Own.Made().Append(7).Append(8).Prepend(9).ToList()));
        }

        class Own : List<int>, ICollection<int>, IEnumerable<int>
        {
            public static bool Fail = false;

            public static List<int> Made() => new Own { 1, 2 };

            int ICollection<int>.Count => Log("Count", base.Count + 1);

            void ICollection<int>.CopyTo(int[] array, int index)
            {
                Log("CopyTo", index);
                for (var at = 0; at < base.Count + 1; at++)
                {
                    array[index + at] = at * 100;
                }
            }

            IEnumerator<int> IEnumerable<int>.GetEnumerator()
            {
                Log("GetEnumerator", 0);
                return new List<int> { 50, 60 }.GetEnumerator();
            }

            private static int Log(string name, int value)
            {
                Console.WriteLine(name);
                return Fail ? throw new NotSupportedException(name) : value;
            }
        }
        """;

    private const string Identity = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var items = new[] { new object(), null, new object(), new object(), new object() };
        var held = new object();
        var roots = new List<object?> { held };
        var all = roots.Append(items[0]).Prepend(items[1]).Append(items[2])
            .Prepend(items[3]).Prepend(items[4]).ToList();
        object?[] expected = { items[4], items[3], items[1], held, items[0], items[2] };
        Console.WriteLine(all.Count + " " + all.Zip(expected).All(pair => ReferenceEquals(pair.First, pair.Second)));
        """;

    private const string Boundary = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var most = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;
        if (most < 6L << 30)
        {
            Console.WriteLine("skipped: under 6 GB of memory");
            return;
        }

        var big = new byte[Array.MaxLength];
        Row(() => big@FITS@.Count());
        Row(() => big@PASSES@.Count());
        Row(() => big@PASSES@.ToList().Count);
        GC.KeepAlive(big);

        static void Row(Func<int> go)
        {
            try { Console.WriteLine(go()); }
            catch (Exception e) { Console.WriteLine(e.GetType().Name + " " + (e as ArgumentException)?.ParamName); }
        }
        """;

    public static TheoryData<string, string, string[]> Elements => new()
    {
        { "int", "3, -2, 7", ["11", "12", "13", "14", "15"] },
        { "string?", "\"a\", null", ["\"p\"", "null", "\"q\"", "\"r\"", "null"] },
        { "decimal", "1.5m, 2m", ["3m", "4m", "5m", "6m", "7m"] },
        { "Wide", "new Wide(1)", ["new Wide(10)", "new Wide(20)", "new Wide(30)", "new Wide(40)", "new Wide(50)"] },
        { "int[]", "new[] { 1 }", ["new[] { 2 }", "new int[2]", "new int[3]", "new int[4]", "new int[5]"] },
    };

    [Theory]
    [MemberData(nameof(Elements))]
    public void EveryOrderToFourLinksAndALongerMixGiveTheOrderOfSystemLinq(
        string element,
        string values,
        string[] items)
    {
        var source = Source(element, values, items);

        var result = Parity.Intercepted(source);

        var chains = ReportReader.Chains(Harness.Report(source).Report)
            .Where(chain => chain.Chain.Contains("pend.", StringComparison.Ordinal))
            .ToList();
        Assert.NotEmpty(chains);
        Assert.All(chains, chain => Assert.Equal(string.Empty, chain.Reason));
        Assert.NotEmpty(result.Output);
    }

    [Theory]
    [InlineData(Moments)]
    [InlineData(Identity)]
    public void TheMomentsAndTheItemObjectsAreThoseOfSystemLinq(string program) =>
        Parity.Intercepted(program + Support);

    // An array of the greatest length leaves room for 56 items in an int; one more is counted as the library counts.
    [Fact]
    public void ACountAtAndPastTheIntegerRangeIsTheCountOfTheRunningLibrary()
    {
        Assert.Equal(0x7FFFFFC7, Array.MaxLength);
        var fits = string.Concat(Enumerable.Repeat(".Append((byte)1)", 56));
        var source = Boundary.Replace("@FITS@", fits, StringComparison.Ordinal)
            .Replace("@PASSES@", fits + ".Prepend((byte)1)", StringComparison.Ordinal);

        Parity.Intercepted(source);
    }

    [Theory]
    [InlineData(56, 10, "unchecked")]
    [InlineData(57, 10, "unchecked")]
    [InlineData(56, 11, "unchecked")]
    [InlineData(57, 11, "checked")]
    public void OnlyACountThatCanPassTheIntegerRangeIsAddedAsItsLibraryAddsIt(int items, int major, string keyword)
    {
        var plan = Plan(new string('A', items), TerminalKind.Count, "int", "int", RootKind.Array);
        var newer = plan with { Terminal = plan.Terminal with { LinqMajor = major } };

        var terminal = Methods(newer).Single(method => method.Identifier.Text == "Count" + items);

        var sum = Assert.Single(terminal.Body!.DescendantNodes().OfType<CheckedExpressionSyntax>());
        Assert.Equal(keyword, sum.Keyword.Text);
        Assert.Contains("+ " + items, sum.ToString(), StringComparison.Ordinal);
    }

    // Under the size-optimised switch the chain is not left at the link: the terminal runs a compact body of its own.
    [Theory]
    [InlineData(RootKind.Array, 0)]
    [InlineData(RootKind.List, 1)]
    public void ALaterLinkOverAListRootTakesACarrierOrLeavesToSystemLinq(RootKind root, int tests)
    {
        var plan = Plan("AP", TerminalKind.ToList, "int", List + "int>", root);
        var methods = Methods(plan).ToList();

        var later = methods.Single(method => method.Identifier.Text == "Prepend1_0").Body!.ToString();

        Assert.Equal(tests, later.Split("source is Carrier").Length - 1);
        Assert.Equal(tests, later.Split("Enumerable.Prepend<int>(source, element)").Length - 1);
        Assert.DoesNotContain("IsSizeOptimized", later, StringComparison.Ordinal);
        var terminal = methods.Single(method => method.Identifier.Text == "ToList2_0").Body!;
        var switched = Assert.Single(terminal.Statements.OfType<IfStatementSyntax>(),
            statement => statement.Condition.ToString() == "Mode.IsSizeOptimized");
        Assert.Contains("return ToList2Compact<Tag0>(", switched.Statement.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("APAPP", "int", TerminalKind.Count, 1, 0)]
    [InlineData("APAPP", "int", TerminalKind.Sum, 3, 5)]
    [InlineData("AAA", "int", TerminalKind.Sum, 1, 3)]
    [InlineData("APA", "decimal", TerminalKind.ToList, 3, 3)]
    [InlineData("A", "decimal", TerminalKind.ToList, 1, 1)]
    public void AnObjectHoldsAPairOfNarrowItemsOrOneWideItemAndACountHoldsNone(
        string links,
        string element,
        TerminalKind terminal,
        int objects,
        int fields)
    {
        var result = terminal == TerminalKind.ToList ? List + element + ">" : "int";
        var plan = Plan(links, terminal, element, result, RootKind.Array);

        var carriers = Root(plan).DescendantNodes().OfType<ClassDeclarationSyntax>()
            .Where(type => type.Identifier.Text.StartsWith("Carrier", StringComparison.Ordinal))
            .ToList();

        Assert.Equal(objects, carriers.Count);
        Assert.Equal(fields, carriers.SelectMany(type => type.Members.OfType<FieldDeclarationSyntax>())
            .Count(field => field.ToString().Contains("pend", StringComparison.Ordinal)));
    }

    private static string Source(string element, string values, string[] items)
    {
        var text = new StringBuilder("using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n");
        text.Append(element + "[] array = { " + values + " };\n" + element + "[] none = { };\n");
        text.Append("var list = new List<" + element + ">(array);\nvar noList = new List<" + element + ">();\n");
        foreach (var links in Orders())
        {
            var chain = string.Concat(links.Select((link, index) =>
                (link == 'A' ? ".Append(" : ".Prepend(") + items[index] + ")"));
            foreach (var root in new[] { "array", "none", "list", "noList" })
            {
                text.Append("T.Write(() => T.Show(" + root + chain + ".ToList()));\n");
                text.Append("T.Write(() => " + root + chain + ".Count());\n");
                text.Append(element == "int" ? "T.Write(() => " + root + chain + ".Sum());\n" : string.Empty);
            }
        }

        return text.Append(Support).ToString();
    }

    private static IEnumerable<string> Orders() =>
    [
        .. from length in Enumerable.Range(1, 4)
           from bits in Enumerable.Range(0, 1 << length)
           select string.Concat(Enumerable.Range(0, length).Select(link => (bits >> link & 1) == 0 ? 'A' : 'P')),
        LongMix,
    ];

    private static SyntaxNode Root(ChainPlan plan) =>
        CSharpSyntaxTree.ParseText(Emitter.Emit(plan).Render()).GetRoot();

    private static List<MethodDeclarationSyntax> Methods(ChainPlan plan) =>
        [.. Root(plan).DescendantNodes().OfType<MethodDeclarationSyntax>()];

    private static ChainPlan Plan(string links, TerminalKind terminal, string element, string result, RootKind root)
    {
        var built = EmitterPlans.Build(links, terminal, element);
        return built with { Root = root, Terminal = built.Terminal with { ResultType = result } };
    }
}
