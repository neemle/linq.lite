using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

// Append and Prepend after Where, Select, Skip and Take: the source's lambdas run as often and in the order they do
// under System.Linq, and an item passes none of them.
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
    ]);

    [Theory]
    [MemberData(nameof(Chains))]
    public void CountSumAndToListCallTheLambdasAsSystemLinqCallsThem(string chains)
    {
        var written = chains.Split(',');
        var source = WrapperTracePrograms.Source(written);

        Parity.Intercepted(source);

        var entries = ReportReader.Chains(Harness.Report(source).Report);
        Assert.Equal(written.Length * 6, entries.Count(entry => entry.Reason.Length == 0));
    }

    [Fact]
    public void AnItemStandsOverEveryStateAndAsksItForItsCheapCount()
    {
        foreach (var state in TableStates.All.Where(state => !state.IsWrapper))
        {
            var one = state.Next(OperatorKind.Append)!;
            var many = one.Next(OperatorKind.Prepend)!;

            Assert.Equal((UnitKind.AppendPrepend1, state), (one.Kind, one.Source));
            Assert.Equal((UnitKind.AppendPrependN, state), (many.Kind, many.Source));
            Assert.Equal((state.CheapCount, state.CheapCount), (one.CheapCount, many.CheapCount));
            Assert.All([TerminalKind.Count, TerminalKind.Sum, TerminalKind.ToList], terminal =>
                Assert.NotNull(many.Answer(terminal)));
        }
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
        var calls = text.Split("Enumerable.Append<int>(source, element)").Length - 1;
        Assert.Equal(links.Count(link => link == 'A') * (leaves ? 2 : 1), calls);
    }

    [Theory]
    [InlineData(Lists)]
    [InlineData(Arguments)]
    public void AChangedListANullArgumentAndANullItemAreAnsweredAsBySystemLinq(string program) =>
        Parity.Intercepted(program);
}
