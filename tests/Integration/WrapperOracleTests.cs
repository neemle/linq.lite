using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

[SharedFixture(nameof(OracleRecords))]
[Collection(nameof(WholeCorpusCollection))]
public sealed class WrapperOracleTests
{
    private const string Null = "!System.ArgumentNullException";

    private static readonly string[] Wrappers = ["Append", "Prepend", "ConcatArray", "ConcatList"];

    private static readonly string[] Plain = ["Where", "Select"];

    private static IReadOnlyList<ChainSpec> Chains() =>
        [.. OracleSet.Default.Chains().Where(chain => chain.Family == ChainFamily.WrapperRefusals)];

    private static string[] Outcomes(string id) => OracleRecords.Off[id].Split('\t')[1].Split('|');

    private static IEnumerable<string> Expected(RootKind root)
    {
        var prefix = root + ":";
        // A wrapper with any terminal is intercepted, so only a link that has no edge after one makes a refusal.
        var cut = from wrapper in Wrappers
                  from count in new[] { "Skip", "Take" }
                  from after in new[] { "Append" }
                  from between in Plain.Select(link => "." + link).Prepend(string.Empty)
                  select prefix + wrapper + between + "." + count + "." + after + ".ToList";
        return cut;
    }

    [Fact]
    public void TheFamilyHoldsEveryNewLinkBeforeACountLinkAndWithALambdaBetween()
    {
        var keys = Chains().Select(chain => chain.Shape.Key).Distinct().ToList();

        var expected = CorpusRoots.All.SelectMany(Expected).Distinct();

        Assert.Equal(expected.Order(StringComparer.Ordinal), keys.Order(StringComparer.Ordinal));
    }

    // The chains the family held while each of them was refused: they are intercepted now, each in some family.
    private static IEnumerable<string> Intercepted(RootKind root)
    {
        var prefix = root + ":";
        var terminals = TerminalForms.Tabled.Select(kind => kind.ToString());
        var alone = from wrapper in Wrappers from terminal in terminals select prefix + wrapper + "." + terminal;
        var placed =
            from wrapper in Wrappers
            from first in Plain
            from second in Plain
            from links in new[]
            {
                new[] { wrapper, first, second },
                new[] { first, wrapper, second },
                new[] { first, second, wrapper },
            }
            select prefix + string.Join('.', links) + ".ToList";
        var pairs = from first in Wrappers from second in Wrappers select prefix + first + "." + second + ".ToList";
        var typed =
            from domain in Domain.Others
            from wrapper in Wrappers
            from terminal in new[] { "ToList", "Contains" }
            select prefix + wrapper + "." + terminal + " of " + domain.Name + ">" + domain.Name;
        return alone.Concat(placed).Concat(pairs).Concat(typed);
    }

    [Fact]
    public void TheCorpusHoldsEveryNewLinkAloneInEveryPositionInEveryPairAndOverEveryElementTypeAndInterceptsIt()
    {
        var written = OracleSet.Default.Families.SelectMany(family => family.Shapes).Concat(ChainWalk.TableShapes())
            .Where(shape => shape.Accepted).Select(shape => shape.Key).ToHashSet();

        Assert.Subset(written, CorpusRoots.All.SelectMany(Intercepted).ToHashSet());
    }

    [Fact]
    public void EveryChainOfTheFamilyIsExpectedRefusedAtItsFirstLinkWithoutAnEdge()
    {
        foreach (var chain in Chains())
        {
            // Every link stands after a wrapper and Skip and Take do; a further part behind them does not.
            var refused = chain.Operators.Count - 1;

            Assert.Equal((RefusalReason.LinkOutsideUnitTable, refused), (chain.Fold.Refusal, chain.Fold.FailingLink));
        }
    }

    [Fact]
    public void TheOperandKindIsInTheLabelAndNotInTheReportText()
    {
        var shapes = Chains().Select(chain => chain.Shape)
            .Where(shape => shape.Root == RootKind.Array && shape.ReportText == "Concat.Skip.Append.ToList")
            .Where(shape => shape.Path is null)
            .DistinctBy(shape => shape.Key)
            .ToList();

        var labels = shapes.Select(shape => shape.Label).Order();
        Assert.Equal(["ConcatArray.Skip.Append.ToList", "ConcatList.Skip.Append.ToList"], labels);
    }

