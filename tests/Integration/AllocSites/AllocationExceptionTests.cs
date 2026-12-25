using System.Collections.Immutable;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class AllocationExceptionTests
{
    private static readonly Cell Here = new("Count", new CellShape("Array", ChainLayout.ClosedValue));

    private static readonly CellShape Elsewhere = new("Array", ChainLayout.Generic);

    private static readonly Lazy<IReadOnlyDictionary<string, ImmutableArray<FoundSite>>> Scanned =
        new(Samples.Scan);

    private static readonly AllocationException EmptySlot = new(
        "chain object under an empty slot",
        new SiteSubject("newobj", SubjectNames.ChainObject),
        Cells(Here),
        new SiteFacts(false, false, Guard.Null(GuardOrigin.Slot, true)),
        "the sample stands for the case");

    private static readonly AllocationException Refusal = new(
        "argument refused",
        new SiteSubject("newobj", "System.ArgumentException"),
        Cells(Here),
        new SiteFacts(false, true, Guard.Value),
        "the sample stands for the case");

    private static readonly AllocationException Flagged = new(
        "holder on a flag",
        new SiteSubject("newobj", SubjectNames.OtherGenerated),
        Cells(Here),
        new SiteFacts(false, false, Guard.Value),
        "the sample stands for the case");

    [Theory]
    [InlineData("TakesSequence")]
    [InlineData("Adds", "stale")]
    [InlineData("MakesSequence", "stale", "undecided")]
    public void TheChainObjectEntryAllowsItUnderItsGuardOnly(string method, params string[] red) =>
        Assert.Equal(red, Red(method, EmptySlot));

    [Theory]
    [InlineData("Rejects")]
    [InlineData("Recovers", "stale", "undecided")]
    public void AThrowOnlyEntryDoesNotAllowAnObjectOnAReturningPath(string method, params string[] red) =>
        Assert.Equal(red, Red(method, Refusal));

    [Theory]
    [InlineData("AllocatesOnFlag")]
    [InlineData("AllocatesInLoop", "stale", "undecided")]
    [InlineData("FillsOrMakes", "undecided")]
    public void AnEntryAllowsNoSiteInALoopItDoesNotSayAndNoOtherPathToTheSameSite(
        string method,
        params string[] red) => Assert.Equal(red, Red(method, Flagged));

    [Fact]
    public void ASiteThatTwoEntriesAllowIsRed() =>
        Assert.Equal(["ambiguous"], Red("TakesSequence", EmptySlot, EmptySlot with { Name = "a second one" }));

    [Fact]
    public void AnEntryAllowsNothingInACellItDoesNotNameAndIsNotStaleInAPartThatWasNotRead()
    {
        var elsewhere = EmptySlot with { Where = Cells(Here with { Shape = Elsewhere }) };
        Assert.Equal(["undecided"], Red("TakesSequence", elsewhere));
    }

    [Fact]
    public void ATerminalOrAShapeOfAnEntryWithoutASiteIsStaleByName()
    {
        var other = new CellShape("List", ChainLayout.ClosedValue);
        var wide = EmptySlot with { Where = new CellSet(["Count", "Any"], [Here.Shape, other, Elsewhere]) };
        var list = ExceptionList.Of(wide);

        var stale = StaleEntries.Of(list, [new EntryMatch(wide.Name, Here)], shape => shape.Closed);

        Assert.Equal(
            [
                "stale entry '" + wide.Name + "': no site for terminal Any",
                "stale entry '" + wide.Name + "': no site for shape List, ClosedValue",
            ],
            stale);
    }

    [Fact]
    public void AnEntryNeedNotMatchEveryPairOfItsTerminalsAndShapes()
    {
        var other = new CellShape("List", ChainLayout.ClosedValue);
        var list = ExceptionList.Of(EmptySlot with { Where = new CellSet(["Count", "Any"], [Here.Shape, other]) });
        EntryMatch[] matches = [new(EmptySlot.Name, Here), new(EmptySlot.Name, new Cell("Any", other))];

        Assert.Empty(StaleEntries.Of(list, matches, shape => shape.Closed));
    }

    [Fact]
    public void ACallOutsideTheLibraryTableCannotBeAllowed()
    {
        var call = Assert.Single(Scanned.Value["CallsUnclassified"]);
        var entry = new AllocationException("abs", call.What, Cells(Here), call.How, "it is named");
        Assert.Equal(["stale", "unclassified"], Red("CallsUnclassified", entry));
    }

    [Theory]
    [InlineData("name")]
    [InlineData("instruction")]
    [InlineData("subject")]
    [InlineData("terminal")]
    [InlineData("shape")]
    [InlineData("reason")]
    public void AnEntryThatLeavesAFactOpenIsRefused(string field)
    {
        var entry = field switch
        {
            "name" => EmptySlot with { Name = " " },
            "instruction" => EmptySlot with { What = EmptySlot.What with { Instruction = string.Empty } },
            "subject" => EmptySlot with { What = EmptySlot.What with { Subject = string.Empty } },
            "terminal" => EmptySlot with { Where = EmptySlot.Where with { Terminals = [] } },
            "shape" => EmptySlot with { Where = EmptySlot.Where with { Shapes = default } },
            _ => EmptySlot with { Reason = string.Empty },
        };

        AssertRefused(entry, field);
    }

    [Fact]
    public void AGuardThatTheReaderCannotStateIsRefusedInAnEntry()
    {
        Guard[] open =
        [
            Guard.Unrecognised,
            Guard.Null(GuardOrigin.None, true),
            Guard.TypeOf(GuardOrigin.Slot, true, "Some.Type"),
        ];

        Assert.All(open, guard =>
            AssertRefused(EmptySlot with { How = EmptySlot.How with { Guard = guard } }, "stated guard"));
    }

    [Fact]
    public void TwoEntriesWithOneNameAreRefused() =>
        Assert.Throws<ArgumentException>(() => ExceptionList.Of(EmptySlot, EmptySlot));

    private static void AssertRefused(AllocationException entry, string field)
    {
        var refused = Assert.Throws<ArgumentException>(() => ExceptionList.Of(entry));
        Assert.EndsWith("has no " + field, refused.Message, StringComparison.Ordinal);
    }

    private static CellSet Cells(Cell cell) => new([cell.Terminal], [cell.Shape]);

    private static string[] Red(string method, params AllocationException[] entries)
    {
        var sites = Scanned.Value[method].Select(site => new ChainSite(method, Here, site));
        var list = ExceptionList.Of(entries);
        var verdict = AllocationVerdict.Of(new ChainReading([.. sites], []), list);
        var stale = StaleEntries.Of(list, verdict.Matches, shape => shape == Here.Shape);
        (string Kind, bool Red)[] sections =
        [
            ("ambiguous", !verdict.Ambiguous.IsEmpty),
            ("stale", stale.Count > 0),
            ("unclassified", !verdict.Unclassified.IsEmpty),
            ("undecided", !verdict.Undecided.IsEmpty),
        ];
        return [.. sections.Where(section => section.Red).Select(section => section.Kind)];
    }
}
