using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleProgramTests
{
    private static readonly IReadOnlyDictionary<string, string> GeneratorOff =
        new Dictionary<string, string> { ["LinqLiteEnabled"] = "false" };

    private static int CellsInTable() =>
        UnitTable.States.Sum(state =>
            Enum.GetValues<OperatorKind>().Count(op => state.Next(op) is not null)
            + Enum.GetValues<TerminalKind>().Count(terminal => state.Answer(terminal) is not null));

    private static int Selected(OracleProgram program, string family) =>
        int.Parse(program.Modes.Single(line => line.StartsWith("mode: " + family + " ", StringComparison.Ordinal))
            .Split(' ')[3], System.Globalization.CultureInfo.InvariantCulture);

    private static string[] Records(string output) =>
        output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

    [Fact]
    public void ChainCountEqualsTheTableCellsPlusTheShapesOfTheFamiliesTimesTheCorpusEntries()
    {
        var program = OracleProgram.Build();

        var overflowEntries = 4;
        var perShape = Corpus.EntryCount;
        var withoutOverflow = Corpus.EntryCount - overflowEntries;
        var plain = new[]
        {
            "Length3", "Length4", "Length5", "Bare", "Distinct",
            "Twice", "Nested", "Recursive", "Configuring", "CountRefusals", "WrapperRefusals",
        };
        var expected = ((CellsInTable() + plain.Sum(family => Selected(program, family))) * perShape)
            + ((Selected(program, "Typed") + Selected(program, "Cycle")) * withoutOverflow);

        Assert.Equal(expected, program.Records);
        var rowed = new[]
        {
            "Length3", "Length4", "Length5", "Bare", "Distinct", "Typed", "Cycle",
            "Twice", "Nested", "Recursive", "Configuring", "CountRefusals", "WrapperRefusals",
        };
        var methods = (CellsInTable() * perShape) + rowed.Sum(family => Selected(program, family));
        Assert.Equal(methods, program.Source.Split("private static string C").Length - 1);
    }

    [Fact]
    public void TheTableChainsAreAllExpectedInterceptedAndTheRefusedOnesAreOnlyTheFamilyChainsTheTableDoesNotHold()
    {
        var program = OracleProgram.Build();
        var tableChains = CellsInTable() * Corpus.EntryCount;

        Assert.True(program.Intercepted >= tableChains);
        Assert.Equal(program.Chains, program.Intercepted + program.Refused);
        Assert.Equal(program.Refused, program.Refusals.Sum(line => int.Parse(line.Split(' ')[^1],
            System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void TheProgramHoldsOneClassOfChainsForEveryStateOfBothRoots()
    {
        var source = OracleProgram.Build().Source;

        Assert.Contains(UnitTable.States, state => state.Kind == UnitKind.ListWhereSelect);
        Assert.All(UnitTable.States, state => Assert.Contains("internal static class " + state.Name + "Chains\n",
            source, StringComparison.Ordinal));
        Assert.Contains("List<int> source = new List<int> { 3, -2, 7, 0, 5 };", source, StringComparison.Ordinal);
        Assert.Contains("List<int> source = Trace.NullList()!;", source, StringComparison.Ordinal);
        Assert.Contains("int[] source = Trace.NullArray()!;", source, StringComparison.Ordinal);
    }

    [Fact]
    public void TwoBuildsGiveTheSameSource()
    {
        Assert.Equal(OracleProgram.Build().Source, OracleProgram.Build().Source);
    }

    [Fact]
    public void TheCommandLineWritesIdenticalBytesTwiceAndPrintsTheChainCount()
    {
        var directory = Directory.CreateTempSubdirectory("linqlite-oracle-").FullName;
        try
        {
            var first = Path.Combine(directory, "first", "Oracle.cs");
            var second = Path.Combine(directory, "second", "Oracle.cs");
            var printed = new StringWriter();

            Assert.Equal(0, Cli.Run([first], printed));
            Assert.Equal(0, Cli.Run([second], new StringWriter()));

            Assert.Equal(File.ReadAllBytes(first), File.ReadAllBytes(second));
            var built = OracleProgram.Build();
            Assert.EndsWith(built.Chains + " " + built.Interceptors + " " + built.Intercepted + " " + built.Refused
                + " " + built.Records + Environment.NewLine, printed.ToString(), StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void TheProgramBuiltInProcessWithTheGeneratorOffPrintsOneRecordPerChain()
    {
        var program = OracleProgram.Build();

        var result = Harness.Run(program.Source, GeneratorOff);

        Assert.Empty(result.Diagnostics);
        Assert.Empty(result.GeneratedSources);
        Assert.Null(result.Failure);
        var records = Records(result.Output);
        Assert.Equal(program.Records, records.Length);
        Assert.Equal(program.Records, records.Select(record => record.Split('\t')[0]).Distinct().Count());
        Assert.All(records, record => Assert.Equal(3, record.Split('\t').Length));
    }

    [Fact]
    public void TheProgramBuiltAsAProjectWithTheGeneratorOffRunsToExitCodeZeroWithOneRecordPerChain()
    {
        var program = OracleProgram.Build();

        var result = ConsumerBuild.Run(program.Source, "-p:LinqLiteEnabled=false");

        Assert.True(result.ExitCode == 0, result.BuildLog);
        Assert.Contains("0 Warning(s)", result.BuildLog, StringComparison.Ordinal);
        Assert.Empty(result.GeneratedFiles);
        Assert.Equal(program.Records, Records(result.Output).Length);
    }

    [Fact]
    public void GeneratorSourcesNameNoCompilerPlatformAndCarryNoCommentsBeyondOneHeaderLine()
    {
        var directory = Path.Combine(RepoRoot.Find(), "tests", "Oracle", "Gen");
        var files = Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)
                && !path.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar))
            .ToList();

        Assert.NotEmpty(files);
        foreach (var path in files)
        {
            var text = File.ReadAllText(path);

            Assert.DoesNotContain("Microsoft.CodeAnalysis", text, StringComparison.Ordinal);
            Assert.True(File.ReadAllLines(path).Count(line => line.TrimStart().StartsWith("//",
                StringComparison.Ordinal)) <= 1, path);
        }

        Assert.DoesNotContain(typeof(OracleProgram).Assembly.GetReferencedAssemblies(),
            r => r.Name!.StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal));
    }
}
