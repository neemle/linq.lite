using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

// Append, Prepend and Concat after Where, Select, Skip and Take: the source's lambdas run as often and in the order
// they do under System.Linq, and an item or an operand passes none of them.
public sealed class WrapperOverIteratorTests
{
    private const string Lists = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        // A selector or a predicate that changes the list fails, or does not, where the reference's own walk does.
        Row(list => list.Select(x => Grown(list, x)).Append(1).Sum());
        Row(list => list.Select(x => Grown(list, x)).Append(1).Count());
        Row(list => list.Select(x => Grown(list, x)).Prepend(1).ToList().Count);
        Row(list => list.Where(x => Grown(list, x) > 0).Append(1).Count());
        Row(list => list.Where(x => Grown(list, x) > 0).Prepend(1).Sum());
        Row(list => list.Where(x => Grown(list, x) > 0).Append(1).Append(2).ToList().Count);
        Row(list => list.Skip(1).Select(x => Grown(list, x)).Append(1).ToList().Count);

        static int Grown(List<int> list, int x)
        {
            if (list.Count < 6) list.Add(x);
            return x;
        }

        static void Row(Func<List<int>, int> go)
        {
            var list = new List<int> { 1, 2, 3 };
            try { Console.Write(go(list)); }
            catch (Exception e) { Console.Write(e.GetType().Name); }
            Console.WriteLine(" " + list.Count);
        }
        """;

    // The later operands of several Concat links are counted before the predicate runs, the second one after it.
    private const string Operands = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        foreach (var which in new[] { 0, 1 })
        {
            Row(which, (a, b, c) => a.Where(x => Grown(b, c, which, x)).Concat(b).Concat(c).Count());
            Row(which, (a, b, c) => a.Where(x => Grown(b, c, which, x)).Concat(b).Concat(c).Sum());
            Row(which, (a, b, c) => a.Where(x => Grown(b, c, which, x)).Concat(b).Concat(c).ToList().Count);
            Row(which, (a, b, c) => a.Where(x => Grown(b, c, which, x)).Append(1).Concat(b).Count());
            Row(which, (a, b, c) => a.Select(x => Grown(b, c, which, x) ? 1 : 2).Concat(b).Concat(c).ToList().Count);
            Row(which, (a, b, c) => a.Select(x => Grown(b, c, which, x) ? 1 : 2).Concat(b).ToList().Count);
            Row(which, (a, b, c) => a.Select(x => Grown(b, c, which, x) ? 1 : 2).Concat(b).Append(1).Count());
        }

        static bool Grown(List<int> b, List<int> c, int which, int x)
        {
            (which == 0 ? b : c).Add(x);
            return x > 1;
        }

        static void Row(int which, Func<int[], List<int>, List<int>, int> go)
        {
            var (b, c) = (new List<int> { 7 }, new List<int> { 8, 9 });
            try { Console.Write(go(new[] { 1, 2, 3 }, b, c)); }
            catch (Exception e) { Console.Write(e.GetType().Name); }
            Console.WriteLine(" " + which + " " + b.Count + " " + c.Count);
        }
        """;

    // Past the range of an int the running library counts, and no predicate has run before it does.
    private const string Overflow = """
        using System;
        using System.Linq;

        var most = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;
        if (most < 4L << 30)
        {
            Console.WriteLine("skipped: under 4 GB of memory");
            return;
        }

        var calls = 0;
        var big = new byte[Array.MaxLength];
        var a = new byte[] { 1, 2 };
        var small = new byte[54];
        Row(() => a.Where(x => ++calls > 0).Concat(big).Concat(small).Count());
        Row(() => a.Where(x => ++calls > 0).Concat(big).Concat(small).Append((byte)1).Count());
        Row(() => a.Where(x => ++calls > 1).Concat(big).Concat(small).Append((byte)1).Count());
        Row(() => a.Select(x => ++calls > 1).Concat(new bool[1]).Append(true).Count());

        void Row(Func<int> go)
        {
            calls = 0;
            try { Console.Write(go()); }
            catch (Exception e) { Console.Write(e.GetType().Name); }
            Console.WriteLine(" " + calls);
        }
        """;

