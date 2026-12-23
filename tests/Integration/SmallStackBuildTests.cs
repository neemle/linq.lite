using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class SmallStackBuildTests
{
    // The inputs on which the generators of main 60f3ebc ended the process on a 1 MB stack while the compiler
    // alone built the same source on it.
    private const int ChainLinks = 500;

    private const int NeighbourDepth = 600;

    [Fact]
    public void LongChainBuildsWhereTheCompilerAloneBuildsIt() => AssertBuilds(
        "Console.WriteLine(data" + Repeat(".Where(x => x > 0).Select(x => x + 1)", ChainLinks / 2) + ".Count());");

    [Fact]
    public void ShortChainBesideDeepCodeBuildsWhereTheCompilerAloneBuildsIt() => AssertBuilds(
        "var seen = data" + Repeat(".Distinct()", NeighbourDepth) + ";\n"
        + "Console.WriteLine(data.Where(x => x > 0).Count() + seen.Count());");

    private static void AssertBuilds(string statements)
    {
        var program = "using System;\nusing System.Linq;\n\nint[] data = [1, 2, 3];\n" + statements + "\n";

        var alone = SmallStackBuild.Run(program, generatorsOn: false);
        var generated = SmallStackBuild.Run(program, generatorsOn: true);

        Assert.True(alone.ExitCode == 0, alone.ExitCode + "\n" + alone.Log);
        Assert.True(generated.ExitCode == 0, generated.ExitCode + "\n" + generated.Log);
    }

    private static string Repeat(string text, int times) => new StringBuilder().Insert(0, text, times).ToString();
}
