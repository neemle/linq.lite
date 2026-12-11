using System.Reflection;
using System.Text.RegularExpressions;
using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleCapTests
{
    private static readonly string[] Capped = ["Length3", "Length4", "Length5", "Typed", "Cycle"];

    private static readonly string[] Fixed =
        ["Bare", "Distinct", "ToArray", "Twice", "Nested", "Recursive", "Configuring"];

    private static readonly OracleProgram Program = OracleProgram.Build();

    private static IReadOnlyDictionary<string, int> Caps() => typeof(FamilyCaps)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .ToDictionary(field => field.Name, field => (int)field.GetRawConstantValue()!);

    private static string ModeOf(OracleProgram program, string family) =>
        program.Modes.Single(line => line.StartsWith("mode: " + family + " ", StringComparison.Ordinal));

    private static int CellsInTable() =>
        UnitTable.States.Sum(state =>
            Enum.GetValues<OperatorKind>().Count(op => state.Next(op) is not null)
            + Enum.GetValues<TerminalKind>().Count(terminal => state.Answer(terminal) is not null));

    private static IReadOnlyList<Shape> Grown(IReadOnlyList<Shape> table) =>
    [
        .. table,
        .. Enumerable.Range(10, 40).Select(count => new Shape(
            RootKind.Array,
            [.. Enumerable.Repeat(OperatorKind.Select, count)],
            count % 2 == 0 ? TerminalKind.Count : TerminalKind.ToList)),
    ];

    [Fact]
    public void FiveDerivedFamiliesHaveOneNamedCapEachAndTheModeLinePrintsIt()
    {
        var caps = Caps();

        Assert.Equal(Capped.Order(), caps.Keys.Order());
        Assert.Equal(caps.Count, caps.Values.Distinct().Count());
        foreach (var family in Capped)
        {
            var cap = "\\(cap " + caps[family] + ", seed " + Sampling.Seed + ", [0-9]+ strata\\)";
            Assert.Matches("^mode: " + family + " (all|sample) [0-9]+ of [0-9]+ " + cap + "$", ModeOf(Program, family));
        }
    }

    [Fact]
    public void EveryCapConstantIsReadByExactlyOneFamilySelection()
    {
        var directory = Path.Combine(RepoRoot.Find(), "tests", "Oracle", "Gen");
        var text = string.Concat(Directory.EnumerateFiles(directory, "*.cs")
            .Where(path => Path.GetFileName(path) != "FamilyCaps.cs")
            .Select(File.ReadAllText));

        Assert.All(Caps().Keys, name => Assert.Equal(1, Regex.Count(text, "\\bFamilyCaps\\." + name + "\\b")));
        Assert.DoesNotContain("Sampling.Cap", text, StringComparison.Ordinal);
    }

    [Fact]
    public void TableCellsAreNeverSampledWhateverTheCap()
    {
        var program = OracleProgram.Build(24);
        var set = OracleSet.Of(24, []);

        var table = ChainWalk.TableShapes().Count;

        Assert.Contains("mode: Table all " + table + " of " + table, program.Modes);
        Assert.DoesNotContain(
            program.Modes,
            line => line.StartsWith("mode: Table ", StringComparison.Ordinal) && line.Contains("cap"));
        Assert.DoesNotContain(set.Families, selection => selection.Family == ChainFamily.Table);
        Assert.DoesNotContain("Table", Caps().Keys);
        Assert.Equal(
            CellsInTable() * Corpus.EntryCount,
            set.Chains().Count(chain => chain.Family == ChainFamily.Table));
    }

    [Fact]
    public void TheFixedFamiliesDoNotGrowWithTheTableWhileTheDerivedOnesDo()
    {
        var table = ChainWalk.TableShapes();
        var now = FamilySelections.All(table);
        var grown = FamilySelections.All(Grown(table));
        var empty = FamilySelections.All([]);

        foreach (var family in Fixed)
        {
            var name = Enum.Parse<ChainFamily>(family);
            var keys = now.Single(selection => selection.Family == name).Shapes.Select(shape => shape.Key).ToList();
            Assert.Null(now.Single(selection => selection.Family == name).Cap);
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
    public void ASampledFamilyNeverWritesMoreShapesThanItsCapAndTheSampleIsTheSameTwice()
    {
        var table = ChainWalk.TableShapes();
        var first = FamilySelections.All(Grown(table));
        var second = FamilySelections.All(Grown(table));

        foreach (var family in Capped)
        {
            var name = Enum.Parse<ChainFamily>(family);
            var selection = first.Single(other => other.Family == name);
            Assert.True(selection.Shapes.Count <= Caps()[family]);
            Assert.Equal(selection.Cap, Caps()[family]);
            Assert.Equal(
                selection.Shapes.Select(shape => shape.Key),
                second.Single(other => other.Family == name).Shapes.Select(shape => shape.Key));
        }
    }
}
