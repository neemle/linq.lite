using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class InstrWarningsTests
{
    private const string X64 = "x86-64";
    private const string Arm64 = "ARM64";

    private static readonly string[] Platforms = ["JIT x86-64", "JIT ARM64", "NativeAOT x86-64", "NativeAOT ARM64"];

    private static readonly string[] Approved =
    [
        "concat-empty-tolist|JIT x86-64", "concat-empty-tolist|JIT ARM64",
        "concat-empty-tolist|NativeAOT x86-64", "concat-empty-tolist|NativeAOT ARM64",
        "conditional-null-where-count|JIT x86-64", "conditional-null-where-count|JIT ARM64",
        "segment-lambda-throws|NativeAOT x86-64",
        "string-lambda-throws|NativeAOT x86-64", "string-lambda-throws|NativeAOT ARM64",
        "grid-lambda-throws|NativeAOT x86-64",
        "dictionary-lambda-throws|NativeAOT x86-64",
        "linked-list-lambda-throws|NativeAOT x86-64",
        "hash-set-lambda-throws|NativeAOT x86-64",
        "values-lambda-throws|NativeAOT x86-64",
        "subclass-list-lambda-throws|NativeAOT x86-64", "subclass-list-lambda-throws|NativeAOT ARM64",
        "immutable-array-lambda-throws|NativeAOT ARM64",
    ];

    private readonly IReadOnlyList<string> names = InstrManifests.RealNames();

    [Fact]
    public void TheListExcusesExactlyTheApprovedRowsOnTheApprovedPlatforms()
    {
        var excused = names.SelectMany(name => Platforms.Where(p => InstrWarnings.Excuses(name, p))
            .Select(platform => $"{name}|{platform}"));

        Assert.Equal(Approved.Order(), excused.Order());
        Assert.Empty(InstrWarnings.Names.Except(names));
        Assert.False(InstrWarnings.Excuses("generic-repeat-tolist", "NativeAOT x86-64"));
    }

    [Theory]
    [InlineData("concat-empty-tolist", X64, true, true)]
    [InlineData("concat-empty-tolist", Arm64, true, true)]
    [InlineData("conditional-null-where-count", Arm64, true, false)]
    [InlineData("segment-lambda-throws", X64, false, true)]
    [InlineData("immutable-array-lambda-throws", Arm64, false, true)]
    public void AListedRowAboveOnItsListedPlatformOnlyWarns(string name, string heading, bool jit, bool aot)
    {
        var (code, text) = Gate(heading, Row(name, jit, aot));

        Assert.Equal(0, code);
        Assert.Equal((jit, aot), (Warned(text, "JIT " + heading, name), Warned(text, "NativeAOT " + heading, name)));
        var count = (jit ? 1 : 0) + (aot ? 1 : 0);
        Assert.Contains($"Above System.Linq, warned: {count}. No longer above", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("generic-repeat-tolist", X64, false, true)]
    [InlineData("generic-repeat-tolist", Arm64, true, false)]
    [InlineData("where-select-count", X64, false, true)]
    [InlineData("segment-lambda-throws", Arm64, false, true)]
    [InlineData("segment-lambda-throws", X64, true, false)]
    [InlineData("immutable-array-lambda-throws", X64, false, true)]
    [InlineData("conditional-null-where-count", X64, false, true)]
    [InlineData("concat-empty-tolist", "riscv64", false, true)]
    [InlineData("concat-empty-tolist", null, false, true)]
    public void ARowOrPlatformThatIsNotListedFails(string name, string? heading, bool jit, bool aot)
    {
        var (code, text) = Gate(heading, Row(name, jit, aot));

        Assert.Equal(1, code);
        Assert.DoesNotContain($"::{name} executes", text, StringComparison.Ordinal);
    }

    [Fact]
    public void AWarningCarriesItsFiguresAndARowThatIsNoLongerAboveIsShownAsAbleToLeave()
    {
        var row = InstrManifests.Row("concat-empty-tolist", offAot: 500, onAot: 700);

        var (code, text) = Gate(X64, row);

        Assert.Equal(0, code);
        Assert.Contains(
            "::warning title=Instruction warning NativeAOT x86-64::concat-empty-tolist executes more instructions "
            + "with the generator on than off: net Ir 500 off, 700 on\n",
            text,
            StringComparison.Ordinal);
        Assert.Contains(
            "| concat-empty-tolist | NativeAOT x86-64 | 5.0 | 7.0 | above, warning |\n",
            text,
            StringComparison.Ordinal);
        Assert.Contains(
            "| concat-empty-tolist | JIT x86-64 | 3.0 | 2.0 | not above, can leave the list |\n",
            text,
            StringComparison.Ordinal);
        Assert.Contains("warned: 1. No longer above, can leave the list: 10.\n", text, StringComparison.Ordinal);
        Assert.Contains(InstrWarnings.Reason, text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"instr-leg":{"result":"failure"}}""")]
    [InlineData("""{"instr-leg":{"result":"success"},"demo-compact":{"result":"skipped"}}""")]
    public void ALegThatDidNotSucceedStillFails(string needs)
    {
        var failure = Assert.Throws<ToolFailure>(() => Gate(X64, Row("concat-empty-tolist", true, true), needs));

        Assert.StartsWith("not every needed job succeeded", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AListedRowWithoutOneOfItsFiguresStillFails()
    {
        var row = Row("concat-empty-tolist", true, true);
        var partial = row with { Runs = row.Runs.Take(3).ToList() };

        var failure = Assert.Throws<ToolFailure>(() => Gate(X64, partial));

        Assert.Contains("does not hold the four runs", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AListedNameThatExpectedTxtLacksIsAProblem()
    {
        var remaining = names.Where(n => n != "grid-lambda-throws").ToList();

        var problems = GateChecks.Problems(remaining, InstrManifests.Legs(remaining, 4));

        Assert.Equal(
            ["the instruction warning list names scenario grid-lambda-throws, which is not in expected.txt"],
            problems);
    }

    [Fact]
    public void TheCompactInstructionComparisonWarnsForEveryGatedRowAboveAndCounts()
    {
        using var output = new StringWriter { NewLine = "\n" };
        ScenarioMeasure[] rows = [Compact("a", "zero", 10, 11), Compact("b", "nomore", 10, 10)];

        var code = InstrCompactCommand.Gate("10.0.x", [.. rows, Compact("c", "info", 10, 99)], 1, Tool(output));

        Assert.Equal(0, code);
        var text = output.ToString();
        Assert.Contains(
            "::warning title=Instruction warning NativeAOT ARM64::a executes more instructions with the generator on "
            + "than off: net Ir 10 off, 11 on\n",
            text,
            StringComparison.Ordinal);
        Assert.Contains("Instruction warnings: 1 of 3 rows above off. ", text, StringComparison.Ordinal);
        Assert.DoesNotContain("::b executes", text, StringComparison.Ordinal);
        Assert.DoesNotContain("::c executes", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ACompactRowWithoutAFigureStillFails()
    {
        ScenarioMeasure[] rows = [new("a", "zero", [new("off-aot", 0, 10)])];

        Assert.Throws<InvalidOperationException>(
            () => InstrCompactCommand.Gate("10.0.x", rows, 1, Tool(TextWriter.Null)));
    }

    [Fact]
    public void MoreBytesStillFailForARowTheInstrGateExcuses()
    {
        CompactRow[] rows =
        [
            new("concat-empty-tolist", 40, "nomore", 48),
            new(AllocTable.Control, 88, "info", 80),
        ];

        Assert.Equal(
            ["FAIL more bytes with the generator on than off: concat-empty-tolist 40 nomore 48"],
            CompactTable.Failures(rows));
    }

    private static ToolContext Tool(TextWriter output)
    {
        return new ToolContext(output, name => name == "RUNNER_ARCH" ? "ARM64" : null);
    }

    private static ScenarioMeasure Compact(string name, string mark, long off, long on)
    {
        return new ScenarioMeasure(name, mark, [new("off-aot", 0, off), new("on-aot", 0, on)]);
    }

    private static bool Warned(string text, string platform, string name)
    {
        return text.Contains($"::warning title=Instruction warning {platform}::{name} ", StringComparison.Ordinal);
    }

    private static ScenarioMeasure Row(string name, bool jitAbove, bool aotAbove)
    {
        long[] nets = [300, jitAbove ? 301 : 200, 500, aotAbove ? 501 : 400];
        var runs = InstrBinaries.Labels.Select((label, i) => new RunCount(label, 1000, 1000 + nets[i])).ToList();
        return new ScenarioMeasure(name, "nomore", runs);
    }

    private (int Code, string Text) Gate(
        string? heading, ScenarioMeasure changed, string needs = """{"instr-leg":{"result":"success"}}""")
    {
        var folder = Directory.CreateTempSubdirectory("instr-warnings").FullName;
        var leg = InstrManifests.Leg(names, 0, 1);
        var rows = leg.Scenarios.Select(row => row.Name == changed.Name ? changed : row).ToList();
        ManifestFiles.Write(folder, leg with { Scenarios = rows });
        using var output = new StringWriter { NewLine = "\n" };
        var tool = new ToolContext(output, name => name == "NEEDS" ? needs : null);
        string[] args = heading is null ? ["10.0.x", folder] : ["10.0.x", folder, heading];

        var code = new InstrGateCommand(tool).Run(args);

        return (code, output.ToString());
    }
}
