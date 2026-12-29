using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class DemoJitCommandTests
{
    private const string Expected = "one: 1\n";

    [Fact]
    public void GivenBinariesAreRunUntieredWithArgumentsAndNothingIsBuilt()
    {
        var (root, errors) = Folders();
        var calls = new List<ProcessCall>();

        var (code, output, error) = Run(root, call => Demo(calls, call, Expected, 0), ["--measure"],
            ("DEMO_BIN", "/verified"), ("DEMO_ERR", errors));

        Assert.Equal((0, ""), (code, error));
        Assert.Equal(
            "off: output equals expected.txt\non: output equals expected.txt\n",
            output.ReplaceLineEndings("\n"));
        Assert.Equal([Path.Join("/verified", "off", "bin", "Demo.dll"), "--measure"], calls[0].Arguments);
        Assert.Equal([Path.Join("/verified", "on", "bin", "Demo.dll"), "--measure"], calls[1].Arguments);
        Assert.Equal(Path.Join(errors, "jit-on.err"), calls[1].ErrorFile);
        Assert.Equal("0", calls[1].Variables!["DOTNET_TieredCompilation"]);
        Assert.Equal("0", calls[1].Variables!["DOTNET_TieredPGO"]);
        Assert.Equal("0", calls[1].Variables!["DOTNET_gcConcurrent"]);
    }

    [Fact]
    public void WithoutArgumentsTheRunKeepsTheDefaultsOfTheRuntime()
    {
        var (root, _) = Folders();
        var calls = new List<ProcessCall>();

        var (code, _, _) = Run(root, call => Demo(calls, call, Expected, 0), [], ("DEMO_BIN", "/verified"));

        Assert.Equal(0, code);
        Assert.Null(calls[0].Variables);
        Assert.Null(calls[0].ErrorFile);
    }

    [Theory]
    [InlineData("one: 2\n", 0, "off: output differs from expected.txt", "< one: 2")]
    [InlineData("one: 1\ntwo\n", 0, "off: output differs from expected.txt", "< two")]
    [InlineData("one: 1", 0, "off: output differs from expected.txt", "")]
    [InlineData("one: 1\n", 3, "JIT, generator off: the demo run failed", "")]
    public void ARunThatFailsOrPrintsSomethingElseStops(string printed, int exit, string problem, string shown)
    {
        var (root, _) = Folders();
        using var error = new StringWriter();
        var context = new ToolContext(TextWriter.Null, name => name == "DEMO_BIN" ? "/verified" : null);
        var command = new DemoJitCommand(call => Demo([], call, printed, exit), context, error);

        var failure = Assert.Throws<ToolFailure>(() => command.Execute([], root));

        Assert.Equal(problem, failure.Message);
        Assert.Contains(shown, error.ToString(), StringComparison.Ordinal);
    }

    private static (string Root, string Errors) Folders()
    {
        var root = Directory.CreateTempSubdirectory("demo-jit-test").FullName;
        DemoReportFixture.Write(root, "samples/Demo/expected.txt", Expected);
        return (root, Directory.CreateDirectory(Path.Join(root, "errors")).FullName);
    }

    private static ProcessResult Demo(List<ProcessCall> calls, ProcessCall call, string printed, int exit)
    {
        calls.Add(call);
        File.WriteAllText(call.OutputFile!, printed);
        return new ProcessResult(exit, "", "");
    }

    private static (int Code, string Output, string Error) Run(
        string root,
        Func<ProcessCall, ProcessResult> run,
        string[] args,
        params (string Name, string Value)[] variables)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var context = new ToolContext(
            output, name => variables.FirstOrDefault(variable => variable.Name == name).Value);
        var code = new DemoJitCommand(run, context, error).Execute(args, root);
        return (code, output.ToString(), error.ToString());
    }
}
