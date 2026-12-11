using System.Globalization;
using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleBreadthTests
{
    private const int Exhaustive = 10_000;

    private static readonly OracleProgram Program = OracleProgram.Build();

    private static readonly OracleProgram Everything = OracleProgram.Build(Exhaustive);

    private static readonly string[] Terminals = ["Count", "Sum", "ToList"];

    private static IEnumerable<string> Sequences(int length)
    {
        IEnumerable<string> sequences = [string.Empty];
        for (var position = 0; position < length; position++)
        {
            sequences = sequences.SelectMany(prefix => new[] { "Where", "Select" }.Select(op => prefix.Length == 0 ? op : prefix + "." + op)).ToList();
        }

        return sequences;
    }

    private static IEnumerable<string> Chains(int length) =>
        Sequences(length).SelectMany(sequence => Terminals.Select(terminal => sequence + "." + terminal));

    private static readonly string[] HeldByTheTable =
    [
        "Where.Select.Select.ToList", "Where.Select.Where.ToList", "Select.Where.Where.ToList",
        "Select.Where.Select.ToList", "Select.Where.Select.Count", "Select.Where.Select.Sum",
        "Select.Where.Select.Select.ToList", "Select.Where.Select.Where.ToList",
    ];

    private static IEnumerable<string> ShapesOf(string family) => Everything.Source
        .Split("Trace.Record(\"").Skip(1)
        .Select(part => part.Split('"')[0])
        .Where(id => id.StartsWith(family + ".", StringComparison.Ordinal))
        .Select(id => string.Join('.', id.Split('.').Skip(2).SkipLast(1)))
        .Distinct();

    private static int Count(string line) => int.Parse(line.Split(' ')[^1], CultureInfo.InvariantCulture);

    private static string Mode(string family, string mode, int picked, int total, int cap) =>
        "mode: " + family + " " + mode + " " + picked + " of " + total
        + " (cap " + cap + ", seed " + Sampling.Seed + ")";

    [Fact]
    public void TheModeLinesNameTheFamilyTheModeTheNumberTheCapAndTheNamedSeed()
    {
        Assert.Contains(Mode("Length3", "sample", FamilyCaps.Length3, 36, FamilyCaps.Length3), Program.Modes);
        Assert.Contains(Mode("Length4", "sample", FamilyCaps.Length4, 92, FamilyCaps.Length4), Program.Modes);
        Assert.Contains("mode: Bare all 6 of 6 (fixed set)", Program.Modes);
        Assert.Contains(Mode("Length3", "all", 36, 36, Exhaustive), Everything.Modes);
        Assert.Contains(Mode("Length4", "all", 92, 92, Exhaustive), Everything.Modes);
    }

    [Fact]
    public void TheLengthThreeFamilyHoldsEveryChainOfThreeOperatorsExceptTheOnesTheTableAlreadyHolds()
    {
        var shapes = ShapesOf("Length3").ToList();

        var held = HeldByTheTable.Where(chain => chain.Split('.').Length == 4).ToList();
        Assert.Equal(Chains(3).Count() - held.Count, shapes.Count);
        Assert.All(held, chain => Assert.DoesNotContain(chain, shapes));
        Assert.All(Chains(3).Where(chain => !held.Contains(chain)), chain => Assert.Contains(chain, shapes));
    }

    [Fact]
    public void TheLengthFourFamilyHoldsEveryChainOfFourOperatorsExceptTheOnesTheTableAlreadyHolds()
    {
        var shapes = ShapesOf("Length4").ToList();

        var held = HeldByTheTable.Where(chain => chain.Split('.').Length == 5).ToList();
        Assert.Equal(Chains(4).Count() - held.Count, shapes.Count);
        Assert.All(held, chain => Assert.DoesNotContain(chain, shapes));
        Assert.All(Chains(4).Where(chain => !held.Contains(chain)), chain => Assert.Contains(chain, shapes));
    }

    [Fact]
    public void NoChainOfWhereAndSelectIsExpectedRefusedAnyMore()
    {
        var refused = Everything.Refusals.Select(line => line.Split(' ')[1]).ToHashSet();

        Assert.All(Chains(3).Concat(Chains(4)).Concat(Chains(5)), chain => Assert.DoesNotContain(chain, refused));
        Assert.DoesNotContain(Everything.Refusals, line => line.Contains(" Where ", StringComparison.Ordinal));
    }

    [Fact]
    public void ABareTerminalOverAnArrayOrAListIsExpectedRefusedAtItsOwnLinkWithTheTableReason()
    {
        foreach (var terminal in Terminals)
        {
            Assert.Contains("LinkOutsideUnitTable " + terminal + " " + terminal + " " + (2 * Corpus.EntryCount), Program.Refusals);
            Assert.Equal(RefusalReason.LinkOutsideUnitTable, UnitTable.Fold(RootKind.List, [], Enum.Parse<TerminalKind>(terminal)).Refusal);
        }
    }

    [Fact]
    public void TheSplitAddsUpToTheChainsAndTheRefusalLinesAddUpToTheRefused()
    {
        Assert.Equal(Program.Chains, Program.Intercepted + Program.Refused);
        Assert.Equal(Program.Refused, Program.Refusals.Sum(Count));
        Assert.True(Program.Intercepted > 0);
        Assert.True(Program.Refused > 0);
    }

    [Fact]
    public void ThePickKeepsEverythingWhileTheCapIsNotExceededAndASortedSubsetOfTheCapOtherwise()
    {
        var items = Enumerable.Range(0, 600).ToList();
        const int cap = 500;

        Assert.Equal(items, Sampling.Pick(items, 600, Sampling.Seed));
        var picked = Sampling.Pick(items, cap, Sampling.Seed);
        Assert.Equal(cap, picked.Count);
        Assert.Equal(cap, picked.Distinct().Count());
        Assert.Equal(picked.Order().ToList(), picked);
        Assert.Equal(picked, Sampling.Pick(items, cap, Sampling.Seed));
        Assert.NotEqual(picked, Sampling.Pick(items, cap, Sampling.Seed + 1));
    }

    [Fact]
    public void ACapBelowTheCountSwitchesTheFamiliesToTheSampleModeAndTheSourceStaysIdentical()
    {
        var first = OracleProgram.Build(10);
        var second = OracleProgram.Build(10);

        Assert.Contains(Mode("Length3", "sample", 10, 36, 10), first.Modes);
        Assert.Contains(Mode("Length4", "sample", 10, 92, 10), first.Modes);
        Assert.Contains(Mode("Length5", "sample", 10, 192, 10), first.Modes);
        Assert.Contains("mode: Bare all 6 of 6 (fixed set)", first.Modes);
        Assert.Equal(first.Source, second.Source);
        Assert.True(first.Chains < Program.Chains);
        Assert.Equal(first.Chains, first.Intercepted + first.Refused);
    }

    [Fact]
    public void ADroppedCorpusEntryUncoversTheShapesOfEveryFamilyOverThatSource()
    {
        var uncovered = Coverage.Uncovered(["n0"], Exhaustive);

        Assert.Contains("Length4 chain Where.Select.Select.Select.Count of the Array root over Empty", uncovered);
        Assert.Contains("Length3 chain Select.Select.Select.Sum of the List root over Empty", uncovered);
        Assert.Contains(
            "Length5 chain Where.Where.Select.Select.Select.Count of the Array root over Empty",
            uncovered);
    }

    [Fact]
    public void TheRequiredBranchesNameTheRefusalOfEveryBareTerminalAndNoneOfAnyChainOfWhereAndSelect()
    {
        var required = Coverage.Required(Exhaustive);

        Assert.DoesNotContain(required, branch => branch.StartsWith("refused chain ", StringComparison.Ordinal)
            && branch.Contains("at link Where", StringComparison.Ordinal));
        Assert.Contains("refused chain Sum of the Array root: LinkOutsideUnitTable at link Sum", required);
        Assert.Contains("null argument of Select at link 3 of a chain over the List root", required);
    }

    [Fact]
    public void TheGeneratorTurnsRedWhenNoCorpusEntryReachesTheManyElementShapesTheFamiliesAdded()
    {
        var output = new StringWriter();

        var code = Cli.Run([Path.Combine(Path.GetTempPath(), "linqlite-never-written.cs")], output, ["n2", "n5"]);

        Assert.Equal(1, code);
        Assert.Matches(
            @"coverage: uncovered Length4 chain [A-Za-z.]+ of the (Array|List) root over Many",
            output.ToString());
    }
}
