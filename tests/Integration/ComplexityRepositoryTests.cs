using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ComplexityRepositoryTests
{
    [Fact]
    public void EveryListedSourceOfTheRepositoryIsReadFunctionByFunction()
    {
        var root = RepoRoot.Find();

        var sources = SourceFiles.List(root, "src", "tests", "samples", "tools")
            .Where(path => path.EndsWith(".cs", StringComparison.Ordinal))
            .ToList();

        Assert.NotEmpty(sources);
        foreach (var path in sources)
        {
            foreach (var function in FunctionReader.Read(SyntaxSources.Read(root, path)))
            {
                Assert.NotEmpty(function.Name);
                Assert.All(function.Points, p => Assert.InRange(p.Line, function.FirstLine, function.LastLine));
            }
        }
    }

    [Theory]
    [InlineData(9, 0, "complexity: ok")]
    [InlineData(10, 1, "src/A.cs(1-1): C.M: complexity 11 (limit 10): && at 1")]
    public void TheCommandFailsAboveTheLimitAndNotAtIt(int decisions, int exit, string expected)
    {
        var condition = string.Join(" && ", Enumerable.Repeat("a", decisions + 1));

        var (code, output) = Run("class C { bool M(bool a) => " + condition + "; }");

        Assert.Equal(exit, code);
        Assert.StartsWith(expected, output, StringComparison.Ordinal);
    }

    [Fact]
    public void TheCommandExitsTwoOnASourceItCannotReadAndOutsideARepository()
    {
        var (code, output) = Run("class C {");
        var outside = Directory.CreateTempSubdirectory("complexity").FullName;

        Assert.Equal(2, code);
        Assert.Contains("src/A.cs: does not parse", output, StringComparison.Ordinal);
        Assert.Equal(2, ComplexityCommand.Execute(outside, TextWriter.Null));
    }

    [Fact]
    public void ARootThatHoldsNoSourceFails()
    {
        using var output = new StringWriter();
        var root = Path.Join(RepoRoot.Find(), "src");

        Assert.Equal(2, ComplexityCommand.Execute(root, output));
        Assert.Contains("nothing to read under " + root, output.ToString(), StringComparison.Ordinal);
    }

    private static (int Code, string Output) Run(string source)
    {
        var root = Directory.CreateTempSubdirectory("complexity").FullName;
        Assert.Equal(0, ProcessRunner.Capture("git", ["-C", root, "init", "-q"]).ExitCode);
        Directory.CreateDirectory(Path.Join(root, "src"));
        File.WriteAllText(Path.Join(root, "src", "A.cs"), source);
        using var output = new StringWriter();
        var code = ComplexityCommand.Execute(root, output);
        Directory.Delete(root, true);
        return (code, output.ToString());
    }
}
