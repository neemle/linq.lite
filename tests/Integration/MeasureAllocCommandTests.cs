using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class MeasureAllocCommandTests
{
    private const string Control = "varying-capture-where-select-sum";

    private const string Expected = "a: 1\nb: 2\n" + Control + ": 3\n";

    private const string Mode = "gcmode concurrent=False server=False\n"
        + "context System.Linq.Enumerable.IsSizeOptimized=False\n";

    private const string Off = "a 40 zero\nb 80 nomore\n" + Control + " 88 info\n";

    private const string On = "a 0 zero\nb 40 nomore\n" + Control + " 88 info\ncontext b worst=40\n";

    [Fact]
    public void TheTableGoesToTheSummaryAndTheFourRunsAreGiven()
    {
        var root = Root();
        var calls = new List<ProcessCall>();
        var summary = Path.Join(root, "summary.md");

        var (code, output, error) = Run(root, calls, Mode + Off, Mode + On, summary);

        Assert.Equal((0, ""), (code, error));
        var table = File.ReadAllText(summary);
        Assert.Contains("| a | zero | 40 | 0 | 40 | 0 |\n| b | nomore | 80 | 40 | 80 | 40 |\n", table);
        Assert.Contains("NativeAOT binary bytes off/on: 100/90\n", table, StringComparison.Ordinal);
        Assert.Contains("jit: context b worst=40\n", table, StringComparison.Ordinal);
        Assert.Contains("aot: gcmode concurrent=False server=False\n", table, StringComparison.Ordinal);
        Assert.EndsWith(
            "Listed: 1 of 3 shapes. Rows: 2 equal. Refused shapes among them: 0.\n\n"
            + "| scenario | platform | off | on | verdict |\n|---|---|---|---|---|\n"
            + $"| {Control} | JIT x86-64 | 88 | 88 | equal |\n| {Control} | NativeAOT x86-64 | 88 | 88 | equal |\n",
            table,
            StringComparison.Ordinal);
        Assert.StartsWith("verified off-jit 0 bytes ", output, StringComparison.Ordinal);
        Assert.EndsWith(table, output, StringComparison.Ordinal);
        Assert.Equal(4, calls.Count);
        Assert.True(calls[2].ClearVariables);
        Assert.Equal("0", calls[2].Variables!["DOTNET_gcConcurrent"]);
        Assert.EndsWith(Path.Join("demo-aot-10.0.x", "off", "Demo"), calls[2].File, StringComparison.Ordinal);
        Assert.Equal(["--measure"], calls[3].Arguments);
    }

    [Theory]
    [InlineData("a 0 zero", "a 1 zero", "FAIL zero-allocation scenario allocates: a zero 40 1 40 1")]
    [InlineData("b 40 nomore", "b 81 nomore", "FAIL more bytes with the generator on than off: b nomore 80 81 80 81")]
    [InlineData(Control + " 88", Control + " 0", "FAIL positive control: the varying-capture scenario reported no")]
    public void AGateThatDoesNotHoldExitsOne(string from, string to, string failure)
    {
        var on = (Mode + On).Replace(from, to, StringComparison.Ordinal);

        var (code, _, error) = Run(Root(), [], Mode + Off, on, null);

        Assert.Equal(1, code);
        Assert.Contains(failure, error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("b 40 nomore\n", "", "jit: expected 6 measure lines")]
    [InlineData("b 40 nomore", "c 40 nomore", "jit on: scenarios differ from expected.txt")]
    [InlineData("b 40 nomore", "b x nomore", "a measure line without a byte count: b x nomore")]
    [InlineData("concurrent=False", "concurrent=True", "JIT, generator on: expected gcmode")]
    [InlineData("Optimized=False", "Optimized=True", "jit-on, aot-on: the run did not see the speed-optimised")]
    [InlineData("context System", "contextSystem", "jit-on, aot-on: the run did not see the speed-optimised")]
    public void ARunThatPrintsSomethingElseFails(string from, string to, string problem)
    {
        var on = (Mode + On).Replace(from, to, StringComparison.Ordinal);

        var failure = Assert.Throws<ToolFailure>(() => Run(Root(), [], Mode + Off, on, null));

        Assert.Contains(problem, failure.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("jit", "JIT, generator off: the demo run failed")]
    [InlineData("aot", "NativeAOT, generator off: the demo run failed")]
    public void AFailedRunShowsItsStandardErrorAndIsNamed(string failing, string problem)
    {
        var root = Root();
        using var error = new StringWriter();
        var command = new MeasureAllocCommand(
            call => Demo([], call, "boom\n", "boom\n", (call.File == "dotnet") == (failing == "jit") ? 1 : 0),
            new ToolContext(TextWriter.Null, _ => null),
            error,
            (_, _, _) => []);

        var failure = Assert.Throws<ToolFailure>(() => command.Execute(["10.0.x", root], root));

        Assert.Equal(problem, failure.Message);
        Assert.Contains("boom", error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void OneArgumentIsAUsageError()
    {
        Assert.Throws<ToolUsage>(() => new MeasureAllocCommand().Execute(["10.0.x"], ""));
    }

    private static string Root()
    {
        var root = Directory.CreateTempSubdirectory("measure-test").FullName;
        DemoReportFixture.Write(root, "samples/Demo/expected.txt", Expected);
        return root;
    }

    private static ProcessResult Demo(List<ProcessCall> calls, ProcessCall call, string off, string on, int exit)
    {
        calls.Add(call);
        if (call.OutputFile is not null)
        {
            File.WriteAllText(call.OutputFile, Expected);
        }

        var mode = call.ErrorFile!.EndsWith("-off.err", StringComparison.Ordinal) ? off : on;
        File.WriteAllText(call.ErrorFile, mode);
        return new ProcessResult(exit, "", "");
    }

    private static (int Code, string Output, string Error) Run(
        string root, List<ProcessCall> calls, string off, string on, string? summary)
    {
        using var output = new StringWriter { NewLine = "\n" };
        using var error = new StringWriter();
        var context = new ToolContext(
            output,
            name => name == "GITHUB_STEP_SUMMARY" ? summary : name == "RUNNER_ARCH" ? "X64" : null);
        var command = new MeasureAllocCommand(
            call => Demo(calls, call, off, on, 0),
            context,
            error,
            (_, _, _) =>
            [
                new(DemoArtifacts.Jit, "off", "/a", 0),
                new(DemoArtifacts.Aot, "off", "/b", 100),
                new(DemoArtifacts.Aot, "on", "/c", 90),
            ]);
        var code = command.Execute(["10.0.x", root], root);
        return (code, output.ToString(), error.ToString());
    }
}
