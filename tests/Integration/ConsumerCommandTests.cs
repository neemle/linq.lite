using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ConsumerCommandTests
{
    private const string Package = "Neemle.LinqLite.1.2.3-preview.nupkg";

    [Theory]
    [InlineData("true", 2)]
    [InlineData("false", 0)]
    public void ABuildThatKeepsTheRulesPrintsTheNumberOfGeneratedSources(string enabled, int sources)
    {
        var root = Root(Package);
        var target = Path.Join(root, "out");
        ProcessCall? asked = null;

        var (code, output, _) = Run(root, call =>
        {
            asked = call;
            Built(target, sources, "Demo.dll");
            return new ProcessResult(0, "built\n", "");
        }, "samples/Demo", "Demo", "on", enabled, target, "-p:ErrorLog=report.sarif");

        Assert.Equal((0, $"on: {sources} generated sources" + Environment.NewLine), (code, output));
        Assert.Equal("dotnet", asked!.File);
        Assert.Equal(Path.Join(root, "samples/Demo"), asked.Arguments[1]);
        Assert.Contains("-p:LinqLitePackageVersion=1.2.3-preview", asked.Arguments);
        Assert.Contains("-p:ErrorLog=report.sarif", asked.Arguments);
        Assert.Contains("-p:LinqLiteEnabled=" + enabled, asked.Arguments);
        Assert.Equal(Path.Join(target, "packages"), asked.Variables!["NUGET_PACKAGES"]);
        Assert.Equal("built\n", File.ReadAllText(Path.Join(target, "build.log")));
    }

    [Theory]
    [InlineData("error AD0001: x", "true", "Demo.dll", 1, "on: generator did not load")]
    [InlineData("warning CS8032: x", "true", "Demo.dll", 1, "on: generator did not load")]
    [InlineData("", "false", "Demo.dll", 1, "on: generated sources with the generator off")]
    [InlineData("", "true", "Other.dll", 1, "on: Demo.dll missing")]
    [InlineData("", "true", "Demo.dll,a/Neemle.LinqLite.Emit.dll", 1, "on: build-time assembly in the output")]
    [InlineData("", "true", "Demo.dll,Neemle.CSharpComposer.dll", 1, "on: build-time assembly in the output")]
    [InlineData("", "true", "Demo.dll,Neemle.LinqLite.Generator.dll", 1, "on: build-time assembly in the output")]
    public void ABuildThatBreaksARuleFails(string log, string enabled, string files, int sources, string problem)
    {
        var root = Root(Package);
        var target = Path.Join(root, "out");

        var failure = Assert.Throws<ToolFailure>(() => Run(root, _ =>
        {
            Built(target, sources, files.Split(','));
            return new ProcessResult(0, log, "");
        }, "samples/Demo", "Demo", "on", enabled, target));

        Assert.Equal(problem, failure.Message);
    }

    [Fact]
    public void AFailedBuildPrintsItsLogAndFails()
    {
        var root = Root(Package);
        using var error = new StringWriter();
        var command = new ConsumerCommand(_ => new ProcessResult(1, "boom\n", ""), TextWriter.Null, error);

        Assert.Throws<ToolFailure>(
            () => command.Execute(["samples/Demo", "Demo", "off", "false", Path.Join(root, "out")], root));
        Assert.Equal("boom\n", error.ToString());
    }

    [Theory]
    [InlineData("relative", false, "the output path must be absolute", Package)]
    [InlineData("out", false, "artifacts must hold exactly one nupkg, artifacts/" + Package)]
    [InlineData("out", false, "exactly one nupkg", "Neemle.LinqLite.9.9.9.nupkg")]
    [InlineData("out", false, "exactly one nupkg", Package, "Other.1.0.0.nupkg")]
    [InlineData("out", true, "exists and is not empty", Package)]
    public void AWrongInputIsAUsageErrorBeforeAnyBuild(
        string target, bool used, string problem, params string[] packages)
    {
        var root = Root(packages);
        var path = target == "relative" ? target : Path.Join(root, target);
        if (used)
        {
            Built(path, 0, "old.dll");
        }

        var usage = Assert.Throws<ToolUsage>(() => Run(
            root, _ => throw new InvalidOperationException("built"), "samples/Demo", "Demo", "on", "true", path));

        Assert.Contains(problem, usage.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("True")]
    [InlineData("on")]
    [InlineData("")]
    public void AGeneratorSwitchOtherThanTrueOrFalseIsAUsageError(string enabled)
    {
        var root = Root(Package);

        Assert.Throws<ToolUsage>(() => Run(
            root, _ => throw new InvalidOperationException("built"),
            "samples/Demo", "Demo", "on", enabled, Path.Join(root, "out")));
    }

    [Fact]
    public void TooFewArgumentsAreAUsageError()
    {
        using var error = new StringWriter();

        Assert.Equal(2, Commands.Run(["consumer", "a"], error));
        Assert.Contains("usage: consumer", error.ToString(), StringComparison.Ordinal);
    }

    private static string Root(params string[] packages)
    {
        var root = Directory.CreateTempSubdirectory("consumer").FullName;
        Directory.CreateDirectory(Path.Join(root, "artifacts"));
        foreach (var package in packages)
        {
            File.WriteAllText(Path.Join(root, "artifacts", package), "");
        }

        Directory.CreateDirectory(Path.Join(root, "src", "Package"));
        File.WriteAllText(
            Path.Join(root, "src", "Package", "Package.csproj"),
            "<Project>\n  <VersionPrefix>1.2.3</VersionPrefix>\n  <VersionSuffix>preview</VersionSuffix>\n</Project>");
        return root;
    }

    private static void Built(string target, int sources, params string[] binaries)
    {
        foreach (var file in binaries)
        {
            var path = Path.Join(target, "bin", file);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, "");
        }

        Directory.CreateDirectory(Path.Join(target, "gen", "g"));
        for (var at = 0; at < sources; at++)
        {
            File.WriteAllText(Path.Join(target, "gen", "g", at + ".cs"), "");
        }
    }

    private static (int Code, string Output, string Error) Run(
        string root, Func<ProcessCall, ProcessResult> build, params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var code = new ConsumerCommand(build, output, error).Execute(args, root);
        return (code, output.ToString(), error.ToString());
    }
}
