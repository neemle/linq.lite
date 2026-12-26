using LinqLite.Emit;
using LinqLite.Emit.Core;
using LinqLite.Integration.Tests;
using Xunit;

namespace LinqLite.Integration;

// The adapter to CorePlan: what it takes, the reason it names for the rest, what it reads from the unit table.
public sealed class CorePlanTests
{
    private static readonly Location Clause = new(1, "data-clause", "Program.cs(5,1)", SiteKind.QueryClause);

    private static readonly Dictionary<string, Func<ChainPlan, ChainPlan>> Variations = new()
    {
        ["off"] = plan => plan with { Core = false },
        ["older"] = plan => plan with { Language = LanguageForm.Older },
        ["generic"] = plan => plan with { TypeParameters = EquatableArray.From(new[] { new TypeParameter("T") }) },
        ["unwritten"] = plan => plan with { Unwritten = "hidden" },
        ["pointer"] = plan => plan with { ElementType = "int*" },
        ["opened"] = plan => plan with { Opening = new SourceCall("Cast", plan.Terminal.Location, "int", false) },
        ["immutable"] = plan => plan with { Collection = CollectionRoot.OwnList },
        ["bare"] = plan => plan with { Stages = default },
        ["clause"] = plan => Linked(plan, link => link with { Location = Clause }),
        ["clause-end"] = plan => plan with { Terminal = plan.Terminal with { Location = Clause } },
        ["zip"] = plan => Linked(plan, link => link with { Operator = OperatorKind.Zip }),
        ["count-argument"] = plan => Linked(plan, link => link with { ArgumentKind = ArgumentKind.Count }),
        ["second-argument"] = plan => Linked(plan, link => link with
        {
            Rest = EquatableArray.From(new[] { new StageArgument(ArgumentKind.Comparer, "object", "comparer") }),
        }),
        ["from-end"] = plan => Linked(plan, link => link with { Origin = OperatorKind.TakeLast }),
        ["viewed"] = plan => Linked(plan, link => link with { Viewed = true }),
        ["viewed-end"] = plan => plan with { Terminal = plan.Terminal with { Viewed = true } },
        ["overload"] = plan => Linked(plan, link => link with { OverArray = true }),
        ["erased"] = plan => Linked(plan, link => link with { ErasedKey = true }),
        ["long-name"] = plan => Linked(plan, link => link with { ResultElementType = new string('A', 2000) }),
        ["pairs"] = plan => plan with { Terminal = plan.Terminal with { SourceElement = "int" } },
    };

    [Theory]
    [InlineData("W")]
    [InlineData("S")]
    [InlineData("WS")]
    [InlineData("SWSW")]
    public void AChainOverEveryRootOfTheCoreIsTakenWithItsSource(string chain)
    {
        var roots = new[]
        {
            (RootKind.Array, SourceKind.Array), (RootKind.List, SourceKind.List),
            (RootKind.Range, SourceKind.Range), (RootKind.Repeat, SourceKind.Repeat),
        };
        foreach (var (root, source) in roots)
        {
            var plan = Chain(chain) with { Root = root };
            var planned = CorePlanner.Of(plan);

            Assert.True(CoreSources.Has(source));
            Assert.Null(CorePlanner.Refusal(plan));
            var segment = Assert.Single(planned!.Segments);
            Assert.Equal(source, segment.Source.Kind);
            Assert.Equal(Enumerable.Range(0, chain.Length), segment.Stages.Select(node => node.Link));
        }
    }

    [Fact]
    public void ATerminalThatSpellsTheLastElementIsTaken()
    {
        var plan = Chain("WS", TerminalKind.LongCount);
        var spelled = plan with
        {
            Terminal = plan.Terminal with { SourceElement = plan.Stages[1].ResultElementType },
        };

        Assert.Null(CorePlanner.Refusal(spelled));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("comparer")]
    public void ADictionaryOfPairsIsRefused(string? argument)
    {
        var plan = Chain("WS", TerminalKind.ToDictionary);
        var arguments = argument is null
            ? default
            : EquatableArray.From(new[] { new TerminalArgument(argument, "int") });
        plan = plan with
        {
            Terminal = plan.Terminal with { Arguments = arguments, SourceElement = plan.Stages[1].ResultElementType },
        };

        Assert.Equal(CoreRefusal.PairSource, CorePlanner.Refusal(plan));
    }

    [Fact]
    public void ATerminalIsTakenWithItsArgumentsExactlyWhereItsSinkExists() =>
        Assert.All(Enum.GetValues<TerminalKind>(), kind =>
        {
            var plan = Chain("WS");
            var arguments = EquatableArray.From(new[] { new TerminalArgument("value", "int") });
            plan = plan with { Terminal = plan.Terminal with { Kind = kind, Arguments = arguments } };

            Assert.Equal(CoreSinks.Has(kind) ? null : CoreRefusal.NoSink, CorePlanner.Refusal(plan));
            Assert.Equal(CoreSinks.Has(kind) ? arguments : null, CorePlanner.Of(plan)?.Sink.Arguments);
        });

