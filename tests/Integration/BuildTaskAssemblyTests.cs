using System.Xml.Linq;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

// The build task a consumer loads is the package's own: no property or environment variable replaces it.
public sealed class BuildTaskAssemblyTests
{
    private const string Packaged = "tasks/netstandard2.0/Neemle.LinqLite.Build.dll";

    private const string Other = "/elsewhere/Other.dll";

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void AnOverrideNamesTheTaskOnlyWhereThePackageHoldsNone(bool packaged, bool byVariable)
    {
        var root = Directory.CreateTempSubdirectory("linqlite-task-").FullName;
        var targets = Path.Join(root, "buildTransitive", "Neemle.LinqLite.targets");
        Directory.CreateDirectory(Path.GetDirectoryName(targets)!);
        File.Copy(Source(), targets);
        var task = Path.Join(root, Packaged);
        if (packaged)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(task)!);
            File.WriteAllText(task, string.Empty);
        }

        var project = Path.Join(root, "Consumer.proj");
        File.WriteAllText(project, "<Project><Import Project=\"buildTransitive/Neemle.LinqLite.targets\" /></Project>");

        var found = Path.GetFullPath(Evaluated(project, byVariable));

        Assert.Equal(Path.GetFullPath(packaged ? task : Other), found);
    }

    [Fact]
    public void TheTaskIsLoadedFromThePathTheEvaluationAboveReads()
    {
        var used = XDocument.Load(Source()).Descendants("UsingTask").Single();

        Assert.Equal("$(_LinqLiteTaskAssembly)", (string?)used.Attribute("AssemblyFile"));
    }

    private static string Source() =>
        Path.Join(RepoRoot.Find(), "src", "Package", "buildTransitive", "Neemle.LinqLite.targets");

    private static string Evaluated(string project, bool byVariable)
    {
        string[] arguments = ["msbuild", project, "-getProperty:_LinqLiteTaskAssembly", "-nologo", "-nodeReuse:false"];
        var run = ProcessRunner.Capture(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet",
            byVariable ? arguments : [.. arguments, "-p:LinqLiteBuildAssembly=" + Other],
            byVariable ? new Dictionary<string, string> { ["LinqLiteBuildAssembly"] = Other } : null);
        Assert.True(run.ExitCode == 0, run.Output + run.Errors);
        return run.Output.Trim();
    }
}
