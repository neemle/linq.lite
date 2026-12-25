using LinqLite.Emit.Core;
using Xunit;

namespace LinqLite.Integration.Tests;

// The mutant proof: the differential over the short chains finds a difference for each deliberately wrong law.
public sealed class PlanMutantTests
{
    private static readonly Dictionary<string, PlanLaws> Mutants = new()
    {
        ["a known count is never walked"] = PlanLaws.Honest with { WalksAKnownCount = false },
        ["a filter keeps the count and the positions"] = PlanLaws.Honest with
        {
            Capabilities = segment => new LoopDriver(segment).Capabilities with
            {
                Count = CountCost.Walk,
                Access = AccessKind.Indexed,
            },
        },
        ["the stages run one after another"] = PlanLaws.Honest with { ElementByElement = false },
        ["a null lambda is found by the terminal"] = PlanLaws.Honest with { ChecksAtTheLink = false },
        ["every null lambda is a predicate"] = PlanLaws.Honest with { ParamName = _ => "predicate" },
        ["an empty answer is a new array"] = PlanLaws.Honest with { SharesTheEmptyArray = false },
    };

    [Theory]
    [InlineData("a known count is never walked")]
    [InlineData("a filter keeps the count and the positions")]
    [InlineData("the stages run one after another")]
    [InlineData("a null lambda is found by the terminal")]
    [InlineData("every null lambda is a predicate")]
    [InlineData("an empty answer is a new array")]
    public void AWrongLawInTheInterpreterIsCaught(string law)
    {
        var found = PlanDifferential.Chains(3).SelectMany(links => PlanInterpreter.Sinks.Select(sink =>
            PlanDifferential.Plan(links, sink) is { } plan
                ? PlanDifferential.FirstDifference(
                    plan, links, PlanDifferential.Exhaustive(links, sink), Mutants[law])
                : null));

        Assert.Contains(found, difference => difference is not null);
    }
}
