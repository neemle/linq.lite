using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GeneratorSourceHygieneTests
{
    private static IEnumerable<string> GeneratorFiles() =>
        Directory.EnumerateFiles(Path.Join(RepoRoot.Find(), "src", "Generator"), "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)
                && !path.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar));

    [Theory]
    [InlineData("Cs.Raw")]
    [InlineData("net10")]
    [InlineData("net11")]
    public void GeneratorSourcesNeverMention(string forbidden)
    {
        Assert.DoesNotContain(GeneratorFiles(), path => File.ReadAllText(path).Contains(forbidden,
            StringComparison.Ordinal));
    }

    // LINQ-575 contains a failure at these places only: one chain is left out instead of the whole compilation.
    [Fact]
    public void GeneratorSourcesCatchOnlyWhereAFailureIsContained()
    {
        const string Contained = ": catch (Exception error) when (error is not OperationCanceledException)";
        var caught = GeneratorFiles()
            .SelectMany(path => File.ReadAllLines(path)
                .Where(line => line.Contains("catch", StringComparison.Ordinal))
                .Select(line => Path.GetFileName(path) + ": " + line.Trim()))
            .Order(StringComparer.Ordinal);

        Assert.Equal(
            [
                "ChainClassifier.cs" + Contained, "ChainFinder.cs" + Contained, "DocumentRenderer.cs" + Contained,
                "PlanSources.cs" + Contained,
            ],
            caught);
    }

    [Fact]
    public void GeneratorSourcesCarryNoCommentsBeyondOneHeaderLine()
    {
        foreach (var path in GeneratorFiles())
        {
            var comments = File.ReadAllLines(path)
                .Where(line => line.TrimStart().StartsWith("//", StringComparison.Ordinal)).ToList();

            Assert.True(comments.Count <= 1, path);
        }
    }

    [Fact]
    public void RoslynIsReferencedOnlyByTheGeneratorProject()
    {
        var emit = File.ReadAllText(Path.Join(RepoRoot.Find(), "src", "Emit", "Emit.csproj"));

        Assert.DoesNotContain("CodeAnalysis", emit, StringComparison.Ordinal);
    }
}
