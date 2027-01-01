using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

// The classes the size-optimised System.Linq builds for a chain, and the bodies the generated code has for them.
public sealed class SizeOptFormTests
{
    // W is a Where, v a Select to int, s a Select to string; the cut is the first link the answer of Last defers.
    [Theory]
    [InlineData("W", "SizeOptIListWhereIterator", 1)]
    [InlineData("WW", "SizeOptIListWhereIterator", 2)]
    [InlineData("v", "SizeOptIListSelectIterator", 1)]
    [InlineData("s", "SizeOptIListSelectIterator", 1)]
    [InlineData("Wv", "IEnumerableSelectIterator", 1)]
    [InlineData("Ws", "IEnumerableSelectIterator", 1)]
    [InlineData("Wss", "IEnumerableSelectIterator", 1)]
    [InlineData("Wsv", "IEnumerableSelectIterator", 2)]
    [InlineData("vv", "IEnumerableSelectIterator", 1)]
    [InlineData("vs", "IEnumerableSelectIterator", 1)]
    [InlineData("vss", "IEnumerableSelectIterator", 1)]
    [InlineData("vsv", "IEnumerableSelectIterator", 2)]
    [InlineData("vW", "IEnumerableWhereIterator", 2)]
    [InlineData("vWs", "IEnumerableWhereSelectIterator", 2)]
    [InlineData("vWss", "IEnumerableWhereSelectIterator", 2)]
    [InlineData("vWv", "IEnumerableSelectIterator", 2)]
    [InlineData("vWvs", "IEnumerableSelectIterator", 2)]
    [InlineData("vWsW", "IEnumerableWhereIterator", 4)]
    public void AChainBuildsTheClassAndDefersTheSelectorsTheCompactLibraryDoes(string chain, string built, int cut)
    {
        var plan = Plan(chain, TerminalKind.Last);

        var form = Assert.Single(new SizeOptGrowth(plan).Grown()!.Forms);

        Assert.Equal(built, form.Built.ReferenceClass);
        Assert.Equal(cut, form.Cut);
        Assert.Empty(form.Groups);
    }

    // K is a Skip, T a Take. A window is cut by the root's index, a count by what passes the links before it.
    [Theory]
    [InlineData("KT", "IListSkipTakeIterator", "window 0,1")]
    [InlineData("vT", "IListSkipTakeSelectIterator", "window 1")]
    [InlineData("KvT", "IListSkipTakeSelectIterator", "window 0,2")]
    [InlineData("KsT", "IListSkipTakeSelectIterator", "window 0,2")]
    [InlineData("KvvT", "IEnumerableSkipTakeIterator", "window 0;count 3")]
    [InlineData("KssT", "IListSkipTakeSelectIterator", "window 0,3")]
    [InlineData("ssT", "IEnumerableSkipTakeIterator", "count 2")]
    [InlineData("WTT", "IEnumerableSkipTakeIterator", "count 1,2")]
    [InlineData("WTvT", "IEnumerableSkipTakeIterator", "count 1;count 3")]
    [InlineData("WTvW", "IEnumerableWhereIterator", "count 1")]
    public void ACountIsPartOfTheObjectTheCompactLibraryBoundsWithIt(string chain, string built, string groups)
    {
        var form = Assert.Single(new SizeOptGrowth(Plan(chain, TerminalKind.Count)).Grown()!.Forms);

        Assert.Equal(built, form.Built.ReferenceClass);
        Assert.Equal(groups, string.Join(";", form.Groups.Select(
            group => (group.Window ? "window " : "count ") + string.Join(",", group.Links))));
    }

    // A Skip of nothing hands its source on, and only Last, ElementAt and a list that changes can tell.
    [Theory]
    [InlineData("WK", TerminalKind.Sum, RootKind.List, 1)]
    [InlineData("vK", TerminalKind.Sum, RootKind.Array, 1)]
    [InlineData("vK", TerminalKind.Sum, RootKind.List, 2)]
    [InlineData("vK", TerminalKind.Last, RootKind.Array, 2)]
    [InlineData("vsK", TerminalKind.Last, RootKind.Array, 2)]
    [InlineData("vsK", TerminalKind.ElementAt, RootKind.Array, 1)]
    [InlineData("vKsK", TerminalKind.Sum, RootKind.Array, 2)]
    public void ASkipThatMaySkipNothingAsksOnlyWhereTheAnswerDiffers(
        string chain,
        TerminalKind terminal,
        RootKind root,
        int forms)
    {
        Assert.Equal(forms, new SizeOptGrowth(Plan(chain, terminal) with { Root = root }).Grown()!.Forms.Count());
    }

