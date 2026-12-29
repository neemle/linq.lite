using System.Collections.Generic;
using System.IO;
using System.Linq;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class StrictGateTests
{
    private static readonly StrictMargin Margin = new(2, 0.01);

    [Theory]
    [InlineData(40, 39, 1000, 900, "")]
    [InlineData(0, 0, 1000, 900, "")]
    [InlineData(40, 40, 1000, 900, "bytes")]
    [InlineData(0, 8, 1000, 900, "bytes")]
    [InlineData(40, 39, 1000, 1000, "instructions")]
    [InlineData(40, 39, 1000, 990, "instructions")]
    [InlineData(40, 39, 1000, 989, "")]
    [InlineData(40, 39, 50, 48, "instructions")]
    [InlineData(40, 39, 50, 47, "")]
    [InlineData(40, 41, 150, 520, "bytes instructions")]
    public void RuleWantsStrictlyFewerBytesAndInstructionsBeyondTheMargin(
        long offBytes, long onBytes, long offIr, long onIr, string expected)
    {
        var row = new StrictRow("shape", "JIT", 8, offBytes, onBytes, offIr * 100, onIr * 100, 100, true);

        Assert.Equal(expected, string.Join(' ', StrictRule.Failures(row, Margin)));
    }

    // Instructions of a hundred calls: a gain of exactly one percent, which a quotient per call in binary put above it.
    [Theory]
    [InlineData(20200, 19998, "instructions")]
    [InlineData(20300, 20097, "instructions")]
    [InlineData(20500, 20295, "instructions")]
    [InlineData(20500, 20294, "")]
    public void RuleTakesAGainOfTheMarginItselfForNoise(long offIr, long onIr, string expected)
    {
        var row = new StrictRow("shape", "JIT", 8, 40, 39, offIr, onIr, 100, true);

        Assert.Equal(expected, string.Join(' ', StrictRule.Failures(row, Margin)));
    }

    [Fact]
    public void RuleFailsARowWhoseResultsDiffer()
    {
        var row = new StrictRow("shape", "JIT", 8, 40, 0, 1000, 10, 1, false);

        Assert.Equal(["result"], StrictRule.Failures(row, Margin));
    }

    [Fact]
    public void ReportsNameTheShapeByTheMethodOfTheLine()
    {
        ShapeMethod[] methods = [new("First", "A.cs", 3), new("Second", "A.cs", 5), new("Third", "A.cs", 9)];
        const string Log = "/r/tests/Strict/A.cs(3,40): warning LQL0001: Intercepted Where.Count [/r/S.csproj]\n"
            + "  /r/tests/Strict/A.cs(6,9): warning LQL0002: Refused [NoTerminal] Take [/r/S.csproj]\r\n"
            + "/r/tests/Strict/A.cs(6,9): warning LQL0001: Intercepted Join.Count [/r/S.csproj]\n";

        var outcomes = StrictReports.Outcomes(Log, methods, ["First", "Second", "Third"]);

        Assert.Equal(
            [
                new StrictOutcome("First", true, "Intercepted Where.Count"),
                new StrictOutcome("Second", false, "Refused [NoTerminal] Take"),
                new StrictOutcome("Third", false, "no report of the generator"),
            ],
            outcomes);
    }

    [Fact]
    public void ReportsOfEveryRuntimeBuildAreReadAndOneThatDecidesOtherwiseIsNamed()
    {
        ShapeMethod[] methods = [new("First", "A.cs", 3), new("Second", "A.cs", 5), new("Third", "A.cs", 9)];
        const string Jit = "A.cs(3,1): warning LQL0001: Intercepted First\nA.cs(5,1): warning LQL0001: Intercepted S\n";
        const string Aot = "A.cs(3,1): warning LQL0001: Intercepted First\nA.cs(9,1): warning LQL0001: Intercepted T\n";
        StrictPair[] pairs = [Pair(StrictBuild.Jit, Jit), Pair(StrictBuild.Aot, Aot)];

        var outcomes = StrictReports.Outcomes(pairs, methods, ["First", "Second", "Third"]);

        Assert.Equal(
            [
                new StrictOutcome("First", true, "Intercepted First"),
                new StrictOutcome("Second", true, "Intercepted S", "NativeAOT leaves it: no report of the generator"),
                new StrictOutcome("Third", false, "no report of the generator", "NativeAOT takes it: Intercepted T"),
            ],
            outcomes);
        var verdict = StrictVerdict.Of(Repository().Ledger, [new StrictManifest(0, 1, outcomes, [])]);
        Assert.Contains("shape Second: NativeAOT leaves it: no report of the generator", verdict.Problems);
        Assert.Contains("shape Third: NativeAOT takes it: Intercepted T", verdict.Problems);
    }

    [Fact]
    public void ATakenShapeWithoutARowOfARuntimeIsAProblem()
    {
        StrictOutcome[] shapes =
        [
            new("ArraySum", true, ""), new("ListSum", true, ""), new("ArrayMax", false, ""),
        ];
        StrictRow[] rows = [new("ArraySum", StrictBuild.Jit, 8, 40, 0, 1000, 10, 1, true)];

        var verdict = StrictVerdict.Of(Repository().Ledger, [new StrictManifest(0, 1, shapes, rows)]);

        Assert.False(verdict.Passes);
        Assert.Equal(
            [
                "shape ArraySum is taken and has no measured row on NativeAOT",
                "shape ListSum is taken and has no measured row on JIT",
                "shape ListSum is taken and has no measured row on NativeAOT",
            ],
            verdict.Problems.Where(problem => problem.Contains("measured row", System.StringComparison.Ordinal)));
    }

    [Fact]
    public void LedgerNamesAShapeWhoseSourceIsNotTheOneItsMethodStartsOn()
    {
        var (ledger, operators, program) = Repository();
        var changed = ledger with
        {
            Shapes =
            [
                .. ledger.Shapes.Select(shape => shape.Name switch
                {
                    "ArrayWhereCount" => shape with { Source = "list" },
                    "GenericListWhereCount" => shape with { Source = "array" },
                    "RangeWhereCount" => shape with { Source = "enumerable" },
                    _ => shape,
                }),
            ],
        };

        var problems = LedgerChecker.Problems(changed, operators, program);

        Assert.Contains("shape ArrayWhereCount: the ledger gives the source 'list', its method starts on 'array'",
            problems);
        Assert.Contains("shape GenericListWhereCount: the ledger gives the source 'array', its method starts on 'list'",
            problems);
        Assert.Contains("shape RangeWhereCount: the ledger gives the source 'enumerable', its method starts on 'range'",
            problems);
    }

    [Theory]
    [InlineData("pending", false)]
    [InlineData("run 17", false)]
    [InlineData("https://example.org/runs/17", false)]
    [InlineData("52365502821", true)]
    [InlineData("https://github.com/owner/repository/actions/runs/52365502821", true)]
    public void AMeasuredRefusalNamesACiRun(string run, bool named)
    {
        var (ledger, _, _) = Repository();

        var problems = LedgerReasons.Problems(ledger, "shape S", LedgerReasons.Measured, run);

        Assert.Equal(named, !problems.Any());
    }

    [Fact]
    public void ARepeatedStageCellHasItsOwnClassBesideIt()
    {
        var (ledger, _, _) = Repository();

        foreach (var family in ledger.Families.Where(family => family.Kind == LedgerFamily.Stage))
        {
            var repeated = LedgerCells.Of(ledger, family)
                .Where(cell => cell.Values["position"] == "repeated")
                .ToList();

            Assert.NotEmpty(repeated);
            Assert.All(repeated, cell =>
                Assert.True(cell.Values["before"] == family.Class || cell.Values["after"] == family.Class, cell.Key));
        }
    }

    [Fact]
    public void LedgerOfTheRepositoryHasNoProblemAndOneStatusForEveryCell()
    {
        var (ledger, operators, program) = Repository();

        Assert.Empty(LedgerChecker.Problems(ledger, operators, program));
        var counts = LedgerCounts.Of(ledger);
        Assert.Equal(ledger.Families.Count, counts.Count);
        Assert.All(counts, count => Assert.Equal(LedgerCells.Of(ledger, Family(ledger, count.Family)).Count(),
            count.Cells));
        Assert.True(counts.Sum(count => count.Generated) > 0);
        Assert.True(counts.Sum(count => count.Refused) > 0);
        Assert.True(counts.Sum(count => count.NotBuilt) > 0);
    }

    [Fact]
    public void LedgerNamesAnUnlistedOperatorAndShapeAndAFamilyDoneTooEarly()
    {
        var (ledger, operators, program) = Repository();
        var done = ledger with
        {
            Families = [.. ledger.Families.Select(family => family with { Done = family.Name == "filter" })],
        };

        var problems = LedgerChecker.Problems(
            done, [.. operators, "NewOperator"], [.. program, new ShapeMethod("NewShape", "A.cs", 1)]);

        Assert.Contains("NewOperator belongs to no family", problems);
        Assert.Contains("shape NewShape of tests/Strict is not listed", problems);
        Assert.Contains(problems, problem => problem.StartsWith("family filter is marked done with ",
            System.StringComparison.Ordinal));
    }

    [Fact]
    public void LedgerTakesNoReasonOutsideTheListAndNoMeasuredRefusalWithoutItsRun()
    {
        var (ledger, operators, program) = Repository();
        var changed = ledger with
        {
            Shapes =
            [
                .. ledger.Shapes.Select(shape => shape.Name switch
                {
                    "ArraySum" => shape with { Reason = "too-hard" },
                    "ArrayMax" => shape with { Reason = LedgerReasons.Measured },
                    _ => shape,
                }),
            ],
        };

        var problems = LedgerChecker.Problems(changed, operators, program);

        Assert.Contains("shape ArraySum: 'too-hard' is no reason of the fixed list", problems);
        Assert.Contains("shape ArrayMax: measured-not-better names no run", problems);
    }

    [Fact]
    public void LedgerNamesARefusalOfACellAShapeShowsAsGenerated()
    {
        var (ledger, operators, program) = Repository();
        var where = new Dictionary<string, IReadOnlyList<string>> { ["sink"] = ["count"] };
        var changed = ledger with { Refused = [new LedgerRefusal(["filter"], where, "no-terminal")] };

        var problems = LedgerChecker.Problems(changed, operators, program);

        Assert.Contains(problems, problem => problem.StartsWith("refusal 1 refuses the cell filter ",
            System.StringComparison.Ordinal));
    }

    [Fact]
    public void LedgerRefusesAMemberItDoesNotHave()
    {
        var whole = File.ReadAllText(Path.Join(RepoRoot.Find(), Ledger.File));
        var changed = "{\"abuot\": \"\"," + whole.TrimStart()[1..];

        var failure = Assert.Throws<ToolFailure>(() => Ledger.Parse(changed));

        Assert.StartsWith("the ledger does not read", failure.Message, System.StringComparison.Ordinal);
        Assert.Contains("abuot", failure.Message, System.StringComparison.Ordinal);
    }

    [Fact]
    public void ReportListsFailingRowsAndFailsOnlyWhenTheGateIsRequired()
    {
        var folder = Directory.CreateTempSubdirectory("strict-test-");
        try
        {
            var legs = Path.Join(folder.FullName, "legs");
            StrictOutcome[] shapes = [new("ListWhereCount", true, "Intercepted Where.Count")];
            StrictRow[] rows = [new("ListWhereCount", "JIT", 10000, 48, 0, 160358, 517363, 1, true)];
            ManifestFiles.Write(legs, "strict-0.json", new StrictManifest(0, 1, shapes, rows));
            string[] args = ["10.0.x", legs, "x86-64", Path.Join(folder.FullName, "out")];

            var (reported, text) = Report(args, null);
            var (required, _) = Report(args, "required");

            Assert.Equal(0, reported);
            Assert.Equal(1, required);
            Assert.Contains("(report only)", text, System.StringComparison.Ordinal);
            Assert.Contains(
                "| ListWhereCount | JIT | 10000 | 48 | 0 | 160358.0 | 517363.0 | instructions |",
                text,
                System.StringComparison.Ordinal);
            Assert.Contains(
                "ListWhereCount\tJIT\t10000\t48\t0\t160358.0\t517363.0\tinstructions\n",
                File.ReadAllText(Path.Join(args[3], "strict-10.0.x-x86-64.tsv")),
                System.StringComparison.Ordinal);
        }
        finally
        {
            folder.Delete(true);
        }
    }

    private static (int Code, string Text) Report(string[] args, string? gate)
    {
        using var output = new StringWriter();
        var context = new ToolContext(output, name => name == "STRICT_GATE" ? gate : null);
        var code = new StrictReportCommand(context).Execute(args, RepoRoot.Find());
        return (code, output.ToString());
    }

    // The operators are the ledger's own list: that it covers the generator's is for ledger-check, which only reports
    // until the gate is required. A new operator kind must not fail this class.
    private static (Ledger Ledger, IReadOnlyList<string> Operators, IReadOnlyList<ShapeMethod> Program) Repository()
    {
        var root = RepoRoot.Find();
        var ledger = Ledger.Read(root);
        var operators = ledger.Families.SelectMany(family => family.Operators).Except(ledger.NotInCode).ToList();
        return (ledger, operators, StrictShapes.Read(root));
    }

    private static StrictPair Pair(string runtime, string log)
    {
        var binary = new StrictBinary([], new Dictionary<string, string>(), log);
        return new StrictPair(runtime, binary, binary);
    }

    private static LedgerFamily Family(Ledger ledger, string name)
    {
        return ledger.Families.Single(family => family.Name == name);
    }
}
