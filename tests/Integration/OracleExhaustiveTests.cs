using System.Text.RegularExpressions;
using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

[Collection(nameof(WholeCorpusCollection))]
public sealed class OracleExhaustiveTests
{
    private static readonly string[] Derived =
        ["Length3", "Length4", "Length5", "Reach4", "Reach5", "Typed", "Cycle"];

    private static readonly string[] Covering = ["Length3", "Length4", "Length5"];

    private static readonly string[] Fixed =
        [
            "Bare", "Distinct", "Twice", "Nested", "Recursive", "Configuring", "DeepSkips", "WrapperRefusals",
            "Ranges",
            "WrapperOrders",
            "Generated", "Carried", "Generic", "Proven", "Walked", "Short",
        ];

    private static IReadOnlyList<Shape> Grown(IReadOnlyList<Shape> table) =>
    [
        .. table,
        .. Enumerable.Range(10, 40).Select(count => new Shape(
            RootKind.Array,
            [.. Enumerable.Repeat(OperatorKind.Select, count)],
            count % 2 == 0 ? TerminalKind.Count : TerminalKind.ToList)),
    ];

    private static IReadOnlyList<string> Space(ChainFamily family, IReadOnlyList<Shape> table) => family switch
    {
        ChainFamily.Length3 => OracleSpaces.Length(3, table),
        ChainFamily.Length4 => OracleSpaces.Length(4, table),
        ChainFamily.Length5 => OracleSpaces.Length(5, table),
        ChainFamily.Reach4 => OracleSpaces.Reach(4),
        ChainFamily.Reach5 => OracleSpaces.Reach(5),
        ChainFamily.Typed => OracleSpaces.Typed(table),
        _ => OracleSpaces.Cycle(table),
    };

    private static string ModeOf(string family) => DefaultOracle.Program.Modes
        .Single(line => line.StartsWith("mode: " + family + " ", StringComparison.Ordinal));

    private static string PathKind(Shape shape) => shape.Terminal switch
    {
        TerminalKind.ToList => shape.Operators.Any(OracleSpaces.Filtering.Contains) ? "buffered" : "sized",
        _ => shape.Terminal.ToString(),
    };

