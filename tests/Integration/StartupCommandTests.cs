using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class StartupCommandTests
{
    [Fact]
    public void TheNativeStageKeepsABinaryForEachArmAndCountThatTheComparisonReads()
    {
        var root = Root();
        var folder = Path.Join(root, "out");
        var docker = new FakeDocker();
        var compare = new Compare();

        var (code, output) = Run(root, docker.Run, compare, "10.0.x", "aot", "aot-x", folder);

        Assert.Equal(7, code);
        Assert.Equal(["aot-x", "aot", folder], compare.Asked);
        Assert.Equal(9, output.Split('\n').Count(line => line.StartsWith("10.0 ", StringComparison.Ordinal)));
        Assert.All(
            Binaries(folder, true), binary => Assert.Equal("binary", File.ReadAllText(binary)));
        Assert.Contains(docker.Calls, call => call.Arguments.Contains("MSBUILD_EXTRA=-p:StartupProgram=Statics-100"));
        Assert.Contains(docker.Calls, call => call.Arguments.Contains("PROJECT=tests/Startup"));
        Assert.Contains(docker.Calls, call => call.Arguments.Contains("startup-aot-on-10-0"));
    }

    [Fact]
    public void TheJitStageBuildsAConsumerForEachArmAndCount()
    {
        var root = Root();
        var folder = Path.Join(root, "out");
        var asked = new List<ProcessCall>();

        var (code, output) = Run(root, call => Built(asked, call), new Compare(), "10.0.x", "jit", "jit-x", folder);

        Assert.Equal((7, 9), (code, asked.Count));
        Assert.All(Binaries(folder, false), binary => Assert.True(File.Exists(binary), binary));
        Assert.Contains("Chains-10-on: 0 generated sources", output, StringComparison.Ordinal);
        Assert.Equal(3, asked.Count(call => call.Arguments.Contains("-p:LinqLiteEnabled=true")));
        Assert.Contains(asked, call => call.Arguments.Contains("-p:StartupProgram=Statics-1"));
        Assert.True(File.Exists(Path.Join(root, "tests", "Startup", "Out", "Chains-10", "Site9.cs")));
    }

    [Theory]
    [InlineData("10.0.x", "jit", "label")]
    [InlineData("10.0.x", "both", "label", "/out")]
    [InlineData("10.0.x", "aot", "label", "relative")]
    public void AWrongArgumentIsAUsageErrorBeforeAnyBuild(params string[] args)
    {
        var usage = Assert.Throws<ToolUsage>(() => Run(
            "root", _ => throw new InvalidOperationException("built"), new Compare(), args));

        Assert.StartsWith("usage: startup ", usage.Message, StringComparison.Ordinal);
    }

    private static (int Code, string Output) Run(
        string root, Func<ProcessCall, ProcessResult> run, ICommand compare, params string[] args)
    {
        using var output = new StringWriter { NewLine = "\n" };
        var command = new StartupCommand(run, new ToolContext(output, _ => null), TextWriter.Null, compare);
        return (command.Execute(args, root), output.ToString());
    }

    private static IEnumerable<string> Binaries(string folder, bool native) =>
        StartupArm.All.SelectMany(arm => StartupArm.Counts.Select(
            sites => StartupCompareCommand.Binary(folder, arm, sites, native)));

    private static ProcessResult Built(List<ProcessCall> asked, ProcessCall call)
    {
        asked.Add(call);
        var target = call.Arguments[call.Arguments.ToList().IndexOf("-o") + 1];
        DemoReportFixture.Write(target, "Startup.dll", "");
        return new ProcessResult(0, "", "");
    }

    private static string Root()
    {
        var root = FakeDocker.Root();
        DemoReportFixture.Write(
            root,
            "src/Package/Package.csproj",
            "<VersionPrefix>1.2.3</VersionPrefix>\n<VersionSuffix></VersionSuffix>");
        foreach (var template in StartupSources.Templates)
        {
            DemoReportFixture.Write(
                root, "tests/Startup/" + template + ".cs", "internal static class Site0\n{\n}\n");
        }

        return root;
    }

    private sealed class Compare : ICommand
    {
        public string[] Asked { get; private set; } = [];

        public string Name => "startup-compare";

        public int Run(string[] args)
        {
            Asked = args;
            return 7;
        }
    }
}
