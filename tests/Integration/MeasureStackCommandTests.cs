using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class MeasureStackCommandTests
{
    [Fact]
    public void TheStageBuildsBothSidesInJitAndNativeAotAndHandsThemToTheComparison()
    {
        var root = Root();
        var folder = Path.Join(root, "out");
        var docker = new FakeDocker();
        var built = new List<ProcessCall>();
        var compare = new Compare();

        var code = Run(
            root,
            call => call.File == "dotnet" ? Built(built, call) : docker.Run(call),
            compare,
            "10.0.x",
            folder);

        Assert.Equal(7, code);
        Assert.Equal(
            [
                Path.Join(folder, "jit", "off", "bin", "Stack.dll"),
                Path.Join(folder, "jit", "on", "bin", "Stack.dll"),
                Path.Join(folder, "aot", "off", "Stack"),
                Path.Join(folder, "aot", "on", "Stack"),
            ],
            compare.Asked[1..]);
        Assert.All(compare.Asked[1..], binary => Assert.True(File.Exists(binary), binary));
        Assert.EndsWith(", 10.0.x", compare.Asked[0], StringComparison.Ordinal);
        Assert.Equal(2, built.Count);
        Assert.Contains("-p:LinqLiteEnabled=false", built[0].Arguments);
        Assert.Contains("-p:LinqLiteEnabled=true", built[1].Arguments);
        Assert.Contains(docker.Calls, call => call.Arguments.Contains("PROJECT=samples/Stack"));
    }

    [Theory]
    [InlineData("10.0.x")]
    [InlineData("10.0.x", "relative")]
    [InlineData("10.0.x", "/out", "more")]
    public void AWrongArgumentIsAUsageErrorBeforeAnyBuild(params string[] args)
    {
        var usage = Assert.Throws<ToolUsage>(() => Run(
            "root", _ => throw new InvalidOperationException("built"), new Compare(), args));

        Assert.StartsWith("usage: measure-stack ", usage.Message, StringComparison.Ordinal);
    }

    private static int Run(
        string root, Func<ProcessCall, ProcessResult> run, ICommand compare, params string[] args)
    {
        using var output = new StringWriter { NewLine = "\n" };
        return new MeasureStackCommand(run, new ToolContext(output, _ => null), TextWriter.Null, compare)
            .Execute(args, root);
    }

    private static ProcessResult Built(List<ProcessCall> asked, ProcessCall call)
    {
        asked.Add(call);
        var target = call.Arguments[call.Arguments.ToList().IndexOf("-o") + 1];
        DemoReportFixture.Write(target, "Stack.dll", "");
        return new ProcessResult(0, "", "");
    }

    private static string Root()
    {
        var root = FakeDocker.Root();
        DemoReportFixture.Write(
            root,
            "src/Package/Package.csproj",
            "<VersionPrefix>1.2.3</VersionPrefix>\n<VersionSuffix></VersionSuffix>");
        return root;
    }

    private sealed class Compare : ICommand
    {
        public string[] Asked { get; private set; } = [];

        public string Name => "stack-compare";

        public int Run(string[] args)
        {
            Asked = args;
            return 7;
        }
    }
}