    [Fact]
    public void TheOlderFixedFamilyHoldsNoNewLink()
    {
        var counted = OracleSet.Default.Chains().Where(chain => chain.Family == ChainFamily.DeepSkips);

        Assert.DoesNotContain(counted, chain => chain.Operators.Any(WrapperShapes.Adds));
    }

    [Theory]
    [InlineData("Array")]
    [InlineData("List")]
    public void AnItemRunsAsAHeldValueAnAbsentValueAndZero(string root)
    {
        Assert.Equal(["[3,-2,3]", "[3,-2,11]", "[3,-2,0]"], Outcomes(Table(root, 1) + ".ToList.n2"));
        Assert.Equal(["[3,3,-2]", "[11,3,-2]", "[0,3,-2]"], Outcomes(Table(root, 0) + ".ToList.n2"));
    }

    private static string Table(string root, int appending) =>
        "AppendPrepend1(appending=" + appending + ")[" + root + "Root]";

    private static string Joined(string root, string operand) => root + "Root." + operand + "Operand.Concat";

    [Fact]
    public void AnOperandRunsEmptyWithOneElementWithSeveralAsANullAndAsTheSourceItself()
    {
        string[] written = ["[3,-2]", "[3,-2,7]", "[3,-2,9,0,4]", Null + "(second)"];

        Assert.Equal([.. written, "[3,-2,3,-2]"], Outcomes(Joined("Array", "Array") + ".n2"));
        Assert.Equal(written, Outcomes(Joined("Array", "List") + ".n2"));
        Assert.Equal([.. written, "[3,-2,3,-2]"], Outcomes(Joined("List", "List") + ".n2"));
        Assert.Equal(written, Outcomes(Joined("List", "Array") + ".n2"));
    }

    [Theory]
    [InlineData("Array")]
    [InlineData("List")]
    public void ANullSourceIsNamedFirstByConcatAndSourceByTheItemLinks(string root)
    {
        Assert.All(Outcomes(Joined(root, "Array") + ".nullSource"), one => Assert.Equal(Null + "(first)", one));
        Assert.All(Outcomes(root + "Root.Append.nullSource"), one => Assert.Equal(Null + "(source)", one));
        Assert.All(Outcomes(root + "Root.Prepend.nullSource"), one => Assert.Equal(Null + "(source)", one));
    }

    [Fact]
    public void ANullItemAndATypeThatRecordsEqualsAreAmongTheRows()
    {
        Assert.EndsWith(
            "null]", Outcomes("Typed.Array.string-string.Append.ToList.n2")[^1], StringComparison.Ordinal);
        var calls = OracleRecords.Off["Typed.Array.Tracked-Tracked.Append.Contains.n2"].Split('\t')[2];
        Assert.Contains("Eq", calls, StringComparison.Ordinal);
    }

    [Fact]
    public void TheFamilyProgramRunsTheSameWithTheGeneratorOnAndOffAndEveryChainIsReportedRefused()
    {
        var chains = Chains();
        var source = ProgramWriter.Write(chains);
        var off = new Dictionary<string, string> { ["LinqLiteEnabled"] = "false" };

        var classic = Harness.Run(source, off);
        var run = Harness.Report(source);

        Assert.Empty(classic.Diagnostics);
        Assert.Empty(run.Result.Diagnostics);
        Assert.Empty(run.Result.GeneratedSources);
        Parity.AssertSame(classic, run.Result);
        var expected = ChainGroups.From(chains).SelectMany(group => group.Sites)
            .Select(site => site.Refusal + " " + site.Text + " " + site.LinkText);
        var reported = ReportReader.Chains(run.Report)
            .Select(chain => chain.Reason + " " + chain.Chain + " " + chain.Link);
        Assert.Equal(expected.Order(StringComparer.Ordinal), reported.Order(StringComparer.Ordinal));
    }
}
