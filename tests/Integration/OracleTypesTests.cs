using System.Text.RegularExpressions;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

[SharedFixture(nameof(OracleRecords))]
[Collection(nameof(WholeCorpusCollection))]
public sealed class OracleTypesTests
{
    private static readonly OracleProgram Program = DefaultOracle.Program;

    // The terminals that ask whether two elements are equal: a set asks too, as System.Linq's ToHashSet does.
    private static readonly string[] Comparing = ["Contains", "SequenceEqual", "ToHashSet"];

    private static IEnumerable<string> Ids(string family) =>
        OracleRecords.Off.Keys.Where(id => id.StartsWith(family + ".", StringComparison.Ordinal));

    [Fact]
    public void TheTypedAndCycleFamiliesNameTheirModeAndNumber()
    {
        var table = ChainWalk.TableShapes();
        var typed = OracleSpaces.Typed(table).Count;
        var cycle = OracleSpaces.Cycle(table).Count;
        Assert.Contains("mode: Typed all " + typed + " of " + typed + " (exhaustive)", Program.Modes);
        Assert.Contains("mode: Cycle all " + cycle + " of " + cycle + " (exhaustive)", Program.Modes);
    }

    [Theory]
    [InlineData("string[]", "new string[] { ")]
    [InlineData("Box[]", "new Box[] { ")]
    [InlineData("int?[]", "new int?[] { ")]
    [InlineData("Tracked[]", "new Tracked[] { ")]
    [InlineData("List<string>", "new List<string> { ")]
    [InlineData("List<Box>", "new List<Box> { ")]
    [InlineData("List<int?>", "new List<int?> { ")]
    [InlineData("List<Tracked>", "new List<Tracked> { ")]
    [InlineData("string[]", "Trace.NullArrayOf<string>()!")]
    [InlineData("List<Tracked>", "Trace.NullListOf<Tracked>()!")]
    public void EveryNonIntElementTypeIsASourceOverBothRootsAndANullSource(string type, string source)
    {
        var program = DefaultOracle.Program.Source;

        Assert.Contains(program, chunk => chunk.Contains("Row<" + type + ">[] R", StringComparison.Ordinal));
        Assert.Contains(program, chunk => chunk.Contains(type + " source = row.Source;", StringComparison.Ordinal));
        Assert.Contains(program, chunk => chunk.Contains("\", " + source, StringComparison.Ordinal));
    }

    [Fact]
    public void ANullElementTravelsThroughWhereSelectAndToListForTheReferenceAndTheNullableTypes()
    {
        Assert.Equal(
            "Typed.List.string-string.Select.ToList.n5\t[\"s6\",\"s-4\",\"s14\",null,\"s10\"]\tSelect0(\"s3\") "
                + "Select0(\"s-2\") Select0(\"s7\") Select0(null) Select0(\"s5\")",
            OracleRecords.Off["Typed.List.string-string.Select.ToList.n5"]);
        Assert.Contains("null", OracleRecords.Off["Typed.Array.nullable-nullable.Select.ToList.n5"].Split('\t')[1],
            StringComparison.Ordinal);
        Assert.Contains("null", OracleRecords.Off["Typed.Array.Box-Box.Select.ToList.n5"].Split('\t')[1],
            StringComparison.Ordinal);
    }

    [Fact]
    public void TheStructWithTheTracingEqualityIsComparedOnlyByTheChainsOfContainsThatEndOnIt()
    {
        var tracked = OracleRecords.Off.Where(pair => pair.Key.Contains("Tracked", StringComparison.Ordinal)).ToList();

        Assert.NotEmpty(tracked);
        var compared = tracked.Where(pair => Comparing.Contains(Terminal(pair.Key)) && EndsOnTracked(pair.Key))
            .ToList();
        Assert.All(Comparing, terminal => Assert.Contains(
            compared, pair => Terminal(pair.Key) == terminal && Compares(pair.Value)));
        Assert.All(tracked.Except(compared), pair => Assert.False(Compares(pair.Value), pair.Key));
    }

    private static bool Compares(string record) =>
        Regex.IsMatch(record.Split('\t')[2], @"\b(Eq|EqObject|Hash)\b");

    private static string Terminal(string id) => id.Split('.')[^2];

    private static bool EndsOnTracked(string id) => id.Split('.')[2].EndsWith("Tracked", StringComparison.Ordinal);

    [Fact]
    public void TheCycleChainsChangeTheElementTypeAtEverySelectAndSumOnlyEndsOnInt()
    {
        var ids = Ids("Cycle").Select(id => id.Split('.')).ToList();

        Assert.Contains(ids, parts => parts[2] == "int-string");
        Assert.Contains(ids, parts => parts[2] == "string-Box");
        Assert.Contains(ids, parts => parts[2] == "Tracked-int");
        Assert.All(ids.Where(parts => parts[^2] == "Sum"),
            parts => Assert.EndsWith("-int", parts[2], StringComparison.Ordinal));
        Assert.Contains("Cycle.Array.int-string.Select.ToList.n5", OracleRecords.Off.Keys);
    }

    [Fact]
    public void TheOverflowEntriesAreNotRunOverTheNonIntFamiliesBecauseTheyOnlyDecideASum()
    {
        var overflow = new[] { "overflow", "overflowSelect", "overflowTail", "overflowSelectTail" };

        Assert.DoesNotContain(Ids("Typed"), id =>
            overflow.Any(name => id.EndsWith("." + name, StringComparison.Ordinal)));
        Assert.DoesNotContain(Ids("Cycle"), id =>
            overflow.Any(name => id.EndsWith("." + name, StringComparison.Ordinal)));
        Assert.DoesNotContain(
            Coverage.Uncovered(overflow),
            branch => branch.StartsWith("Typed ", StringComparison.Ordinal)
                || branch.StartsWith("Cycle ", StringComparison.Ordinal));
    }

    [Fact]
    public void ADroppedCorpusEntryUncoversTheShapesOfTheTypedAndCycleFamiliesOverThatSource()
    {
        var uncovered = Coverage.Uncovered(["n0"]);

        Assert.Contains("Typed chain Where.ToList of string>string of the Array root over Empty", uncovered);
        Assert.Contains("Cycle chain Select.ToList of int>string of the List root over Empty", uncovered);
    }
}
