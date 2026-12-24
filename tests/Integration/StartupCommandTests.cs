using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class StartupCommandTests
{
    private const string Template = "internal static class Site0\n{\n}\n";

    [Fact]
    public void TheJitStageBuildsEveryProgramOfEveryArmWhereTheComparisonReadsIt()
    {
        var root = Root();
        var target = Path.Join(root, "work");
        var asked = new List<ProcessCall>();

        new StartupCommand(call => Built(asked, call), Context()).Execute(["10.0.x", "jit", "label", target], root);

        Assert.Equal(StartupArm.All.Count * StartupArm.Counts.Count, asked.Count);
        Assert.All(asked, call => Assert.Equal(Path.Join(root, "tests/Startup"), call.Arguments[1]));
        Assert.Equal(9, asked.Count(call => call.Arguments.Contains("-p:LinqLiteEnabled=true")));
        Assert.Contains(asked, call => call.Arguments.Contains("-p:StartupProgram=Statics-100"));
        Assert.All(
            StartupArm.All.SelectMany(arm => StartupArm.Counts.Select(sites => (arm, sites))),
            pair => Assert.True(File.Exists(StartupCompareCommand.Binary(target, pair.arm, pair.sites, false))));
        Assert.True(File.Exists(Path.Join(root, "tests", "Startup", "Out", "Chains-10", "Site9.cs")));
    }

    [Fact]
    public void TheNativeStageBuildsEveryProgramWithTheLinqOfTheEnvironmentAndKeepsItsBinary()
    {
        var root = Root();
        var target = Path.Join(root, "work");
        var docker = new FakeDocker { Output = "startup 5\n" };
        var context = Context(("MSBUILD_EXTRA", "-p:UseSizeOptimizedLinq=false"));

        new StartupCommand(docker.Run, context).Execute(["10.0.x", "aot", "label", target], root);

        var builds = docker.Calls.Where(call => call.Arguments[0] == "build").ToList();
        Assert.All(builds, call => Assert.Contains("PROJECT=tests/Startup", call.Arguments));
        Assert.All(builds, call => Assert.Contains("BIN=Startup", call.Arguments));
        const string extra = "MSBUILD_EXTRA=-p:UseSizeOptimizedLinq=false -p:StartupProgram=Chains-1 "
            + "-p:IlcGenerateMapFile=true";
        Assert.Contains(builds, call => call.Arguments.Contains(extra));
        Assert.Equal(24, docker.Calls.Count(call => call.Arguments[0] == "run"));
        Assert.All(
            StartupArm.All.SelectMany(arm => StartupArm.Counts.Select(sites => (arm, sites))),
            pair => Assert.True(File.Exists(StartupCompareCommand.Binary(target, pair.arm, pair.sites, true))));
    }

    [Theory]
    [InlineData("10.0.x", "jit", "label")]
    [InlineData("10.0.x", "native", "label", "/work")]
    [InlineData("10.0.x", "jit", "label", "work")]
    public void AWrongCallIsAUsageErrorBeforeAnythingIsWritten(params string[] args)
    {
        var root = Root();
        var command = new StartupCommand(_ => throw new InvalidOperationException("built"), Context());

        Assert.Throws<ToolUsage>(() => command.Execute(args, root));
        Assert.False(Directory.Exists(Path.Join(root, "tests", "Startup", "Out")));
    }

    private static ProcessResult Built(List<ProcessCall> asked, ProcessCall call)
    {
        asked.Add(call);
        var binaries = call.Arguments[call.Arguments.ToList().IndexOf("-o") + 1];
        Directory.CreateDirectory(binaries);
        File.WriteAllText(Path.Join(binaries, "Startup.dll"), "");
        return new ProcessResult(0, "", "");
    }

    private static ToolContext Context(params (string Name, string Value)[] variables) => new(
        TextWriter.Null,
        name => variables.Where(variable => variable.Name == name).Select(variable => variable.Value).FirstOrDefault());

    private static string Root()
    {
        var root = FakeDocker.Root();
        DemoReportFixture.Write(root, "src/Package/Package.csproj", "<VersionPrefix>1.2.3</VersionPrefix>");
        foreach (var name in StartupSources.Templates)
        {
            DemoReportFixture.Write(root, "tests/Startup/" + name + ".cs", Template);
        }

        return root;
    }
}