    [Fact]
    public void ASkipBoundedByATakeBeforeASelectIsTestedByTheTerminalWhileTheSwitchIsOn()
    {
        var text = Emitter.Emit(Plan("WTvK", TerminalKind.Count)).Render();

        Assert.Contains("!Mode.IsSizeOptimized", text, StringComparison.Ordinal);
        Assert.DoesNotContain("!Mode.IsSizeOptimized", Emitter.Emit(Plan("WTKv", TerminalKind.Count)).Render(),
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("u", 1)]
    [InlineData("uu", 1)]
    [InlineData("uuu", 2)]
    [InlineData("uuuu", 3)]
    [InlineData("Wu", 1)]
    [InlineData("Wuu", 2)]
    [InlineData("uuW", 1)]
    [InlineData("uuuv", 1)]
    [InlineData("uuuuu", 4)]
    [InlineData("uuuuuuuu", 7)]
    public void OnlyASelectThatMayBeCombinedAsksForTheKindOfItsResult(string chain, int starts)
    {
        var plan = Plan(chain, TerminalKind.ElementAt);
        var tree = new SizeOptGrowth(plan).Grown()!;

        Assert.Equal(starts, 1 + Assert.Single(tree.Forms).Undecided.Count);
        Assert.Equal(starts > 1, tree.AsksForTypes(plan));
        var collected = Plan(chain, TerminalKind.ToArray);
        Assert.False(new SizeOptGrowth(collected).Grown()!.AsksForTypes(collected));
    }

    [Theory]
    [InlineData("uuuuuu", TerminalKind.Last)]
    [InlineData("uuuuuuuu", TerminalKind.LastOrDefault)]
    [InlineData("Wuuuuu", TerminalKind.ElementAt)]
    [InlineData("Wuuuuuuuu", TerminalKind.ElementAtOrDefault)]
    public void ALongRunOfOpenSelectsHasOneSecondBodyAndNeverCallsSystemLinq(string chain, TerminalKind terminal)
    {
        var text = Emitter.Emit(Plan(chain, terminal)).Render();

        var body = Assert.Single(Named(text, terminal.ToString() + chain.Length + "Compact")).Body!;
        Assert.Single(body.DescendantNodes(), node => node is ForStatementSyntax or WhileStatementSyntax);
        Assert.Contains("Mode.IsValue<", body.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("global::System.Linq.Enumerable", text, StringComparison.Ordinal);
    }

    // A Take behind a Skip builds one object whether the Skip skips or not, so the call is asked nothing.
    [Theory]
    [InlineData(7)]
    [InlineData(22)]
    public void ARunOfSkipsWithATakeBehindItDoesNotMakeAChainTooLargeForASecondBody(int runs)
    {
        var plan = Plan(string.Concat(Enumerable.Repeat("vKT", runs)), TerminalKind.Count);

        var tree = new SizeOptGrowth(plan).Grown()!;

        Assert.Null(tree.Test);
        Assert.Equal(runs, Assert.Single(tree.Forms).Groups.Count);
    }

    [Theory]
    [InlineData(6, true)]
    [InlineData(7, false)]
    public void OnlyRunsOfSkipsBetweenSelectsMakeAChainTooLargeForASecondBody(int runs, bool grown)
    {
        var plan = Plan(string.Concat(Enumerable.Repeat("vK", runs)), TerminalKind.ElementAt);

        Assert.Equal(grown, new SizeOptGrowth(plan).Grown() is not null);
    }

    [Theory]
    [InlineData("int", true)]
    [InlineData("int?", true)]
    [InlineData("(int, string)", true)]
    [InlineData("(int, string)[]", false)]
    [InlineData("string", false)]
    [InlineData("string?", false)]
    [InlineData("int[]", false)]
    [InlineData("int?[]?", false)]
    [InlineData("object", false)]
    [InlineData("global::Point", null)]
    [InlineData("T", null)]
    [InlineData("T?", null)]
    public void TheTextOfATypeTellsAValueTypeWhereItCan(string text, bool? known)
    {
        Assert.Equal(known, ValueTypes.Known(text));
    }

    [Theory]
    [InlineData("W", TerminalKind.Count)]
    [InlineData("W", TerminalKind.ToArray)]
    [InlineData("Wv", TerminalKind.Sum)]
    [InlineData("vW", TerminalKind.First)]
    [InlineData("vWs", TerminalKind.Last)]
    [InlineData("Ws", TerminalKind.Contains)]
    public void AnArrayChainThatReadsAlikeInBothModesHasOneBodyAndDoesNotReadTheSwitch(
        string chain,
        TerminalKind terminal)
    {
        var text = Emitter.Emit(Plan(chain, terminal)).Render();

        Assert.DoesNotContain("IsSizeOptimized", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Compact", text, StringComparison.Ordinal);
    }

    // The two libraries differ here only in the message of a raise over an empty array (LINQ-568).
    [Theory]
    [InlineData("v", TerminalKind.Max)]
    [InlineData("Ws", TerminalKind.ElementAt)]
    public void AnArrayChainThatRaisesOtherwiseHasOneBodyAndReadsTheSwitchInTheRaiseAlone(
        string chain,
        TerminalKind terminal)
    {
        var text = Emitter.Emit(Plan(chain, terminal)).Render();

        Assert.Equal(2, text.Split("System.Linq.Enumerable.IsSizeOptimized").Length);
        Assert.DoesNotContain("Mode.IsSizeOptimized", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Compact", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("W", TerminalKind.Last)]
    [InlineData("W", TerminalKind.ToList)]
    [InlineData("v", TerminalKind.Any)]
    [InlineData("v", TerminalKind.Last)]
    [InlineData("v", TerminalKind.ElementAt)]
    [InlineData("v", TerminalKind.ToArray)]
    public void AnArrayChainThatReadsOtherwiseHasASecondBodyAndNeverCallsSystemLinq(string chain, TerminalKind terminal)
    {
        var text = Emitter.Emit(Plan(chain, terminal)).Render();

        Assert.Single(Named(text, terminal + "1Compact"));
        Assert.DoesNotContain("global::System.Linq.Enumerable", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(TerminalKind.Sum, false)]
    [InlineData(TerminalKind.CountPredicate, false)]
    [InlineData(TerminalKind.Count, true)]
    [InlineData(TerminalKind.ToList, true)]
    [InlineData(TerminalKind.First, true)]
    public void AListChainLeavesASubclassToSystemLinqAndHasASecondBodyWhereItReadTheStorage(
        TerminalKind terminal,
        bool second)
    {
        var text = Emitter.Emit(Plan("W", terminal) with { Root = RootKind.List }).Render();

        Assert.Equal(second ? 1 : 0, Named(text, terminal + "1Compact").Count());
        Assert.Contains("return global::System.Linq.Enumerable.Where<", text, StringComparison.Ordinal);
        Assert.Contains(
            "return global::System.Linq.Enumerable." + TerminalForms.Method(terminal), text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("A", RootKind.Array, TerminalKind.Sum)]
    [InlineData("P", RootKind.List, TerminalKind.Count)]
    [InlineData("A", RootKind.Array, TerminalKind.First)]
    [InlineData("P", RootKind.List, TerminalKind.Last)]
    [InlineData("C", RootKind.List, TerminalKind.ElementAt)]
    public void AnAppendOrAPrependHasOneBodyAndDoesNotReadTheSwitch(string chain, RootKind root, TerminalKind terminal)
    {
        var text = Own(Emitter.Emit(EmitterPlans.Build(chain, terminal) with { Root = root }).Render());

        Assert.DoesNotContain("IsSizeOptimized", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Compact", text, StringComparison.Ordinal);
    }

    // Only an exit that walks nothing differs behind a range: the switch turns it off and the body stays one.
    [Theory]
    [InlineData("WKR", TerminalKind.First)]
    [InlineData("WKR", TerminalKind.FirstOrDefault)]
    [InlineData("WKR", TerminalKind.Any)]
    [InlineData("WWKKR", TerminalKind.First)]
    public void ARangeBehindASkippedFilterHasOneBodyWithAnExitTheSwitchTurnsOff(string chain, TerminalKind terminal)
    {
        var text = Emitter.Emit(EmitterPlans.Build(chain, terminal)).Render();

        Assert.Contains("if (Mode.IsSizeOptimized && ", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Compact", text, StringComparison.Ordinal);
        Assert.DoesNotContain("global::System.Linq.Enumerable.", text, StringComparison.Ordinal);
    }

    // Contains under the switch streams in the order of the chain; a list under a lambda link keeps a way out.
    [Theory]
    [InlineData("WA", RootKind.Array, 1)]
    [InlineData("CWA", RootKind.Array, 1)]
    [InlineData("CSA", RootKind.List, 2)]
    [InlineData("CC", RootKind.Array, 1)]
    [InlineData("LLL", RootKind.List, 1)]
    [InlineData("PCC", RootKind.Array, 1)]
    [InlineData("CWCC", RootKind.List, 2)]
    public void ContainsBehindWrappersAskedOutOfOrderByDefaultHasASecondBody(string chain, RootKind root, int calls)
    {
        var text = Emitter.Emit(EmitterPlans.Build(chain, TerminalKind.Contains) with { Root = root }).Render();

        Assert.Single(Named(text, "Contains" + chain.Length + "Compact"));
        Assert.Equal(calls, text.Split("return global::System.Linq.Enumerable.Contains<").Length - 1);
    }

    // One operand behind prepended items is asked in order by both libraries.
    [Theory]
    [InlineData("C")]
    [InlineData("PC")]
    [InlineData("CP")]
    [InlineData("CPC")]
    public void ContainsBehindWrappersAskedInOrderHasOneBody(string chain)
    {
        var text = Emitter.Emit(EmitterPlans.Build(chain, TerminalKind.Contains)).Render();

        Assert.DoesNotContain("IsSizeOptimized", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Compact", text, StringComparison.Ordinal);
    }

    // The compact library makes the list of an Append, a Prepend or a Concat by new List<T>(source), which grows.
    [Theory]
    [InlineData("C", RootKind.List)]
    public void AListOfOneItemOrOperandIsMadeBySystemLinqWhileTheSwitchIsOn(string chain, RootKind root)
    {
        var text = Emitter.Emit(EmitterPlans.Build(chain, TerminalKind.ToList) with { Root = root }).Render();

        Assert.Contains("Mode.IsSizeOptimized", text, StringComparison.Ordinal);
        Assert.Contains("return global::System.Linq.Enumerable.ToList<", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Compact", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(TerminalKind.Count)]
    [InlineData(TerminalKind.First)]
    [InlineData(TerminalKind.Sum)]
    [InlineData(TerminalKind.ToList)]
    public void ABareTerminalOverACollectionDoesNotReadTheSwitch(TerminalKind terminal)
    {
        var plan = Plan(string.Empty, terminal) with { Root = RootKind.Collection, Collection = Set() };

        var text = Emitter.Emit(plan).Render();

        Assert.DoesNotContain("IsSizeOptimized", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("W", TerminalKind.Count, 0)]
    [InlineData("Wv", TerminalKind.Sum, 0)]
    [InlineData("W", TerminalKind.ToList, 1)]
    [InlineData("vv", TerminalKind.Last, 1)]
    [InlineData("Wv", TerminalKind.Last, 1)]
    [InlineData("Ws", TerminalKind.Last, 0)]
    public void AChainOverACollectionLeavesOnlyAListToSystemLinqAndHasASecondBodyWhereItReadsOtherwise(
        string chain,
        TerminalKind terminal,
        int second)
    {
        var plan = Plan(chain, terminal) with { Root = RootKind.Collection, Collection = Set() };

        var text = Emitter.Emit(plan).Render();

        Assert.Equal(second, Named(text, terminal.ToString() + chain.Length + "Compact").Count());
        Assert.Contains("as global::System.Collections.Generic.IList<int>", text, StringComparison.Ordinal);
    }

    // .NET 11 disposes what its compact Where and Select take through the interface.
    [Theory]
    [InlineData("W", TerminalKind.ToList, 1)]
    [InlineData("W", TerminalKind.Sum, 0)]
    [InlineData("v", TerminalKind.Last, 1)]
    [InlineData("v", TerminalKind.Count, 1)]
    public void AChainOverAnIndexedCollectionKeepsGeneratedBodiesInBothSwitchPositions(
        string chain,
        TerminalKind terminal,
        int second)
    {
        var text = Emitter.Emit(Indexed(chain, terminal, 11)).Render();

        Assert.Equal(second, Named(text, terminal + "1Compact").Count());
        Assert.DoesNotContain("global::System.Linq.Enumerable.", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("W", TerminalKind.ToList)]
    [InlineData("W", TerminalKind.Sum)]
    [InlineData("v", TerminalKind.Last)]
    [InlineData("v", TerminalKind.Count)]
    public void AChainOverAnIndexedCollectionIsSystemLinqsUnderTheSwitchWhereDotNetTenDisposesNothing(
        string chain,
        TerminalKind terminal)
    {
        var text = Emitter.Emit(Indexed(chain, terminal, 10)).Render();

        Assert.Empty(Named(text, terminal + "1Compact"));
        Assert.Contains(
            "return global::System.Linq.Enumerable." + TerminalForms.Method(terminal), text, StringComparison.Ordinal);
    }

    [Fact]
    public void TheCompactCountOverAnIndexedCollectionCountsWhatItEnumerates()
    {
        var text = Emitter.Emit(Indexed("v", TerminalKind.Count, 11)).Render();

        Assert.Contains("checked(", Named(text, "Count1Compact").Single().ToString(), StringComparison.Ordinal);
    }

    private static ChainPlan Indexed(string chain, TerminalKind terminal, int major)
    {
        var held = new CollectionRoot(
            "global::System.Collections.Generic.IList<" + CollectionRoot.ElementMark + ">",
            string.Empty,
            CollectionWalk.Interface,
            "Count",
            true,
            true);
        var plan = Plan(chain, terminal);
        return plan with
        {
            Root = RootKind.Listed,
            Collection = held,
            Terminal = plan.Terminal with { LinqMajor = major },
        };
    }

    // new List<T>(source) over the iterator grows by Add, and First reads the sequence, so each has its own body.
    [Theory]
    [InlineData("A", RootKind.Array, TerminalKind.ToList)]
    [InlineData("A", RootKind.List, TerminalKind.ToList)]
    [InlineData("P", RootKind.List, TerminalKind.ToList)]
    [InlineData("L", RootKind.List, TerminalKind.ToList)]
    [InlineData("RP", RootKind.Range, TerminalKind.ToArray)]
    [InlineData("EA", RootKind.Repeat, TerminalKind.Any)]
    public void AWrapperThatTheCompactLibraryEnumeratesHasASecondBodyAndNeverCallsSystemLinqUnderTheSwitch(
        string chain,
        RootKind root,
        TerminalKind terminal)
    {
        var text = Own(Emitter.Emit(EmitterPlans.Build(chain, terminal) with { Root = root }).Render());

        Assert.Single(Named(text, terminal + "1Compact"));
        Assert.Contains("Mode.IsSizeOptimized", text, StringComparison.Ordinal);
        Assert.DoesNotContain(
            "return global::System.Linq.Enumerable." + TerminalForms.Method(terminal) + "<",
            text,
            StringComparison.Ordinal);
    }

    private static CollectionRoot Set() => new(
        "global::System.Collections.Generic.HashSet<" + CollectionRoot.ElementMark + ">",
        string.Empty,
        CollectionWalk.Enumerator,
        "Count",
        false,
        true);

    // The chain's own code: a List<T> root also declares the twin a run-time subclass takes, in a namespace of F.
    private static string Own(string text) =>
        CSharpSyntaxTree.ParseText(text, new CSharpParseOptions(LanguageVersion.Latest)).GetRoot().DescendantNodes()
            .OfType<NamespaceDeclarationSyntax>().Single(space =>
                space.Name.ToString().StartsWith(Emitter.GeneratedNamespace, StringComparison.Ordinal)
                && !space.Name.ToString().EndsWith('F'))
            .ToString();

    private static IEnumerable<MethodDeclarationSyntax> Named(string text, string name) =>
        CSharpSyntaxTree.ParseText(text, new CSharpParseOptions(LanguageVersion.Latest)).GetRoot().DescendantNodes()
            .OfType<MethodDeclarationSyntax>().Where(method => method.Identifier.Text == name);

    private static ChainPlan Plan(string chain, TerminalKind terminal)
    {
        var stages = new List<Stage>();
        var element = "int";
        foreach (var letter in chain)
        {
            if (letter is 'K' or 'T')
            {
                var count = letter == 'K' ? OperatorKind.Skip : OperatorKind.Take;
                stages.Add(new Stage(count, ArgumentKind.Count, "int", element, EmitterPlans.At(stages.Count)));
                continue;
            }

            var result = letter switch { 'v' => "int", 's' => "string", 'u' => "global::Unknown", _ => element };
            var op = letter == 'W' ? OperatorKind.Where : OperatorKind.Select;
            var function = "global::System.Func<" + element + ", " + (letter == 'W' ? "bool" : result) + ">";
            stages.Add(new Stage(op, ArgumentKind.Delegate, function, result, EmitterPlans.At(stages.Count)));
            element = result;
        }

        var closed = EmitterPlans.Build("W", terminal, element).Terminal;
        return new ChainPlan(
            RootKind.Array, "int", [.. stages], closed with { Location = EmitterPlans.At(stages.Count) }, []);
    }
}
