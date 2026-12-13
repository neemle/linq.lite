using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleSiteTextTests
{
    private const string KeepResult =
        "Trace.Keep(() => Trace.Show(result));\n            return Trace.Record(row.Id, Trace.Show(result)";

    private const string KeepFirst =
        "outcomes.Add(first is null ? \"-\" : Trace.Show(first));\n"
        + "        Trace.Keep(() => first is null ? \"-\" : Trace.Show(first));\n"
        + "        return Trace.Record(row.Id, string.Join(\"|\", outcomes));";

    private const string Snapshot = "var before = Trace.Snapshot(source);\n            var result = ";

    private const string Guard = "Trace.Show(result) + Trace.Guard(source, result, before));";

    private static readonly IReadOnlyList<ChainGroup> Groups = ChainGroups.From(OracleSet.Default.Chains());

    private static readonly string Source = DefaultOracle.Program.Source;

    private static readonly ChainFamily[] Rounds = [ChainFamily.Twice, ChainFamily.Recursive, ChainFamily.Configuring];

    private static readonly ChainFamily[] Unguarded =
        [ChainFamily.Twice, ChainFamily.Nested, ChainFamily.Recursive, ChainFamily.Configuring];

    private static int Count(string text, string token) => text.Split(token).Length - 1;

    private static IEnumerable<ChainGroup> Keepers() =>
        Groups.Where(group => group.Rowed && group.First.Terminal == TerminalKind.ToList);

    [Fact]
    public void EveryRowedSiteThatReturnsAListKeepsItThroughTheExactClosureOfItsKind()
    {
        var keepers = Keepers().ToList();
        var rounds = keepers.Count(group => Rounds.Contains(group.First.Family));

        Assert.NotEmpty(keepers);
        Assert.Equal(keepers.Count, Count(Source, "Trace.Keep("));
        Assert.Equal(rounds, Count(Source, KeepFirst));
        Assert.Equal(keepers.Count - rounds, Count(Source, KeepResult));
    }

    [Fact]
    public void EveryPlainSiteSnapshotsItsSourceBeforeTheChainAndGuardsItAfter()
    {
        var guarded = Groups.Count(group => !Unguarded.Contains(group.First.Family));

        Assert.NotEqual(0, guarded);
        Assert.Equal(guarded, Count(Source, "Trace.Snapshot(source)"));
        Assert.Equal(guarded, Count(Source, Snapshot));
        Assert.Equal(guarded, Count(Source, "Trace.Guard(source,"));
        Assert.Equal(guarded, Count(Source, Guard));
    }

    [Fact]
    public void TheNullLambdaOfARowedShapeIsWrittenAroundTheLastWhereAndTheLastSelectOnly()
    {
        var spec = Spec(ChainFamily.Length3, Wide(), "n5");
        var rowed = RowText.Plain("C0000", spec);

        Assert.Equal(Wide().Operators.Distinct().Count(), Count(rowed, "Trace.Nulled<"));
        Assert.Contains(".Where(x => Trace.Pred(\"Where0\"", rowed, StringComparison.Ordinal);
        Assert.Contains(
            ".Where(Trace.Nulled<Func<int, bool>>(row.NullsWhere, x => Trace.Pred(\"Where1\"",
            rowed,
            StringComparison.Ordinal);
        Assert.Contains(".Select(x => Trace.Map(\"Select2\"", rowed, StringComparison.Ordinal);
        Assert.Contains(
            ".Select(Trace.Nulled<Func<int, int>>(row.NullsSelect, x => Trace.Map(\"Select3\"",
            rowed,
            StringComparison.Ordinal);
    }

    [Fact]
    public void TheNullWhereOfATableShapeReplacesTheLastWhereOnly()
    {
        var table = Scenarios.Plain("C0000", Spec(ChainFamily.Table, Wide(), "nullPredicate"));

        Assert.Equal(1, Count(table, "null!"));
        Assert.Equal(1, Count(table, ".Where((Func<int, bool>)null!)"));
        Assert.Contains(".Where(x => Trace.Pred(\"Where0\"", table, StringComparison.Ordinal);
        Assert.Contains(".Select(x => Trace.Map(\"Select2\"", table, StringComparison.Ordinal);
        Assert.Contains(".Select(x => Trace.Map(\"Select3\"", table, StringComparison.Ordinal);
    }

    [Fact]
    public void TheNullSelectOfATableShapeReplacesTheLastSelectOnly()
    {
        var table = Scenarios.Plain("C0000", Spec(ChainFamily.Table, Wide(), "nullSelector"));

        Assert.Equal(1, Count(table, "null!"));
        Assert.Equal(1, Count(table, ".Select((Func<int, int>)null!)"));
        Assert.Contains(".Where(x => Trace.Pred(\"Where0\"", table, StringComparison.Ordinal);
        Assert.Contains(".Where(x => Trace.Pred(\"Where1\"", table, StringComparison.Ordinal);
        Assert.Contains(".Select(x => Trace.Map(\"Select2\"", table, StringComparison.Ordinal);
    }

    [Fact]
    public void TheNullTerminalIsTheArgumentOfTheTerminalLinkInTheRowedAndInTheTableText()
    {
        var shape = new Shape(RootKind.Array, [OperatorKind.Where], TerminalKind.CountPredicate);
        var rowed = RowText.Plain("C0000", Spec(ChainFamily.Length3, shape, "n5"));
        var table = Scenarios.Plain("C0000", Spec(ChainFamily.Table, shape, "nullTerminal"));

        Assert.Equal(1, Count(rowed, "Trace.Nulled<Func<int, bool>>(row.NullsTerminal, x => Trace.PredT("));
        Assert.Equal(1, Count(table, "null!"));
        Assert.Equal(1, Count(table, ".Count((Func<int, bool>)null!)"));
    }

    [Fact]
    public void TheGateIsWrittenIntoTheFirstOperatorOnlyAndTheReentryIntoTheLastOperatorOnly()
    {
        var options = new ExpressionOptions("G", "R");
        var text = ChainText.Expression(Wide(), null, "source", string.Empty, options);

        Assert.Equal(1, Count(text, "(G)"));
        Assert.True(
            text.IndexOf("(G)", StringComparison.Ordinal) < text.IndexOf("\"Where1\"", StringComparison.Ordinal));
        Assert.Equal(1, Count(text, "Trace.Pick<"));
        Assert.Contains(
            ".Select(Trace.Pick<Func<int, int>>(R, x => Trace.Map(\"Select3\"",
            text,
            StringComparison.Ordinal);
    }

    private static ChainSpec Spec(ChainFamily family, Shape shape, string entry) =>
        new("Placement", "Placement", family, shape, Corpus.Entries.Single(candidate => candidate.Name == entry));

    private static Shape Wide() => new(
        RootKind.Array,
        [OperatorKind.Where, OperatorKind.Where, OperatorKind.Select, OperatorKind.Select],
        TerminalKind.Sum);
}
