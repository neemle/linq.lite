using System.Text.RegularExpressions;
using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleRowsTests
{
    private static readonly OracleProgram Program = DefaultOracle.Program;

    [Fact]
    public void NoRecordOfTheGeneratorOffRunCarriesTheOrderSuffix()
    {
        Assert.Equal(Program.Records, OracleRecords.Off.Count);
        Assert.DoesNotContain(OracleRecords.Off.Values, record => record.Contains("!order", StringComparison.Ordinal));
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
