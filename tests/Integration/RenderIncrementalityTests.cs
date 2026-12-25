using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class RenderIncrementalityTests
{
    private const string Usings = "using System.Collections.Generic;\nusing System.Linq;\n\n";

    private const string Sum = Usings
        + "static class A { public static int Run(int[] a) => a.Where(x => x > 1).Sum(); }\n";

    private const string Count = Usings
        + "static class B { public static int Run(int[] a) => a.Where(x => x > 1).Count(); }\n";

    private const string Generic = Usings
        + "static class C { public static int Run<T>(T[] a) => a.Select(x => x).Where(x => x != null).Count(); }\n"
        + "static class D { public static List<int> Run(List<int> a) => a.Where(x => x > 1).ToList(); }\n";

    private const string Shared = Usings
        + "static class F { public static int Run(int[] a) => a.Where(x => x > 2).Sum(); }\n";

    private const string Main = "System.Console.WriteLine(A.Run(new[] { 1, 2, 3 }));\n";

    private const string Added = "static class E { public static bool Run(int[] a) => a.Any(); }\n";

    [Theory]
    [InlineData("// edit\n", "")]
    [InlineData("", Added)]
    public void OnlyTheDocumentOfTheEditedFileIsRenderedAgain(string above, string below)
    {
        var run = Harness.Rerun([Sum, Count, Generic, Main], [above + Sum + below, Count, Generic, Main]);

        var before = Texts(run.First);
        var after = Texts(run.Second);
        Assert.Equal(4, before.Count);
        Assert.Equal(3, before.Count(after.Contains));
        Assert.Equal(3, Kept(before, after));
        Assert.DoesNotContain(after, text => ReferenceEquals(text, before.Single(IsOfSum)));
    }

    [Fact]
    public void TakingAChainAwayRendersNoOtherDocumentAgain()
    {
        var run = Harness.Rerun([Sum + Added, Count, Generic, Main], [Usings, Count, Generic, Main]);

        Assert.Equal(3, Texts(run.Second).Count);
        Assert.Equal(3, Kept(Texts(run.First), Texts(run.Second)));
    }

    [Fact]
    public void EveryRunOfOneDriverGivesTheSourcesOfAColdRunInItsOrder()
    {
        IReadOnlyList<string>[] versions =
        [
            [Sum, Count, Generic, Main],
            ["// edit\n" + Sum, Count, Generic, Main],
            [Sum, Shared, Count, Generic, Main],
            [Sum, Shared + Added, Count, Generic, Main],
            [Usings, Shared, Count, "// edit\n" + Generic, Main],
            [Generic, Count, Main],
            [Main],
            [Sum, Count, Generic, Main],
        ];

        var runs = Harness.Sequence(versions);

        foreach (var (version, run) in versions.Zip(runs))
        {
            var cold = Harness.Generate(version);
            Assert.Equal(cold.Names, run.GeneratedSources.Select(source => source.HintName));
            Assert.Equal(cold.Sources, Texts(run));
        }
    }

    private static bool IsOfSum(string text) => text.Contains("Sum", StringComparison.Ordinal);

    private static int Kept(List<string> before, List<string> after) =>
        before.Count(text => after.Any(other => ReferenceEquals(text, other)));

    private static List<string> Texts(GeneratorRunResult run) =>
        [.. run.GeneratedSources.Select(source => source.SourceText.ToString())];
}
