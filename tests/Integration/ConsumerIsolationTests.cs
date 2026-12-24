using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ConsumerIsolationTests
{
    private const string Program = """
        int[] a = [1, 2, 3, 4, 5];
        Console.WriteLine(a.Where(x => x % 2 == 1).Select(x => x * 3).Sum());
        Console.WriteLine(string.Join(' ', a.Select(x => x + 1).Where(x => x > 2).ToList()));
        """;

    private const string Other = """
        List<string> b = ["a", "bb", "ccc"];
        Console.WriteLine(b.Where(x => x.Length > 1).Select(x => x.Length).Sum());
        Console.WriteLine(b.Select(x => x + "!").Where(x => x.Length > 2).Count());
        """;

    private const string CompilerOfItsOwn = "-p:UseSharedCompilation=false";

    [Fact]
    public void AConsumerBuiltAfterAnotherEqualsTheSameConsumerBuiltByACompilerOfItsOwn()
    {
        var alone = ConsumerBuild.Run(Program, CompilerOfItsOwn);

        var other = ConsumerBuild.Run(Other);
        var after = ConsumerBuild.Run(Program);
        var again = ConsumerBuild.Run(Program);

        Assert.True(other.ExitCode == 0, other.BuildLog);
        Assert.NotEmpty(alone.GeneratedFiles);
        Assert.NotEqual(Files(alone), Files(other));
        AssertSame(alone, after);
        AssertSame(alone, again);
    }

    [Fact]
    public void AConsumerWithTheGeneratorOffGetsNothingOfTheOneBuiltWithItOnBefore()
    {
        var on = ConsumerBuild.Run(Program);
        var off = ConsumerBuild.Run(Program, "-p:LinqLiteEnabled=false");

        Assert.True(on.ExitCode == 0, on.BuildLog);
        Assert.True(off.ExitCode == 0, off.BuildLog);
        Assert.NotEmpty(on.GeneratedFiles);
        Assert.Empty(off.GeneratedFiles);
        Assert.Equal(on.Output, off.Output);
    }

    private static void AssertSame(ConsumerResult expected, ConsumerResult actual)
    {
        Assert.True(expected.ExitCode == 0, expected.BuildLog);
        Assert.True(actual.ExitCode == 0, actual.BuildLog);
        Assert.Contains("0 Warning(s)", actual.BuildLog, StringComparison.Ordinal);
        Assert.Equal(expected.Output, actual.Output);
        Assert.Equal(Files(expected), Files(actual));
    }

    private static List<string> Files(ConsumerResult result) =>
        [.. result.GeneratedFiles.Order(StringComparer.Ordinal)];
}
