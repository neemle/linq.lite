using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class DemoAotCommandTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BothModesAreBuiltCheckedRunAndPrintedToTheOutputAndTheLog(bool compressed)
    {
        var root = FakeDocker.Root();
        var docker = new FakeDocker { Compressed = compressed, Errors = "seen\n" };
        var kept = Path.Join(root, "out");
        var log = Path.Join(root, "demo-aot.log");

        var (code, output, error) = Run(root, docker, ["10.0.x"], ("DEMO_OUT", kept), ("DEMO_LOG", log));

        Assert.Equal((0, "seen\nseen\n"), (code, error));
        Assert.Equal("seen\n", File.ReadAllText(Path.Join(kept, "off", "switch.txt")));
        Assert.Equal("seen\n", File.ReadAllText(Path.Join(kept, "on", "switch.txt")));
        const string Lines = "10.0 off: sdk=x bytes=7\n10.0 on: sdk=x bytes=7\n";
        Assert.Equal(Lines, output);
        Assert.Equal(Lines, File.ReadAllText(log));
        Assert.Equal("binary", File.ReadAllText(Path.Join(kept, "on", "Demo")));
        Assert.Equal(FakeDocker.Printed, File.ReadAllText(Path.Join(kept, "off", "output.txt")));
        var first = docker.Calls[0].Arguments;
        Assert.Contains("LINQLITE_VERSION=1.2.3", first);
        Assert.Contains("OPTIMIZATION=Size", first);
        Assert.Contains("LINQLITE_ENABLED=false", first);
        Assert.Equal(["--target", "fetch", "."], first.TakeLast(3));
        Assert.Equal(root, docker.Calls[0].Folder);
        Assert.Contains(docker.Calls, call => call.Arguments.Contains("demo-aot-on-10-0"));
    }

    [Fact]
    public void AnEmptyOptimizationStaysEmptyAndOneModeAndRunArgumentsAreKept()
    {
        var docker = new FakeDocker { Output = "other\n" };

        var (code, output, _) = Run(
            FakeDocker.Root(), docker, ["11.0.x", "on", "demo-aot-plain", "--measure"], ("OPTIMIZATION", ""));

        Assert.Equal((0, "11.0 on: sdk=x bytes=7\n"), (code, output));
        Assert.Contains("OPTIMIZATION=", docker.Calls[0].Arguments);
        Assert.Equal(
            ["run", "--rm", "demo-aot-plain-on-11-0", "--measure"],
            docker.Calls.Single(call => call.Arguments[0] == "run").Arguments);
    }

    [Theory]
    [InlineData("kind", "off: binary is not static")]
    [InlineData("files", "off: image holds 2 files, expected 1")]
    [InlineData("layers", "off: image holds 2 layers, expected 1")]
    [InlineData("output", "off: output differs from samples/Demo/expected.txt")]
    [InlineData("build", "docker build failed with exit code 4")]
    public void AnImageThatBreaksARuleFails(string broken, string problem)
    {
        var docker = new FakeDocker
        {
            Kind = broken == "kind" ? "ELF dynamically linked" : "statically linked",
            Files = broken == "files" ? ["app", "lib"] : ["app"],
            Layers = broken == "layers" ? 2 : 1,
            Output = broken == "output" ? "one: 2\n" : FakeDocker.Printed,
            BuildExit = broken == "build" ? 4 : 0,
        };

        var failure = Assert.Throws<ToolFailure>(() => Run(FakeDocker.Root(), docker, ["10.0.x"]));

        Assert.Equal(problem, failure.Message);
    }

    [Theory]
    [InlineData()]
    [InlineData("10.0.x", "maybe")]
    public void ABadArgumentIsAUsageError(params string[] args)
    {
        Assert.Throws<ToolUsage>(() => Run(FakeDocker.Root(), new FakeDocker(), args));
    }

    [Fact]
    public void WithoutThePackageNothingIsBuilt()
    {
        var root = Directory.CreateTempSubdirectory("demo-aot-empty").FullName;
        var docker = new FakeDocker();

        Assert.Throws<ToolUsage>(() => Run(root, docker, ["10.0.x"]));
        Assert.Empty(docker.Calls);
    }

    [Theory]
    [InlineData("default", "MSBUILD_EXTRA=")]
    [InlineData("compact", "MSBUILD_EXTRA=-p:UseSizeOptimizedLinq=true")]
    public void TheOracleRunIsTheNativeBuildOfTheOracleProgramWithTheWantedLinqAndItsGeneratorOutput(
        string linq, string extra)
    {
        var root = FakeDocker.Root();
        var docker = new FakeDocker { Errors = "seen\n" };
        var work = Path.Join(root, "oracle-aot");
        using var output = new StringWriter { NewLine = "\n" };
        using var error = new StringWriter();
        var context = new ToolContext(output, name => name == "ORACLE_AOT_OUT" ? work : null);
        var generated = new List<ProcessCall>();
        var command = new OracleAotCommand(
            call =>
            {
                if (call.File != "dotnet")
                {
                    return docker.Run(call);
                }

                generated.Add(call);
                return new ProcessResult(0, "1 1 1 0 1\n", "generated\n");
            },
            context,
            error);

        Assert.Equal(0, command.Execute(["10.0.x", "on", linq, "2/5"], root));

        Assert.Equal("generated\nseen\n", error.ToString());
        Assert.Equal(["--shard", "2/5"], generated.Single().Arguments.TakeLast(2));
        Assert.Equal("1 1 1 0 1\n", File.ReadAllText(Path.Join(work, "gen.txt")));
        Assert.Equal("10.0 on: sdk=x bytes=7\n", File.ReadAllText(Path.Join(work, "aot.log")));
        Assert.Contains(extra, docker.Calls[0].Arguments);
        Assert.Contains("PROJECT=tests/Oracle/Run", docker.Calls[0].Arguments);
        Assert.Contains("BIN=Run", docker.Calls[0].Arguments);
        Assert.Contains(docker.Calls, call => call.Arguments.Contains($"type=local,dest={work}/on/gen"));
        Assert.True(File.Exists(Path.Join(work, "on", "Run")));
        Assert.True(File.Exists(Path.Join(work, "on", "switch.txt")));
    }

    [Theory]
    [InlineData("10.0.x")]
    [InlineData("10.0.x", "on")]
    [InlineData("10.0.x", "maybe", "default")]
    [InlineData("10.0.x", "on", "2/5")]
    [InlineData("10.0.x", "on", "default", "2/5", "x")]
    public void TheOracleRunNeedsAChannelAModeAndALinq(params string[] args)
    {
        Assert.Throws<ToolUsage>(() => new OracleAotCommand().Execute(args, ""));
    }

    private static (int Code, string Output, string Error) Run(
        string root, FakeDocker docker, string[] args, params (string Name, string Value)[] variables)
    {
        using var output = new StringWriter { NewLine = "\n" };
        using var error = new StringWriter();
        var context = new ToolContext(
            output, name => Array.Find(variables, variable => variable.Name == name).Value);
        var code = new DemoAotCommand(docker.Run, context, error).Execute(args, root);
        return (code, output.ToString(), error.ToString());
    }
}
