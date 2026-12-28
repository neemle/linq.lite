using System.Globalization;
using LinqLite.Emit;
using LinqLite.Oracle;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

[Collection(nameof(WholeCorpusCollection))]
public sealed class OracleProgramTests
{
    private const string NoteOnlyRowLiteralRulesOff = "-p:NoWarn=CA1825%3BCA1861";

    // The largest compilations of the suite end with their process, their memory is not kept by a compiler server.
    private const string CompilerOfItsOwn = "-p:UseSharedCompilation=false";

    private static int Selected(OracleProgram program, string family) =>
        int.Parse(program.Modes.Single(line => line.StartsWith("mode: " + family + " ", StringComparison.Ordinal))
            .Split(' ')[3], System.Globalization.CultureInfo.InvariantCulture);

    private static string Identifier(string state) =>
        state.Replace("[", "Over", StringComparison.Ordinal).Replace("]", "", StringComparison.Ordinal)
            .Replace("(", "With", StringComparison.Ordinal).Replace("=", "Is", StringComparison.Ordinal)
            .Replace(")", "", StringComparison.Ordinal);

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
            "Length3", "Length4", "Length5", "Reach4", "Reach5", "Bare", "Distinct",
            "Twice", "Nested", "Recursive", "Configuring", "DeepSkips", "WrapperRefusals", "Ranges",
            "WrapperOrders", "Carried", "Generic", "Proven", "Walked", "Short",
        };
        var expected = ((TableStates.Cells + plain.Sum(family => Selected(program, family))) * perShape)
            + ((Selected(program, "Typed") + Selected(program, "Cycle")) * withoutOverflow)
            + OracleSet.Default.Chains()
                .Count(chain => chain.Family is ChainFamily.Generated or ChainFamily.Later);

        Assert.Equal(expected, program.Records);
        var rowed = new[]
        {
            "Length3", "Length4", "Length5", "Reach4", "Reach5", "Bare", "Distinct", "Typed", "Cycle",
            "Twice", "Nested", "Recursive", "Configuring", "DeepSkips", "WrapperRefusals", "Ranges",
            "WrapperOrders", "Generated", "Later", "Carried", "Generic", "Proven", "Walked", "Short",
        };
        var methods = (TableStates.Cells * perShape) + rowed.Sum(family => Selected(program, family));
        Assert.Equal(methods, program.Source.Sum(chunk => chunk.Split("private static string C").Length - 1));
    }

    [Fact]
    public void TheTableChainsAreAllExpectedInterceptedAndTheRefusedOnesAreOnlyTheFamilyChainsTheTableDoesNotHold()
    {
        var program = OracleProgram.Build();
        var tableChains = TableStates.Cells * Corpus.EntryCount;

        Assert.True(program.Intercepted >= tableChains);
        Assert.Equal(program.Chains, program.Intercepted + program.Refused);
        Assert.Equal(program.Refused, program.Refusals.Sum(line => int.Parse(line.Split(' ')[^1],
            System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void TheProgramHoldsOneClassOfChainsForEveryStateOfBothRoots()
    {
        var source = DefaultOracle.Program.Source;

        Assert.Contains(UnitTable.States, state => state.Kind == UnitKind.ListWhereSelect);
        // The program has one class for each rule row, named after the state the walk reaches the row by.
        var walked = CorpusRoots.All.SelectMany(StatePaths.Rows).ToList();
        Assert.All(TableStates.All, state => Holds(source, "internal static class "
            + Identifier(Assert.Single(walked, one => one.Row == state.Row && Root(one) == Root(state)).Name)
            + "Chains\n"));
        Holds(source, "List<int> source = new List<int> { 3, -2, 7, 0, 5 };");
        Holds(source, "List<int> source = Trace.NullList()!;");
        Holds(source, "int[] source = Trace.NullArray()!;");
    }

    private static string Root(UnitState state) => state.Source is { } source ? Root(source)
        : state.Name.StartsWith("Array", StringComparison.Ordinal) ? "Array"
        : "List";

    private static void Holds(IEnumerable<string> source, string text) =>
        Assert.Contains(source, chunk => chunk.Contains(text, StringComparison.Ordinal));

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
            var first = Path.Join(directory, "first", "Oracle.cs");
            var second = Path.Join(directory, "second", "Oracle.cs");
            using var printed = new StringWriter();
            using var repeated = new StringWriter();

            Assert.Equal(0, Cli.Run([first], printed));
            Assert.Equal(0, Cli.Run([second], repeated));

            Assert.Equal(ArtifactDigest.Sha256(first), ArtifactDigest.Sha256(second));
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
    [SharedFixture(nameof(OracleRecords))]
    public void TheProgramBuiltInProcessWithTheGeneratorOffPrintsOneRecordPerChain()
    {
        var program = DefaultOracle.Program;

        var parts = OracleRecords.Parts;

        Assert.All(parts, part => Assert.Empty(part.Diagnostics));
        Assert.All(parts, part => Assert.Empty(part.GeneratedSources));
        Assert.All(parts, part => Assert.Null(part.Failure));
        var records = OracleRecords.Lines;
        Assert.Equal(program.Records, records.Count);
        Assert.Equal(program.Records, records.Select(record => record.Split('\t')[0]).Distinct().Count());
        Assert.All(records, record => Assert.Equal(3, record.Split('\t').Length));
    }

    public static TheoryData<int> Parts => [.. OracleParts.Indexes.Select(index => new TheoryDataRow<int>(index)
        .WithTrait(TestListing.TurnTrait, index.ToString(CultureInfo.InvariantCulture)))];

    // One case per part, dealt to the shards of the test run in turn: one case that builds every part outgrows a shard.
    [Theory]
    [MemberData(nameof(Parts))]
    public void TheProgramBuiltAsAProjectWithTheGeneratorOffRunsToExitCodeZeroWithOneRecordPerChain(int index)
    {
        var part = OracleParts.Program(index);

        ConsumerResult result;
        lock (OracleParts.Gate)
        {
            result = ConsumerBuild.Run(string.Concat(part.Source), "-p:LinqLiteEnabled=false",
                NoteOnlyRowLiteralRulesOff, CompilerOfItsOwn);
        }

        Assert.True(result.ExitCode == 0, result.BuildLog);
        Assert.Contains("0 Warning(s)", result.BuildLog, StringComparison.Ordinal);
        Assert.Empty(result.GeneratedFiles);
        Assert.Equal(part.Records, Records(result.Output).Length);
    }

    [Fact]
    public void ThePartsThatAreBuiltAsProjectsHoldEveryRecordOfTheWholeProgram()
    {
        Assert.Equal(DefaultOracle.Program.Records, OracleParts.Programs.Sum(part => part.Records));
    }

    [Fact]
    public void GeneratorSourcesNameNoCompilerPlatformAndCarryNoCommentsBeyondOneHeaderLine()
    {
        var directory = Path.Join(RepoRoot.Find(), "tests", "Oracle", "Gen");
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
