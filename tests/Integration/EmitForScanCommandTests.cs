using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class EmitForScanCommandTests
{
    [Fact]
    public void ThePackageIsPackedSourcesCleanedAndTheEmittedFilesCopiedIntoTheRepository()
    {
        var root = Root();
        var work = Path.Join(root, "work");
        var asked = new List<string>();
        var command = new EmitForScanCommand(
            call =>
            {
                asked.Add(call.File + " " + call.Arguments[0]);
                if (call.Arguments[0] == "build")
                {
                    DemoReportFixture.Write(work, "bin/Demo.dll", "");
                    DemoReportFixture.Write(work, "gen/g/a.cs", "emitted");
                }

                return new ProcessResult(0, "", "");
            },
            TextWriter.Null,
            TextWriter.Null);

        var code = command.Execute([work], root);

        Assert.Equal(0, code);
        Assert.Equal(["dotnet pack", "git -C", "dotnet build"], asked);
        Assert.Equal("emitted", File.ReadAllText(Path.Join(root, "emitted", "g", "a.cs")));
    }

    [Fact]
    public void AFailedPackStopsBeforeTheBuild()
    {
        var command = new EmitForScanCommand(_ => new ProcessResult(1, "", ""), TextWriter.Null, TextWriter.Null);

        var failure = Assert.Throws<ToolFailure>(() => command.Execute(["work"], Root()));

        Assert.StartsWith("dotnet pack ", failure.Message, StringComparison.Ordinal);
        Assert.Throws<ToolUsage>(() => command.Execute([], Root()));
    }

    private static string Root()
    {
        var root = Directory.CreateTempSubdirectory("emit").FullName;
        DemoReportFixture.Write(root, "artifacts/Neemle.LinqLite.1.2.3.nupkg", "");
        DemoReportFixture.Write(
            root, "src/Package/Package.csproj", "<Project><VersionPrefix>1.2.3</VersionPrefix></Project>");
        return root;
    }
}
