using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class MeasureCompactCommandTests
{
    private const string Control = "varying-capture-where-select-sum";

    private const string Mode = "gcmode concurrent=False server=False\n"
        + "context System.Linq.Enumerable.IsSizeOptimized=True\n";

    private const string Off = Mode + "a 40 zero\nb 80 nomore\n" + Control + " 88 info\n";

    private const string On = Mode + "a 40 zero\nb 72 nomore\n" + Control + " 96 info\ncontext b worst=72\n";

    private readonly string _root = FakeDocker.Root();

    private readonly List<ProcessCall> _demos = [];

    private readonly List<string[]> _counted = [];

    private readonly StringWriter _output = new() { NewLine = "\n" };

    private readonly StringWriter _error = new() { NewLine = "\n" };

    private readonly FakeDocker _docker = new() { Output = "not the lines of expected.txt\n" };

    public MeasureCompactCommandTests()
    {
        DemoReportFixture.Write(_root, "samples/Demo/expected.txt", "a: 1\nb: 2\n" + Control + ": 3\n");
    }

    private string Folder => Path.Join(_root, "compact");

    [Fact]
    public void ThePairIsBuiltCompactMeasuredPrintedAndItsInstructionsAreCounted()
    {
        Assert.Equal(0, Run(Off, On));

        Assert.Equal("", _error.ToString());
        Assert.EndsWith(
            "### 10.0.x: compact System.Linq, static NativeAOT, bytes per call\n\n"
            + "| scenario | off | gate | on |\n|---|---|---|---|\n"
            + $"| a | 40 | zero | 40 |\n| b | 80 | nomore | 72 |\n| {Control} | 88 | info | 96 |\n"
            + "\n#### Not strictly better: 10.0.x, compact System.Linq, bytes per call\n\n"
            + "Not listed: fewer bytes with the generator on than off. This list fails no run.\n\n"
            + "Listed: 2 of 3 shapes. Rows: 1 worse; 1 equal. Refused shapes among them: 0.\n\n"
            + "| scenario | platform | off | on | verdict |\n|---|---|---|---|---|\n"
            + $"| {Control} | NativeAOT | 88 | 96 | worse |\n| a | NativeAOT | 40 | 40 | equal |\n",
            _output.ToString(),
            StringComparison.Ordinal);
        Assert.Contains("MSBUILD_EXTRA=-p:UseSizeOptimizedLinq=true", _docker.Calls[0].Arguments);
        Assert.Contains(_docker.Calls, call => call.Arguments.Contains("demo-compact-off-10-0"));
        Assert.Contains(_docker.Calls, call => call.Arguments.Contains("demo-compact-on-10-0"));
        Assert.All(_demos, call => Assert.True(call.ClearVariables));
        Assert.All(_demos, call => Assert.Equal("0", call.Variables!["DOTNET_gcConcurrent"]));
        Assert.Equal(
            ["10.0.x", Path.Join(Folder, "off", "Demo"), Path.Join(Folder, "on", "Demo")], Assert.Single(_counted));
    }

    [Fact]
    public void TheResultOfTheInstructionGateIsTheResult()
    {
        Assert.Equal(1, Run(Off, On, instructions: 1));
    }

    [Theory]
    [InlineData("a 40", "a 41", "FAIL more bytes with the generator on than off: a 40 zero 41")]
    [InlineData("b 72", "b 81", "FAIL more bytes with the generator on than off: b 80 nomore 81")]
    [InlineData(Control + " 96", Control + " 0", "FAIL positive control: the varying-capture scenario reported no")]
    public void AGateThatDoesNotHoldExitsOneAndCountsNoInstructions(string from, string to, string failure)
    {
        Assert.Equal(1, Run(Off, On.Replace(from, to, StringComparison.Ordinal)));

        Assert.Contains(failure, _error.ToString(), StringComparison.Ordinal);
        Assert.Empty(_counted);
    }

    [Fact]
    public void WithoutThePositiveControlTheTableFails()
    {
        CompactRow[] rows = [new("a", 40, "zero", 32)];

        Assert.Equal(
            ["FAIL positive control: the varying-capture scenario was not measured"], CompactTable.Failures(rows));
    }

    [Fact]
    public void WithoutAScenarioThatTakesFewerBytesTheTableFails()
    {
        CompactRow[] rows = [new("a", 40, "zero", 40), new(Control, 96, "info", 96)];

        Assert.Equal(
            ["FAIL positive control: no scenario takes fewer bytes with the generator on than off"],
            CompactTable.Failures(rows));
    }

    [Theory]
    [InlineData("concurrent=False", "concurrent=True", "did not print: gcmode concurrent=False server=False")]
    [InlineData("Optimized=True", "Optimized=False", "did not print: context System.Linq.Enumerable.IsSizeOptimized=")]
    [InlineData("b 72 nomore\n", "", "compact, generator on: scenarios differ from expected.txt")]
    [InlineData("b 72", "c 72", "compact, generator on: scenarios differ from expected.txt")]
    [InlineData("b 72", "b x", "a measure line without a byte count: b x nomore")]
    public void ARunThatPrintsSomethingElseFails(string from, string to, string problem)
    {
        var failure = Assert.Throws<ToolFailure>(
            () => Run(Off, On.Replace(from, to, StringComparison.Ordinal)));

        Assert.Contains(problem, failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AFailedRunShowsItsStandardErrorAndIsNamed()
    {
        var failure = Assert.Throws<ToolFailure>(() => Run("boom\n", On, exit: 1));

        Assert.Equal("compact, generator off: the demo run failed", failure.Message);
        Assert.Equal("boom\n", _error.ToString());
    }

    [Fact]
    public void AnOutputThatDiffersBetweenOffAndOnFailsBeforeAnythingIsMeasured()
    {
        var failure = Assert.Throws<ToolFailure>(() => Run(Off, On, printed: "other\n"));

        Assert.Equal("compact: on differs from off", failure.Message);
        Assert.Equal("line 1\n< not the lines of expected.txt\n> other\n", _error.ToString());
        Assert.Empty(_demos);
    }

    [Theory]
    [InlineData()]
    [InlineData("10.0.x")]
    [InlineData("10.0.x", "a", "b")]
    public void AnotherNumberOfArgumentsIsAUsageError(params string[] args)
    {
        Assert.Throws<ToolUsage>(() => new MeasureCompactCommand().Execute(args, ""));
    }

    private int Run(string off, string on, int exit = 0, int instructions = 0, string? printed = null)
    {
        var command = new MeasureCompactCommand(
            call => Path.GetFileName(call.File) == "Demo" ? Demo(call, off, on, exit) : Docker(call, printed),
            new ToolContext(_output, _ => null),
            _error,
            args =>
            {
                _counted.Add(args);
                return instructions;
            });
        return command.Execute(["10.0.x", Folder], _root);
    }

    private ProcessResult Docker(ProcessCall call, string? printed)
    {
        var result = _docker.Run(call);
        if (printed is not null && call.Arguments.Contains("demo-compact-on-10-0") && call.OutputFile is not null)
        {
            File.WriteAllText(call.OutputFile, printed);
        }

        return result;
    }

    private ProcessResult Demo(ProcessCall call, string off, string on, int exit)
    {
        _demos.Add(call);
        var mode = Path.GetFileName(Path.GetDirectoryName(call.File));
        File.WriteAllText(call.ErrorFile!, mode == "off" ? off : on);
        return new ProcessResult(exit, "", "");
    }
}
