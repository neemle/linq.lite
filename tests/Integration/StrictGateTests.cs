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

        var problems = LedgerChecker.Problems(done, [.. operators, "NewOperator"], [.. program, "NewShape"]);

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
        var failure = Assert.Throws<ToolFailure>(() => Ledger.Parse("{\"abuot\": \"\"}"));

        Assert.StartsWith("the ledger does not read", failure.Message, System.StringComparison.Ordinal);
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
    private static (Ledger Ledger, IReadOnlyList<string> Operators, IReadOnlyList<string> Program) Repository()
    {
        var root = RepoRoot.Find();
        var ledger = Ledger.Read(root);
        var operators = ledger.Families.SelectMany(family => family.Operators).Except(ledger.NotInCode).ToList();
        return (ledger, operators, StrictShapes.Read(root).Select(method => method.Name).ToList());
    }

    private static LedgerFamily Family(Ledger ledger, string name)
    {
        return ledger.Families.Single(family => family.Name == name);
    }
}
