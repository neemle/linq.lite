using LinqLite.Emit;
using LinqLite.Emit.Core;
using Xunit;

namespace LinqLite.Integration.Tests;

// The kernels the renderer writes, run against System.Linq: a broken stage, sink or frame is a difference here.
[SharedFixture(nameof(PlanRendererTests))]
public sealed class PlanRendererTests
{
    // Up to this length a site runs every situation; a longer chain runs a drawn sample.
    private const int ExhaustiveLength = 2;

    private const int LongLength = 3;

    private const int Draws = 200;

    private static readonly TerminalKind[] Longer =
        [TerminalKind.Count, TerminalKind.ToArray, .. PlanPosition.Kinds];

    private static readonly Lazy<PlanConsumer> Compiled = new(() => new PlanConsumer(Sites()));

    public static TheoryData<TerminalKind, string> EverySink => PlanDifferentialTests.EverySink;

    [Theory]
    [MemberData(nameof(EverySink))]
    public void EverySiteOfASinkAnswersAsSystemLinqDoes(TerminalKind sink, string source)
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

    private static IEnumerable<PlanSituation> Situations(PlanSite site, int seed)
    {
        if (site.Links.Length <= ExhaustiveLength)
        {
            return PlanDifferential.Exhaustive(site.Links, site.Sink, site.Source);
        }

        var random = new Random(seed);
        return Enumerable.Range(0, Draws)
            .Select(_ => PlanDifferential.Draw(random, site.Links, site.Sink, site.Source))
            .ToList();
    }

    private static List<PlanSite> Sites() =>
    [
        .. PlanInterpreter.Sinks.SelectMany(sink => PlanInterpreter.Sources.SelectMany(source => PlanDifferential
            .Chains(Longer.Contains(sink) ? LongLength : ExhaustiveLength)
            .Where(links => links.Length > 0 && PlanWorld.Fits(links, sink))
            .Select(links => new PlanSite(links, sink, source)))),
    ];
}
