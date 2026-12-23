using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ConsumerBuildTests
{
    private const string Program = """
        int[] a = [1, 2, 3, 4, 5];
        Console.WriteLine(a.Where(x => x % 2 == 1).Select(x => x * 3).Sum());
        Console.WriteLine(a.Where(x => x > 1).Where(x => x < 5).Count());
        """;

    [Fact]
    public void ConsumerThatSetsNoInterceptorsNamespaceBuildsWithZeroWarningsAndRunsInterceptedCode()
    {
        var result = ConsumerBuild.Run(Program);

        Assert.True(result.ExitCode == 0, result.BuildLog);
        Assert.Contains("0 Warning(s)", result.BuildLog, StringComparison.Ordinal);
        Assert.Equal("27" + Environment.NewLine + "3" + Environment.NewLine, result.Output);
        Assert.Equal(1, result.GeneratedFiles.Count(
            text => text.Contains("[InterceptsLocation(", StringComparison.Ordinal)
                && text.Contains("Sum2", StringComparison.Ordinal)));
        Assert.Equal(6, result.GeneratedFiles.Sum(text => text.Split("[InterceptsLocation(").Length - 1));
    }

    [Fact]
    public void ConsumerWithTheGeneratorDisabledByTheBuildPropertyGetsNoGeneratedFileAndTheSameOutput()
    {
        var result = ConsumerBuild.Run(Program, "-p:LinqLiteEnabled=false");

        Assert.True(result.ExitCode == 0, result.BuildLog);
        Assert.Equal("27" + Environment.NewLine + "3" + Environment.NewLine, result.Output);
        Assert.Empty(result.GeneratedFiles);
    }

    [Fact]
    public void ConsumerBuiltAsEmbeddedGetsNoGeneratedFileAndTheSameOutput()
    {
        var result = ConsumerBuild.Run(Program, "-p:LinqLiteEmbedded=true");

        Assert.True(result.ExitCode == 0, result.BuildLog);
        Assert.Equal("27" + Environment.NewLine + "3" + Environment.NewLine, result.Output);
        Assert.Empty(result.GeneratedFiles);
    }
}
