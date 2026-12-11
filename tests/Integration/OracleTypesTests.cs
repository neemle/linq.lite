using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleTypesTests
{
    private static readonly OracleProgram Program = OracleProgram.Build();

    private static IEnumerable<string> Ids(string family) =>
        OracleRecords.Off.Keys.Where(id => id.StartsWith(family + ".", StringComparison.Ordinal));

    private static string Mode(string family, int picked, int total, int cap, int strata) =>
        "mode: " + family + (picked < total ? " sample " : " all ") + picked + " of " + total
        + " (cap " + cap + ", seed " + Sampling.Seed + ", " + strata + " strata)";

    [Fact]
    public void TheTypedAndCycleFamiliesNameTheirModeAndNumber()
    {
        Assert.Contains(Mode("Typed", FamilyCaps.Typed, 136, FamilyCaps.Typed, 24), Program.Modes);
        Assert.Contains(Mode("Cycle", FamilyCaps.Cycle, 148, FamilyCaps.Cycle, 10), Program.Modes);
        Assert.Contains(Mode("Typed", 136, 136, 10_000, 24), WideOracle.Program.Modes);
        Assert.Contains(Mode("Cycle", 148, 148, 10_000, 10), WideOracle.Program.Modes);
    }

    [Theory]
    [InlineData("string[] source = new string[] { ")]
    [InlineData("Box[] source = new Box[] { ")]
    [InlineData("int?[] source = new int?[] { ")]
    [InlineData("Tracked[] source = new Tracked[] { ")]
    [InlineData("List<string> source = new List<string> { ")]
    [InlineData("List<Box> source = new List<Box> { ")]
    [InlineData("List<int?> source = new List<int?> { ")]
    [InlineData("List<Tracked> source = new List<Tracked> { ")]
    [InlineData("string[] source = Trace.NullArrayOf<string>()!;")]
    [InlineData("List<Tracked> source = Trace.NullListOf<Tracked>()!;")]
    public void EveryNonIntElementTypeIsASourceOverBothRootsAndANullSource(string text)
    {
        Assert.Contains(text, WideOracle.Program.Source, StringComparison.Ordinal);
    }

    [Fact]
    public void ANullElementTravelsThroughWhereSelectAndToListForTheReferenceAndTheNullableTypes()
    {
        Assert.Equal(
            "Typed.List.string-string.Select.ToList.n5\t[\"s6\",\"s-4\",\"s14\",null,\"s10\"]\tSelect0(\"s3\") Select0(\"s-2\") Select0(\"s7\") Select0(null) Select0(\"s5\")",
            OracleRecords.Off["Typed.List.string-string.Select.ToList.n5"]);
        Assert.Contains("null", OracleRecords.Off["Typed.Array.nullable-nullable.Select.ToList.n5"].Split('\t')[1], StringComparison.Ordinal);
        Assert.Contains("null", OracleRecords.Off["Typed.Array.Box-Box.Select.ToList.n5"].Split('\t')[1], StringComparison.Ordinal);
    }

    [Fact]
    public void TheStructWithTheTracingEqualityIsNeverComparedByAnyChainOfTheTable()
    {
        var tracked = OracleRecords.Off.Where(pair => pair.Key.Contains("Tracked", StringComparison.Ordinal)).ToList();

        Assert.True(tracked.Count > 100);
        Assert.All(tracked, pair => Assert.DoesNotMatch(@"\b(Eq|EqObject|Hash)\b", pair.Value.Split('\t')[2]));
    }

    [Fact]
    public void TheCycleChainsChangeTheElementTypeAtEverySelectAndSumOnlyEndsOnInt()
    {
        var ids = Ids("Cycle").Select(id => id.Split('.')).ToList();

        Assert.Contains(ids, parts => parts[2] == "int-string");
        Assert.Contains(ids, parts => parts[2] == "string-Box");
        Assert.Contains(ids, parts => parts[2] == "Tracked-int");
        Assert.All(ids.Where(parts => parts[^2] == "Sum"), parts => Assert.EndsWith("-int", parts[2], StringComparison.Ordinal));
        Assert.Contains("Cycle.Array.int-string.Select.ToList.n5", OracleRecords.Off.Keys);
    }

    [Fact]
    public void TheOverflowEntriesAreNotRunOverTheNonIntFamiliesBecauseTheyOnlyDecideASum()
    {
        var overflow = new[] { "overflow", "overflowSelect", "overflowTail", "overflowSelectTail" };

        Assert.DoesNotContain(Ids("Typed"), id => overflow.Any(name => id.EndsWith("." + name, StringComparison.Ordinal)));
        Assert.DoesNotContain(Ids("Cycle"), id => overflow.Any(name => id.EndsWith("." + name, StringComparison.Ordinal)));
        Assert.DoesNotContain(
            Coverage.Uncovered(overflow),
            branch => branch.StartsWith("Typed ", StringComparison.Ordinal) || branch.StartsWith("Cycle ", StringComparison.Ordinal));
    }

    [Fact]
    public void ADroppedCorpusEntryUncoversTheShapesOfTheTypedAndCycleFamiliesOverThatSource()
    {
        var uncovered = Coverage.Uncovered(["n0"], 10_000);

        Assert.Contains("Typed chain Where.ToList of string>string of the Array root over Empty", uncovered);
        Assert.Contains("Cycle chain Select.ToList of int>string of the List root over Empty", uncovered);
    }
}