    [Theory]
    [InlineData("off", "SwitchedOff")]
    [InlineData("older", "OlderLanguage")]
    [InlineData("generic", "OpenSite")]
    [InlineData("unwritten", "UnwrittenType")]
    [InlineData("pointer", "PointerElement")]
    [InlineData("opened", "OpenedRoot")]
    [InlineData("immutable", "UnmappedRoot")]
    [InlineData("bare", "NoLink")]
    [InlineData("clause", "QueryClause")]
    [InlineData("clause-end", "QueryClause")]
    [InlineData("zip", "NoLinkRole")]
    [InlineData("count-argument", "LinkArgument")]
    [InlineData("second-argument", "LinkArgument")]
    [InlineData("from-end", "CountedFromEnd")]
    [InlineData("viewed", "WiderRead")]
    [InlineData("viewed-end", "WiderRead")]
    [InlineData("overload", "ArrayOverload")]
    [InlineData("erased", "ErasedKey")]
    [InlineData("long-name", "NameTooLong")]
    [InlineData("pairs", "SourceElement")]
    public void EveryOtherChainIsRefusedByName(string varied, string reason)
    {
        var plan = Variations[varied](Chain("WS"));

        Assert.Equal(reason, CorePlanner.Refusal(plan).ToString());
        Assert.Null(CorePlanner.Of(plan));
    }

    // K is Skip and T is Take. Lists are link positions: those in a window, those whose selector is left out.
    [Theory]
    [InlineData("S", TerminalKind.Any, "", "0")]
    [InlineData("SS", TerminalKind.Last, "", "0,1")]
    [InlineData("S", TerminalKind.ElementAt, "", "0")]
    [InlineData("S", TerminalKind.Count, "", "")]
    [InlineData("S", TerminalKind.First, "", "")]
    [InlineData("WS", TerminalKind.Any, "", "")]
    [InlineData("SW", TerminalKind.Last, "", "")]
    [InlineData("K", TerminalKind.Count, "0", "")]
    [InlineData("SK", TerminalKind.Count, "1", "0")]
    [InlineData("TS", TerminalKind.Count, "0", "1")]
    [InlineData("WK", TerminalKind.Count, "", "")]
    [InlineData("YS", TerminalKind.Last, "", "1")]
    public void TheUnitTableNamesTheWindowAndTheSelectorsLeftOut(
        string chain,
        TerminalKind terminal,
        string window,
        string elided)
    {
        var segment = Assert.Single(CorePlanner.Segments(Chain(chain, terminal), SourceKind.Array, _ => false));
        var entered = segment.Entering(new Capabilities(CountCost.Free, AccessKind.Indexed, ElementOrder.Source));

        Assert.Equal(window, string.Join(",", entered.Window));
        Assert.Equal(elided, string.Join(",", entered.Elided));
    }

    [Fact]
    public void ALinkThatBarsEndsItsSegmentAndTheNextReadsItsBuffer()
    {
        var segments = CorePlanner.Segments(Chain("WSW"), SourceKind.Array, kind => kind == OperatorKind.Select);

        Assert.Equal(2, segments.Length);
        Assert.Equal([0], segments[0].Stages.Select(node => node.Link));
        Assert.Equal(1, segments[0].Barrier!.Link);
        Assert.Equal(SourceKind.Buffer, segments[1].Source.Kind);
        Assert.Equal(segments[0].Barrier!.Output, segments[1].Source.Element);
        Assert.Equal([2], segments[1].Stages.Select(node => node.Link));
        Assert.Null(segments[1].Barrier);
    }

    [Fact]
    public void ThePlanNamesNoOperatorAndNoTerminalOfItsOwn()
    {
        var files = Directory.GetFiles(Path.Join(RepoRoot.Find(), "src", "Emit", "Core", "Plan"), "*.cs");

        Assert.NotEmpty(files);
        Assert.All(files, file => Assert.All(
            new[] { "OperatorKind.", "TerminalKind." },
            named => Assert.DoesNotContain(named, File.ReadAllText(file), StringComparison.Ordinal)));
    }

    private static ChainPlan Chain(string chain, TerminalKind terminal = TerminalKind.Count) =>
        EmitterPlans.Build(chain, terminal) with { Core = true };

    private static ChainPlan Linked(ChainPlan plan, Func<Stage, Stage> varied) =>
        plan with { Stages = EquatableArray.From(plan.Stages.Skip(1).Prepend(varied(plan.Stages[0]))) };
}
