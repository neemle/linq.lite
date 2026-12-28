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
        ["Any makes the first element of a cheap count"] = PlanLaws.Honest with { AnyReadsACheapCount = false },
        ["a list is always walked by its enumerator"] = PlanLaws.Honest with { View = plan => plan.Segments[0] },
        ["an empty list is taken for an empty array"] =
            PlanLaws.Honest with { TakesAnEmptyListForAnEmptyArray = true },
    };

    [Theory]
    [InlineData("a known count is never walked")]
    [InlineData("a filter keeps the count and the positions")]
    [InlineData("the stages run one after another")]
    [InlineData("a null lambda is found by the terminal")]
    [InlineData("every null lambda is a predicate")]
    [InlineData("an empty answer is a new array")]
    [InlineData("Any makes the first element of a cheap count")]
    [InlineData("a list is always walked by its enumerator")]
    [InlineData("an empty list is taken for an empty array")]
    public void AWrongLawInTheInterpreterIsCaught(string law)
    {
        var found = PlanInterpreter.Sources.SelectMany(source => PlanDifferential.Chains(2)
            .SelectMany(links => PlanInterpreter.Sinks
                .Where(sink => links.Length > 0 && PlanWorld.Fits(links, sink))
                .Select(sink => PlanDifferential.FirstDifference(
                    PlanDifferential.Plan(links, sink, source)!,
                    links,
                    PlanDifferential.Exhaustive(links, sink, source),
                    Mutants[law]))));

        Assert.Contains(found, difference => difference is not null);
    }
}
