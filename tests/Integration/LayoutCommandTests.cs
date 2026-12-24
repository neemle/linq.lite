using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class LayoutCommandTests
{
    private const string Pin = "FROM mcr.microsoft.com/dotnet/sdk:10.0.405-alpine3.24-aot@sha256:"
        + "e4be83b20d621e67254c8f1f196565b9e1a00d4a5c40f5134261c9026d7f2901 AS sdk-10.0";

    [Theory]
    [InlineData("class A { } class B { }", "class A at 1, class B at 1")]
    [InlineData("namespace N { interface I { } record R; }", "interface I at 1, record R at 1")]
    [InlineData("record struct R(int V); class C { }", "record R at 1, class C at 1")]
    [InlineData("struct S { class A { } class B { } }", "class A at 1, class B at 1")]
    public void AFileWithTwoBoundTypesIsNamedWithBoth(string source, string types)
    {
        var (code, output) = Run("src/A.cs", source);

        Assert.Equal(1, code);
        Assert.Contains("src/A.cs: 2 bound types (limit 1): " + types, output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("class A { class B { } record C; }")]
    [InlineData("struct S { } enum E { } delegate void D(); class A { }")]
    [InlineData("class A { string S = \"class B { } class C { }\"; }")]
    public void NestedAndUnboundDeclarationsAreNotCounted(string source)
    {
        Assert.Equal((0, "layout: ok" + Environment.NewLine), Run("src/A.cs", source));
    }

    [Theory]
    [InlineData("tests/A.cs", "// ")]
    [InlineData("scripts/a.sh", "# ")]
    [InlineData(".githooks/pre-commit", "# ")]
    [InlineData("docker/a.Dockerfile", "# ")]
    public void ALineOverTheLimitFailsAndOneAtTheLimitPasses(string path, string start)
    {
        var at = start + new string('\t', 120 - start.Length);

        Assert.Equal(0, Run(path, at).Code);
        var (code, output) = Run(path, at + "x");

        Assert.Equal(1, code);
        Assert.Contains(path + "(1): 121 characters (limit 120)", output, StringComparison.Ordinal);
    }

    [Fact]
    public void OnlyADigestPinnedStageLineOfADockerfileMayBeLonger()
    {
        Assert.Equal(0, Run("docker/a.Dockerfile", Pin).Code);
        Assert.Equal(1, Run("docker/a.Dockerfile", Pin.Replace("@sha256:", "-sha256-")).Code);
        Assert.Equal(1, Run("scripts/a.sh", Pin).Code);
    }

    [Fact]
    public void ASourceItCannotReadAndAFolderOutsideARepositoryExitTwo()
    {
        Assert.Equal(2, Run("src/A.cs", "#if PROBE\nclass A { }\n#endif").Code);
        Assert.Equal(2, LayoutCommand.Execute(Directory.CreateTempSubdirectory("layout").FullName, TextWriter.Null));
    }

    [Theory]
    [InlineData("src")]
    [InlineData("docs")]
    public void ARootThatHoldsNothingToReadFails(string folder)
    {
        using var output = new StringWriter();
        var root = Path.Join(RepoRoot.Find(), folder);

        Assert.Equal(2, LayoutCommand.Execute(root, output));
        Assert.Contains("nothing to read under " + root, output.ToString(), StringComparison.Ordinal);
    }

    private static (int Code, string Output) Run(string path, string content)
    {
        var root = Directory.CreateTempSubdirectory("layout").FullName;
        Assert.Equal(0, ProcessRunner.Capture("git", ["-C", root, "init", "-q"]).ExitCode);
        var file = Path.Join(root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, content);
        using var output = new StringWriter();
        var code = LayoutCommand.Execute(root, output);
        Directory.Delete(root, true);
        return (code, output.ToString());
    }
}
