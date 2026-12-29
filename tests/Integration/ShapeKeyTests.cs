using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ShapeKeyTests
{
    private const string OneScope = "Sone";

    private static readonly Dictionary<string, string> TypeParameterNames = new()
    {
        ["T"] = "TFirst",
        ["U"] = "TSecond",
        ["V"] = "TThird",
        ["W"] = "TFourth",
        ["X"] = "TFifth",
    };

    private static readonly Lazy<List<OneSite>> Documents = new(() =>
        [.. PlanCorpus.Rows().Concat(PlanCorpus.Programs()).Select(OneSiteOf)]);

    [Fact]
    public void TwoPlansHaveTheSameKeyExactlyWhenTheirOneSiteDocumentsAreTheSame()
    {
        var shared = Documents.Value.Where(document => document.Key is not null).ToList();

        var byKey = Groups(shared, document => document.Key);

        Assert.Equal(Groups(shared, document => document.Text), byKey);
        Assert.Contains(byKey, group => group.Contains(','));
        Assert.True(byKey.Count > 1);
    }

    // The oracle is compiled in parts, so two of its documents in two parts are kept apart by this alone.
    [Fact]
    public void TwoKeysNeverNameOneScope()
    {
        var keys = Documents.Value.Select(document => document.Key).OfType<string>().Distinct().ToList();

        Assert.True(keys.Count > 1);
        Assert.Equal(keys.Count, keys.Select(key => Emitter.Scope(Emitter.KeyHash(key))).Distinct().Count());
    }

    [Fact]
    public void APlanHasNoKeyExactlyWhenItsDocumentKeepsTheSlotInItsType()
    {
        var perSite = Documents.Value.Where(document => document.Key is null).ToList();
        var shared = Documents.Value.Where(document => document.Key is not null).ToList();

        Assert.NotEmpty(perSite);
        Assert.NotEmpty(shared);
        Assert.All(perSite, document => Assert.True(GeneratedShapes.KeepsItsSlotInTheType(document.Text)));
        Assert.All(shared, document => Assert.False(GeneratedShapes.KeepsItsSlotInTheType(document.Text)));
    }

    [Fact]
    public void TheNamesOfTheCallersTypeParametersDoNotSeparateShapes()
    {
        var shared = Documents.Value
            .Where(document => document.Key is not null && document.Plan.TypeParameters.Length > 0)
            .Where(document => document.Plan.TypeParameters.All(one => TypeParameterNames.ContainsKey(one.Name)))
            .ToList();

        Assert.NotEmpty(shared);
        foreach (var document in shared)
        {
            var renamed = OneSiteOf(PlanCorpus.Renamed(document.Plan, TypeParameterNames));

            Assert.NotEqual(document.Plan, renamed.Plan);
            Assert.Equal(document.Key, renamed.Key);
            Assert.Equal(document.Text, renamed.Text);
        }
    }

    [Fact]
    public void TheLocationsOfASiteAreNotPartOfItsKey()
    {
        var shared = Documents.Value.Where(document => document.Key is not null).ToList();

        Assert.NotEmpty(shared);
        Assert.All(
            shared,
            document => Assert.Equal(document.Key, Emitter.ShareKey(PlanCorpus.AtOneLocation(document.Plan))));
    }

    [Fact]
    public void APlanThatTheEmitterRefusesHasNoKeyAndRaisesWhatTheEmitterRaises()
    {
        var bare = EmitterPlans.Build(string.Empty, TerminalKind.Count);
        var sum = EmitterPlans.Build("W", TerminalKind.Sum);
        var longs = sum with { ElementType = "long", Stages = [sum.Stages[0] with { ResultElementType = "long" }] };

        Assert.Throws<ArgumentException>(() => Emitter.ShareKey(bare));
        Assert.Throws<NotSupportedException>(() => Emitter.ShareKey(longs));
    }

    [Fact]
    public void TheSpacingOfATypeTextIsNotPartOfTheKeyButTheSeparationOfTwoNamesIs()
    {
        var plain = TupleSelect("(int a, string b)");
        var spaced = TupleSelect(" ( int a ,string b ) ");
        var glued = TupleSelect("(inta, string b)");

        Assert.All([plain, spaced, glued], plan => Assert.True(Emitter.Check(plan).Accepted));
        Assert.Equal(OneSiteOf(plain).Text, OneSiteOf(spaced).Text);
        Assert.Equal(OneSiteOf(plain).Key, OneSiteOf(spaced).Key);
        Assert.NotEqual(OneSiteOf(plain).Text, OneSiteOf(glued).Text);
        Assert.NotEqual(OneSiteOf(plain).Key, OneSiteOf(glued).Key);
    }

    private static ChainPlan TupleSelect(string result)
    {
        var plan = EmitterPlans.Build("S", TerminalKind.Count);
        return plan with
        {
            Stages =
            [
                plan.Stages[0] with
                {
                    ArgumentType = "global::System.Func<int, " + result + ">",
                    ResultElementType = result,
                },
            ],
        };
    }

    private static OneSite OneSiteOf(ChainPlan plan) =>
        new(plan, Emitter.ShareKey(plan), Emitter.Emit([PlanCorpus.AtOneLocation(plan)], OneScope).Render());

    private static List<string> Groups(IReadOnlyList<OneSite> documents, Func<OneSite, string?> by) =>
        [.. documents.Select((document, index) => (document, index)).GroupBy(pair => by(pair.document))
            .Select(group => string.Join(',', group.Select(pair => pair.index))).Order(StringComparer.Ordinal)];

    private sealed record OneSite(ChainPlan Plan, string? Key, string Text);
}