    [Fact]
    public void EveryDerivedFamilyPrintsAllNOfNExhaustiveAndEveryFixedSetPrintsItsOwnLine()
    {
        foreach (var family in Derived.Except(Covering))
        {
            Assert.Matches("^mode: " + family + " all ([0-9]+) of \\1 \\(exhaustive\\)$", ModeOf(family));
        }

        foreach (var family in Covering)
        {
            Assert.Matches("^mode: " + family + " covering [0-9]+ of [0-9]+ \\(every sequence of links\\)$",
                ModeOf(family));
        }

        foreach (var family in Fixed)
        {
            Assert.Matches("^mode: " + family + " all ([0-9]+) of \\1 \\(fixed set\\)$", ModeOf(family));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EveryDerivedFamilyCountsItsSpaceAndHoldsOnlyItOverTheCurrentTableAndOverALargerOne(bool grown)
    {
        var table = grown ? Grown(ChainWalk.TableShapes()) : ChainWalk.TableShapes();
        var families = FamilySelections.All(table);

        foreach (var family in Derived.Select(name => Enum.Parse<ChainFamily>(name)))
        {
            var selection = families.Single(other => other.Family == family);
            var space = Space(family, table);

            Assert.True(selection.Derived);
            Assert.NotEmpty(space);
            Assert.Equal(space.Count, space.Distinct().Count());
            Assert.Equal(space.Count, selection.Total);
            var keys = selection.Shapes.Select(shape => shape.Key).ToHashSet();
            var left = space.Except(keys).Any();
            Assert.Subset(space.ToHashSet(), keys);
            Assert.Equal(Covering.Contains(family.ToString()), left);
        }
    }

    [Fact]
    public void ADerivedFamilyIsTheSameShapesInTheSameOrderTwice()
    {
        var table = Grown(ChainWalk.TableShapes());
        var first = FamilySelections.All(table);
        var second = FamilySelections.All(table);

        foreach (var selection in first.Where(other => other.Derived))
        {
            var again = second.Single(other => other.Family == selection.Family);
            Assert.Equal(selection.Shapes.Select(shape => shape.Key), again.Shapes.Select(shape => shape.Key));
        }
    }

    [Fact]
    public void TheTableCellsAreWrittenWholeAndHaveNeitherACapNorAFamily()
    {
        var table = ChainWalk.TableShapes().Count;
        var set = OracleSet.Of([]);

        Assert.Contains("mode: Table all " + table + " of " + table, DefaultOracle.Program.Modes);
        Assert.DoesNotContain(set.Families, selection => selection.Family == ChainFamily.Table);
        Assert.Equal(
            TableStates.Cells * Corpus.EntryCount,
            set.Chains().Count(chain => chain.Family == ChainFamily.Table));
    }

    [Fact]
    public void TheFixedFamiliesDoNotGrowWithTheTableWhileTheDerivedOnesDo()
    {
        var table = ChainWalk.TableShapes();
        var now = FamilySelections.All(table);
        var grown = FamilySelections.All(Grown(table));
        var empty = FamilySelections.All([]);

        foreach (var name in Fixed.Select(family => Enum.Parse<ChainFamily>(family)))
        {
            var keys = now.Single(selection => selection.Family == name).Shapes.Select(shape => shape.Key).ToList();
            Assert.False(now.Single(selection => selection.Family == name).Derived);
            Assert.Equal(keys, grown.Single(selection => selection.Family == name).Shapes.Select(shape => shape.Key));
            Assert.Equal(keys, empty.Single(selection => selection.Family == name).Shapes.Select(shape => shape.Key));
        }

        foreach (var name in new[] { ChainFamily.Typed, ChainFamily.Cycle })
        {
            var before = now.Single(selection => selection.Family == name).Total;
            Assert.True(grown.Single(selection => selection.Family == name).Total > before);
        }
    }

    [Fact]
    public void AFamilyThatWouldWriteFewerShapesThanItsSpaceFailsNamingTheFamilyAndBothCounts()
    {
        var shape = new Shape(RootKind.Array, [OperatorKind.Select, OperatorKind.Where], TerminalKind.Count);

        var failure = Assert.Throws<FamilyNotWholeException>(
            () => FamilySelections.Derived(ChainFamily.Length3, [shape, shape]));

        Assert.Contains("Length3", failure.Message, StringComparison.Ordinal);
        Assert.Contains("would write 1 of the 2 shapes", failure.Message, StringComparison.Ordinal);
        Assert.Contains("never sampled", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheGeneratorSourcesHoldNoSamplingNoCapAndNoStrataMachinery()
    {
        var directory = Path.Join(RepoRoot.Find(), "tests", "Oracle", "Gen");
        var text = string.Concat(Directory.EnumerateFiles(directory, "*.cs").Select(File.ReadAllText));

        Assert.DoesNotMatch(
            new Regex("\\b(Sampling|SamplingException|FamilyCaps|Stratified|StratumSeed|Strata|Cap)\\b"),
            text);
    }

    [Fact]
    public void TheLengthFamiliesKeepAnInterceptedChainOverEachRoot()
    {
        var families = FamilySelections.All(ChainWalk.TableShapes());

        foreach (var family in new[] { ChainFamily.Length3, ChainFamily.Length4, ChainFamily.Length5 })
        {
            var shapes = families.Single(selection => selection.Family == family).Shapes;
            foreach (var root in CorpusRoots.All)
            {
                Assert.Contains(shapes, shape => shape.Root == root && shape.Accepted);
            }
        }
    }

    [Fact]
    public void TheTypedFamilyHoldsACountASizedAndABufferedChainOverEveryRootAndElementType()
    {
        var typed = FamilySelections.All(ChainWalk.TableShapes()).Single(other => other.Family == ChainFamily.Typed);

        foreach (var root in CorpusRoots.All)
        {
            foreach (var domain in Domain.Others)
            {
                foreach (var kind in new[] { "Count", "sized", "buffered" })
                {
                    Assert.Contains(
                        typed.Shapes,
                        shape => shape.Root == root && shape.At(0) == domain && PathKind(shape) == kind);
                }
            }
        }
    }

    [Theory]
    [InlineData("Array")]
    [InlineData("List")]
    public void TheSizedToListOverBoxToBoxIsARecordOfTheTypedFamily(string root)
    {
        var ids = OracleRowIds.In(DefaultOracle.Program.Source);

        Assert.Contains("Typed." + root + ".Box-Box.Select.ToList.n5", ids);
    }
}
