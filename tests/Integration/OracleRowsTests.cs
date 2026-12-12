using System.Text.RegularExpressions;
using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleRowsTests
{
    private static readonly string[] Rowed =
    [
        "Length3", "Length4", "Length5", "Bare", "Distinct", "ToArray", "Typed", "Cycle",
        "Twice", "Nested", "Recursive", "Configuring",
    ];

    private static readonly OracleProgram Program = DefaultOracle.Program;

    private static IEnumerable<(string Name, string Text)> Classes() =>
        Program.Source.Split("\ninternal static class ").Skip(1)
            .Select(part => (part.Split('\n')[0], part))
            .Where(pair => pair.Item1.EndsWith("Chains", StringComparison.Ordinal));

    private static int Shapes(string family) => int.Parse(
        Program.Modes.Single(line => line.StartsWith("mode: " + family + " ", StringComparison.Ordinal)).Split(' ')[3]);

    private static int Count(string text, string token) => text.Split(token).Length - 1;

    private static IEnumerable<string> OfFamily(string family) => Classes()
        .Where(pair => pair.Name.StartsWith(family + "Array", StringComparison.Ordinal)
            || pair.Name.StartsWith(family + "List", StringComparison.Ordinal))
        .Select(pair => pair.Text);

    [Fact]
    public void NoRecordOfTheGeneratorOffRunCarriesTheOrderSuffix()
    {
        Assert.Equal(Program.Records, OracleRecords.Off.Count);
        Assert.DoesNotContain(OracleRecords.Off.Values, record => record.Contains("!order", StringComparison.Ordinal));
    }

    [Fact]
    public void EveryRowedFamilyHoldsOneChainMethodPerShapeAndOneRowPerShapeAndEntry()
    {
        foreach (var family in Rowed)
        {
            var entries = family is "Typed" or "Cycle" ? Corpus.EntryCount - 4 : Corpus.EntryCount;
            var texts = OfFamily(family).ToList();

            Assert.Equal(Shapes(family), texts.Sum(text => Count(text, "private static string C")));
            Assert.Equal(Shapes(family), texts.Sum(text => Count(text, "private static Row<")));
            Assert.Equal(Shapes(family) * entries, texts.Sum(text => Count(text, "Trace.Row(\"")));
        }
    }

    [Fact]
    public void TheTableControlHoldsOneChainMethodPerCellAndEntryAndNoRow()
    {
        var states = UnitTable.States.Select(state => state.Name + "Chains").ToHashSet(StringComparer.Ordinal);
        var cells = UnitTable.States.Sum(state =>
            Enum.GetValues<OperatorKind>().Count(op => state.Next(op) is not null)
            + Enum.GetValues<TerminalKind>().Count(terminal => state.Answer(terminal) is not null));
        var table = Classes().Where(pair => states.Contains(pair.Name)).ToList();

        Assert.Equal(states.Count, table.Count);
        Assert.Equal(cells * Corpus.EntryCount, table.Sum(pair => Count(pair.Text, "private static string C")));
        Assert.All(table, pair => Assert.DoesNotContain("Trace.Row(", pair.Text, StringComparison.Ordinal));
    }

    [Fact]
    public void ARowedShapeAndItsTableTwinGenerateTheSameTextWhateverWayTheNullArgumentIsWritten()
    {
        var shape = new Shape(RootKind.Array, [OperatorKind.Where, OperatorKind.Select], TerminalKind.Sum);
        var entry = Corpus.Entries.Single(candidate => candidate.Name == "nullPredicate");
        var table = new ChainSpec("Twin.Table", "Twin", ChainFamily.Table, shape, entry);
        var rowed = new ChainSpec("Twin.Rowed", "Twin", ChainFamily.Length3, shape, entry);
        var usings = "#nullable enable\nusing System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n";
        var row = "Trace.Row(\"Twin.Rowed\", new int[] { 3 }, nulls: NullArg.Where)";
        var source = usings + "namespace Oracle;\n\n"
            + Support.Source + "\ninternal static class Twins\n{\n"
            + Scenarios.Plain("T0000", table).Replace("private", "public", StringComparison.Ordinal) + "\n"
            + RowText.Plain("T0001", rowed).Replace("private", "public", StringComparison.Ordinal) + "}\n"
            + "internal static class Program\n{\n    private static int Main()\n    {\n"
            + "        Console.WriteLine(Twins.T0000());\n"
            + "        Console.WriteLine(Twins.T0001(" + row + "));\n"
            + "        return 0;\n    }\n}\n";

        var result = Harness.Run(source);

        Assert.Null(result.Failure);
        Assert.Equal(2, result.GeneratedSources.Length);
        Assert.Equal(Normalised(result.GeneratedSources[0]), Normalised(result.GeneratedSources[1]));
        var plain = Harness.Run(source, new Dictionary<string, string> { ["LinqLiteEnabled"] = "false" });
        Assert.True(plain.Failure is null, plain.Failure + string.Join(";", plain.Diagnostics) + plain.Error);
        var failure = "\t!System.ArgumentNullException(predicate)\t";
        Assert.Equal(
            ["Twin.Table" + failure, "Twin.Rowed" + failure],
            plain.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
    }

    private static string Normalised(string text) =>
        Regex.Replace(text, "InterceptsLocation\\([0-9]+, \"[^\"]*\"\\)", "InterceptsLocation(0, \"\")");
}
