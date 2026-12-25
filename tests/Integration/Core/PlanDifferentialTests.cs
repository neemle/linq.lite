using LinqLite.Emit;
using LinqLite.Emit.Core;
using Xunit;

namespace LinqLite.Integration.Tests;

// The plan of a chain the core takes, run in this process, against the same chain on System.Linq; nothing is built.
public sealed class PlanDifferentialTests
{
    private const int ShortLength = 3;

    private const int LongestLength = 10;

    private const int ChainsPerSeed = 200;

    private const int SituationsPerChain = 40;

    // A chain without links is compared once the adapter plans it; today it stays with the old emitter.
    public static TheoryData<string, TerminalKind> ShortChains
    {
        get
        {
            var data = new TheoryData<string, TerminalKind>();
            foreach (var links in PlanDifferential.Chains(ShortLength))
            {
                foreach (var sink in PlanInterpreter.Sinks)
                {
                    if (links.Length > 0 || PlanDifferential.Plan(links, sink) is not null)
                    {
                        data.Add(links, sink);
                    }
                }
            }

            return data;
        }
    }

    [Fact]
    public void EveryRoleTheCoreRegistersHasALawInTheInterpreter()
    {
        Assert.Equal(Enum.GetValues<SourceKind>().Where(CoreSources.Has), PlanInterpreter.Sources);
        Assert.Equal(Enum.GetValues<OperatorKind>().Where(CoreStages.Has), PlanInterpreter.Stages);
        Assert.Equal(Enum.GetValues<TerminalKind>().Where(CoreSinks.Has), PlanInterpreter.Sinks);
        Assert.Equal(PlanInterpreter.Stages.Length, PlanDifferential.Letters.Length);
    }

    [Theory]
    [MemberData(nameof(ShortChains))]
    public void EveryShortChainAnswersAsSystemLinqDoes(string links, TerminalKind sink)
    {
        var plan = PlanDifferential.Plan(links, sink);

        Assert.NotNull(plan);
        Assert.Null(PlanDifferential.FirstDifference(
            plan, links, PlanDifferential.Exhaustive(links, sink), PlanLaws.Honest));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    public void RandomLongerChainsAnswerAsSystemLinqDoes(int seed)
    {
        var random = new Random(seed);
        for (var chain = 0; chain < ChainsPerSeed; chain++)
        {
            var length = random.Next(ShortLength + 1, LongestLength + 1);
            var links = new string(random.GetItems<char>(PlanDifferential.Letters, length));
            var plan = PlanDifferential.Plan(links, random.GetItems(PlanInterpreter.Sinks, 1)[0]);
            var situations = Enumerable.Range(0, SituationsPerChain)
                .Select(_ => PlanDifferential.Draw(random, length))
                .ToList();

            Assert.NotNull(plan);
            Assert.Null(PlanDifferential.FirstDifference(plan, links, situations, PlanLaws.Honest));
        }
    }
}
