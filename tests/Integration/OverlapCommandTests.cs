using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OverlapCommandTests
{
    private const string Printed = "overlap|none|2|warm|20.5|10.0\noverlap|none|4|compacted|20.0|30.0\n";

    [Fact]
    public void ThreeVariantsAreBuiltAndReadStaticsCellsAndNativeAot()
    {
        var root = Root();
        var docker = new FakeDocker { Output = Printed };
        var asked = new List<ProcessCall>();

        var runs = new OverlapCommand(call => Answer(docker, asked, call), Context())
            .Execute(["10.0.x", "label", Path.Join(root, "work")], root);

        Assert.Equal(["JIT, statics", "JIT, cells", "NativeAOT, cells"], runs.Select(run => run.Name));
        Assert.All(runs, run => Assert.Equal(2, run.Rows.Count));
        Assert.Contains(asked, call => call.Arguments.Contains("-p:DynamicCodeSupport=false"));
        Assert.Contains(asked, call => call.Arguments.Contains("-p:DynamicCodeSupport=true"));
        var builds = docker.Calls.Where(call => call.Arguments[0] == "build").ToList();
        Assert.All(builds, call => Assert.Contains("PROJECT=tests/Overlap", call.Arguments));
        Assert.All(builds, call => Assert.Contains("OPTIMIZATION=", call.Arguments));
    }

    [Fact]
    public void TheSummaryCountsTheRowsAboveSystemLinq()
    {
        var runs = new[] { new OverlapRun("one", OverlapRow.Parse(Printed)) };

        var text = OverlapSummary.Build("x64-10.0.x", "cpu", runs);

        Assert.Contains("| none | 2 | warm | 20.5 | 10.0 |", text, StringComparison.Ordinal);
        Assert.Contains("one: 1 of 2 rows above System.Linq.", text, StringComparison.Ordinal);
    }

    [Fact]
    public void AnOutputWithoutAFigureFails()
    {
        Assert.Throws<ToolFailure>(() => OverlapRow.Parse("started\n"));
    }

    [Theory]
    [InlineData("10.0.x", "label")]
    [InlineData("10.0.x", "label", "work")]
    public void AWrongCallIsAUsageErrorBeforeAnythingIsBuilt(params string[] args)
    {
        var command = new OverlapCommand(_ => throw new InvalidOperationException("built"), Context());

        Assert.Throws<ToolUsage>(() => command.Execute(args, Root()));
    }

    private static ProcessResult Answer(FakeDocker docker, List<ProcessCall> asked, ProcessCall call)
    {
        if (call.File != "dotnet")
        {
            return docker.Run(call);
        }

        asked.Add(call);
        if (call.Arguments[0] != "build")
        {
            return new ProcessResult(0, Printed, "");
        }

        var binaries = call.Arguments[call.Arguments.ToList().IndexOf("-o") + 1];
        Directory.CreateDirectory(binaries);
        File.WriteAllText(Path.Join(binaries, "Overlap.dll"), "");
        return new ProcessResult(0, "", "");
    }

    private static ToolContext Context() => new(TextWriter.Null, _ => null);

    private static string Root()
    {
        var root = FakeDocker.Root();
        DemoReportFixture.Write(root, "src/Package/Package.csproj", "<VersionPrefix>1.2.3</VersionPrefix>");
        return root;
    }
}
