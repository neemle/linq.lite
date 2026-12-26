using System.IO.Compression;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class CheckPackageCommandTests
{
    private const string Generator = "analyzers/dotnet/cs/Neemle.LinqLite.Generator.dll";
    private const string Emit = "analyzers/dotnet/cs/Neemle.LinqLite.Emit.dll";
    private const string Composer = "analyzers/dotnet/cs/Neemle.CSharpComposer.dll";
    private const string Task = "tasks/netstandard2.0/Neemle.LinqLite.Build.dll";
    private const string Props = "buildTransitive/Neemle.LinqLite.props";
    private const string Targets = "buildTransitive/Neemle.LinqLite.targets";

    [Fact]
    public void ThePackageLayoutPasses()
    {
        var path = Package(Generator, Emit, Composer, Task, Props, Targets);

        var (code, output, error) = Run(path);

        Assert.Equal((0, "package layout ok: " + path + Environment.NewLine, ""), (code, output, error));
    }

    [Theory]
    [InlineData("missing: generator assembly under analyzers/dotnet/cs", Emit, Composer, Task, Props, Targets)]
    [InlineData("missing: Emit assembly under analyzers/dotnet/cs", Generator, Composer, Task, Props, Targets)]
    [InlineData(
        "missing: Neemle.CSharpComposer.dll under analyzers/dotnet/cs", Generator, Emit, Task, Props, Targets)]
    [InlineData("missing: build task assembly under tasks/netstandard2.0", Generator, Emit, Composer, Props, Targets)]
    [InlineData("missing: Neemle.LinqLite.targets under buildTransitive", Generator, Emit, Composer, Task, Props)]
    [InlineData("expected one props file under buildTransitive, found 0", Generator, Emit, Composer, Task, Targets)]
    [InlineData(
        "expected one props file under buildTransitive, found 2",
        Generator, Emit, Composer, Task, Props, Targets, "buildTransitive/Other.props")]
    [InlineData("unexpected entry under lib/", Generator, Emit, Composer, Task, Props, Targets, "lib/net10.0/A.dll")]
    [InlineData("unexpected entry under ref/", Generator, Emit, Composer, Task, Props, Targets, "ref/net10.0/A.dll")]
    public void AWrongLayoutExitsOneAndNamesTheProblem(string problem, params string[] entries)
    {
        var (code, output, error) = Run(Package(entries));

        Assert.Equal((1, "", problem + Environment.NewLine), (code, output, error));
    }

    [Fact]
    public void NoFileOrMoreThanOneIsAUsageError()
    {
        var path = Package(Generator, Emit, Composer, Task, Props, Targets);

        Assert.Equal(2, Run(path + ".absent").Code);
        Assert.Equal(2, Run().Code);
        Assert.Equal(2, Run(path, path).Code);
    }

    [Fact]
    public void AFileThatIsNoArchiveFails()
    {
        var path = Path.Join(Directory.CreateTempSubdirectory("package").FullName, "a.nupkg");
        File.WriteAllText(path, "no archive");

        Assert.Throws<ToolFailure>(() => Run(path));
    }

    private static string Package(params string[] entries)
    {
        var path = Path.Join(Directory.CreateTempSubdirectory("package").FullName, "a.nupkg");
        using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
        foreach (var entry in entries)
        {
            archive.CreateEntry(entry);
        }

        return path;
    }

    private static (int Code, string Output, string Error) Run(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var code = new CheckPackageCommand(output, error).Run(args);
        return (code, output.ToString(), error.ToString());
    }
}
