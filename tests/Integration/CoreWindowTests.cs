using LinqLite.Emit;
using LinqLite.Emit.Core;
using LinqLite.Integration.Tests;
using Xunit;

namespace LinqLite.Integration;

// The windows of the new core: every count chain it takes, built and run against System.Linq; K is Skip, T is Take.
[SharedFixture(nameof(CoreWindowTests))]
public sealed class CoreWindowTests
{
    private const int Draws = 400;

    private const int Sizes = 7;

    private static readonly string[] Chains =
    [
        "K", "T", "KT", "TK", "KK", "TT", "SK", "KS", "ST", "TS", "SKT", "KST", "SKST", "KW", "TW", "SKW", "KTWS",
        "WK", "WT", "WKT", "SWKT", "WKST", "WTSW", "KWKT", "WKWK", "WSK", "WTK", "WSTK", "SWK", "KWK", "WTS",
        "WST", "WTKK", "WKWT", "WTWK", "WSKS",
    ];

    private static readonly Lazy<PlanConsumer> Compiled = new(() => new PlanConsumer(Sites()));

    public static TheoryData<TerminalKind, string> EverySink => PlanDifferentialTests.EverySink;

    [Theory]
    [MemberData(nameof(EverySink))]
    public void EveryWindowOfASinkAnswersAsSystemLinqDoes(TerminalKind sink, string source)
    {
        var kind = Enum.Parse<SourceKind>(source);
        var consumer = Compiled.Value;
        var chosen = Enumerable.Range(0, consumer.Sites.Count)
            .Where(at => consumer.Sites[at].Sink == sink && consumer.Sites[at].Source == kind)
            .ToList();

        Assert.NotEmpty(chosen);
        Assert.All(chosen, at =>
        {
            var difference = consumer.FirstDifference(at, Situations(consumer.Sites[at], at));
            Assert.True(difference is null, difference);
        });
    }

    [Theory]
    [MemberData(nameof(EverySink))]
    public void AWindowOfASinkAllocatesLessThanSystemLinq(TerminalKind sink, string source)
    {
        var kind = Enum.Parse<SourceKind>(source);
        var consumer = Compiled.Value;
        var chosen = Enumerable.Range(0, consumer.Sites.Count)
            .Where(at => consumer.Sites[at].Sink == sink && consumer.Sites[at].Source == kind);

        Assert.All(chosen, at => Assert.All(Calm(consumer.Sites[at]), situation =>
        {
            if (consumer.Allocated(at, situation) is { } bytes)
            {
                var told = $"{consumer.Sites[at]}, {situation}, counts {string.Join(",", situation.Counts)}: "
                    + $"System.Linq {bytes.Linq}, the old emitter {bytes.Old}, the core {bytes.Core}";
                var filled = situation.Size == 5 && situation.Counts[0] == 1;
                Assert.True(filled ? bytes.Core < bytes.Linq : bytes.Core <= bytes.Linq, told);
                Assert.True(bytes.Core <= bytes.Old, told);
            }
        }));
    }

    [Theory]
    [InlineData("WT", TerminalKind.ElementAt, RootKind.Range, "ClosedWindow")]
    [InlineData("WK", TerminalKind.Last, RootKind.Array, "ClosedWindow")]
    [InlineData("WK", TerminalKind.ToList, RootKind.List, "ClosedWindow")]
    [InlineData("WSK", TerminalKind.First, RootKind.Array, "ClosedWindow")]
    [InlineData("WSKS", TerminalKind.Any, RootKind.Range, "ClosedWindow")]
    [InlineData("WTS", TerminalKind.Last, RootKind.Array, "ClosedWindow")]
    [InlineData("WKWT", TerminalKind.Any, RootKind.List, "ClosedWindow")]
    [InlineData("KSW", TerminalKind.SequenceEqual, RootKind.List, "WindowComparison")]
    [InlineData("SK", TerminalKind.Count, RootKind.List, "MappedListSkip")]
    [InlineData("SKWS", TerminalKind.ToArray, RootKind.List, "MappedListSkip")]
    [InlineData("R", TerminalKind.Count, RootKind.Array, "NoLinkRole")]
    public void AWindowTheCoreDoesNotWriteStaysOutByName(
        string chain,
        TerminalKind sink,
        RootKind root,
        string reason)
    {
        var plan = Planned(chain, sink, root);

        Assert.Equal(reason, CorePlanner.Refusal(plan).ToString());
        Assert.Null(CorePlanner.Of(plan));
    }

    [Theory]
    [InlineData("KSTW", "0,2")]
    [InlineData("SKTS", "1,2")]
    [InlineData("S", "")]
    public void TheCountLinksInFrontOfAFilterAreTheWindow(string chain, string window)
    {
        var plan = CorePlanner.Of(Planned(chain, TerminalKind.Count, RootKind.Array));

        Assert.Equal(window, string.Join(",", plan!.First.Window));
        Assert.Equal(chain.Length, plan.Links.Length);
    }

    private static ChainPlan Planned(string chain, TerminalKind sink, RootKind root)
    {
        var marker = root switch { RootKind.Range => "R", RootKind.Repeat => "E", _ => "." };
        return EmitterPlans.Build(marker + chain, sink) with { Core = true, Root = root };
    }

    private static List<PlanSite> Sites() =>
    [
        .. PlanInterpreter.Sinks.SelectMany(sink => PlanInterpreter.Sources.SelectMany(source => Chains
            .Where(links => PlanWorld.Fits(links, sink))
            .Where(links => CoreEmitter.Renders([Planned(links, sink, Enum.Parse<RootKind>(source.ToString()))]))
            .Select(links => new PlanSite(links, sink, source)))),
    ];

    private static IEnumerable<PlanSituation> Calm(PlanSite site) =>
        from size in new[] { 0, 1, 5 }
        from count in new[] { -1, 0, 1, 3, int.MaxValue }
        from shape in site.Sink == TerminalKind.SequenceEqual ? new[] { 0, 1, 2 } : [0]
        select new PlanSituation(size, ulong.MaxValue)
        {
            Source = site.Source,
            Counts = [.. site.Links.Select(_ => count)],
            Second = 1,
            Shape = shape,
        };

    private static IEnumerable<PlanSituation> Situations(PlanSite site, int seed)
    {
        var random = new Random(seed);
        for (var draw = 0; draw < Draws; draw++)
        {
            var size = random.Next(Sizes);
            int[] numbers = [int.MinValue, -1, 0, 1, 2, 3, size - 1, size, size + 1, int.MaxValue];
            var counts = site.Links.Select(_ => numbers[random.Next(numbers.Length)]).ToArray();
            var drawn = PlanDifferential.Draw(random, site.Links, site.Sink, site.Source);
            var resizes = random.Next(4) == 0 ? (random.Next(2) * 2) - 1 : 0;
            var situation = drawn with { Size = size, Counts = counts, Resizes = resizes };
            yield return site.Sink == TerminalKind.SequenceEqual
                ? situation with { Shape = random.Next(5), From = random.Next(3) }
                : situation;
        }
    }
}