    private const string Arguments = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] none = null!;
        List<int?> noList = null!;
        Func<int, bool> noPredicate = null!;
        Func<int, string?> noSelector = null!;
        var a = new[] { 1, 2 };
        for (var round = 0; round < 2; round++)
        {
            Row(() => none.Where(x => x > 0).Append(Item(1)).Count());
            Row(() => a.Where(noPredicate).Append(Item(2)).Count());
            Row(() => string.Join(",", a.Select(noSelector).Prepend(null).ToList()));
            Row(() => noList.Where(x => x > 0).Append(null).Count());
            Row(() => string.Join(",", a.Select(x => x > 1 ? "b" : null).Prepend(null).Append("c").ToList()));
            Row(() => a.Where(x => x > 1).Append(Item(3)).Count());
            Row(() => a.Where(x => x > 1).Concat(none).Append(Item(4)).Count());
            Row(() => none.Select(x => x + 1).Concat(none).Count());
            Row(() => a.Select(x => x + 1).Append(Item(5)).Concat(none).Sum());
        }

        static int Item(int value)
        {
            Console.Write("item " + value + " ");
            return value;
        }

        static void Row(Func<object> go)
        {
            try { Console.WriteLine(go()); }
            catch (Exception e) { Console.WriteLine(e.GetType().Name + " " + (e as ArgumentException)?.ParamName); }
        }
        """;

    // Every source class of the table with one item and with several, before and after.
    public static TheoryData<string> Chains => new(
    [
        "WA,WP,SA,SP,WSA,WSP,WWA,SSP",
        "SWA,SWP,SWSA,WSWP,WAP,SPAA,WSAPA,SWPPA",
        "KA,KP,TA,TP,KTAP,SKA,STP,KSA,KSAP",
        "KWA,TWP,KWSA,WKA,WTP,WKTA,SWKP,WSKA,WTSP,WKSA",
        "WKWA,SKWP,WKWSAP,TKWAPAP,SKSKA,WTTA",
        "WC,WL,SC,SL,WSC,WSL,SWC,SWL,SSC",
        "WCC,WLC,SCL,SLL,SWCLC,WSLCA,WACL,SPLC",
        "SAC,WAC,SCA,WCA,SCAC,WLPL,WSCAPL,SACPAL",
        "KC,TL,KSC,KSLL,KWC,WKL,WTC,WKSCL,TWLA",
        "WE,SE,WCE,WEC,SEC,SCE,SCEL,WLE,SLEC",
        "WAE,SAE,SEA,WEP,KSE,WKE,WSAEC,SPCE,WTSAE",
    ]);

    [Theory]
    [MemberData(nameof(Chains))]
    public void CountSumAndToListCallTheLambdasAsSystemLinqCallsThem(string chains)
    {
        var written = chains.Split(',');
        var source = WrapperTracePrograms.Source(written, WrapperTracePrograms.Collected);

        Parity.Intercepted(source);

        var entries = ReportReader.Chains(Harness.Report(source).Report);
        Assert.Equal(written.Length * 6, entries.Count(entry => entry.Reason.Length == 0));
    }

    [Fact]
    public void AnItemStandsOverEveryStateAndAsksItForItsCheapCount()
    {
        // A source read through its own enumerator is not wrapped by the table.
        var wrapped = TableStates.All.Where(state => !state.IsWrapper && state.Next(OperatorKind.Concat) is not null);
        foreach (var state in wrapped)
        {
            var one = state.Next(OperatorKind.Append)!;
            var pair = state.Next(OperatorKind.Concat)!;
            if (one.IsOpen)
            {
                // Over an index form a second item or operand opens a part of its own: the table holds no wrapper.
                Assert.Equal((null, null), (one.Next(OperatorKind.Prepend), pair.Next(OperatorKind.Concat)));
                Assert.Equal((UnitKind.AppendPrepend1, state), (one.Kind, one.Source));
                Assert.Equal((UnitKind.Concat2, state), (pair.Kind, pair.Source));
                Assert.All([TerminalKind.Count, TerminalKind.Sum, TerminalKind.ToList], terminal =>
                    Assert.NotNull(one.Answer(terminal)));
                continue;
            }

            var many = one.Next(OperatorKind.Prepend)!;
            var row = pair.Next(OperatorKind.Concat)!;

            Assert.Equal((UnitKind.Concat2, state), (pair.Kind, pair.Source));
            Assert.Equal((UnitKind.ConcatN, state), (row.Kind, row.Source));
            Assert.Equal((state.CheapCount, state.IsCollection), (pair.CheapCount, row.CheapCount));

            Assert.Equal((UnitKind.AppendPrepend1, state), (one.Kind, one.Source));
            Assert.Equal((UnitKind.AppendPrependN, state), (many.Kind, many.Source));
            Assert.Equal((state.CheapCount, state.CheapCount), (one.CheapCount, many.CheapCount));
            Assert.All([TerminalKind.Count, TerminalKind.Sum, TerminalKind.ToList], terminal =>
                Assert.NotNull(many.Answer(terminal)));
        }
    }

    [Fact]
    public void AnArrayOfNullableReferencesUnderAnAppendOrAJoinCompilesAndAnswersAsSystemLinq()
    {
        const string source = """
            using System;
            using System.Linq;

            var a = new[] { 1, 2 };
            string?[] words = { "b", null, "dd" };
            Console.WriteLine(string.Join(",", a.Select(x => x > 1 ? "b" : null).Append("c").ToList()));
            Console.WriteLine(string.Join(",", a.Join(words, x => x, w => w?.Length ?? 0, (x, w) => w + x).ToList()));
            Console.WriteLine(string.Join(",", words.Join(words, w => w, v => v, (w, v) => w + v).ToList()));
            """;

        var result = Parity.Intercepted(source);

        Assert.Null(result.Failure);
    }

    [Fact]
    public void OnlyARootASelectAndAWindowAreCountedWithoutALambda()
    {
        var cheap = UnitTable.States.Where(state => state.CheapCount).Select(state => state.Kind);

        Assert.Equal(
            [UnitKind.ArrayRoot, UnitKind.ArraySelect, UnitKind.ListRoot, UnitKind.ListSelect], cheap.Order());
        Assert.True(UnitTable.ArrayRoot.Next(OperatorKind.Skip)!.CheapCount);
        Assert.True(UnitTable.ListSelect.Next(OperatorKind.Take)!.CheapCount);
        Assert.False(UnitTable.ArrayWhere.Next(OperatorKind.Take)!.CheapCount);
    }

    // The arm that leaves stands from the first item on, and only where the source can be no carrier.
    [Theory]
    [InlineData("WA", RootKind.Array, true)]
    [InlineData("KWA", RootKind.List, true)]
    [InlineData("WA", RootKind.List, false)]
    [InlineData("SAA", RootKind.List, false)]
    public void ALinkAfterALambdaLeavesOnlyWhereItsSourceCanBeNoCarrier(string links, RootKind root, bool leaves)
    {
        var plan = EmitterPlans.Build(links, TerminalKind.Count) with { Root = root };

        var text = Emitter.Emit(plan).Render();

        // The size-optimised call always stands; the arm that leaves writes the same call once more.
        // Behind a Select these plans hold strings.
        var element = links.Contains('S', StringComparison.Ordinal) ? "string" : "int";
        var calls = text.Split("Enumerable.Append<" + element + ">(source, element)").Length - 1;
        Assert.Equal(links.Count(link => link == 'A') * (leaves ? 2 : 1), calls);
    }

    [Theory]
    [InlineData(Lists)]
    [InlineData(Operands)]
    [InlineData(Overflow)]
    [InlineData(Arguments)]
    public void AChangedListANullArgumentAndANullItemAreAnsweredAsBySystemLinq(string program) =>
        Parity.Intercepted(program);
}
