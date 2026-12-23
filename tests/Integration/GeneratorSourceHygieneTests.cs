using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GeneratorSourceHygieneTests
{
    private static IEnumerable<string> GeneratorFiles() =>
        Directory.EnumerateFiles(Path.Combine(RepoRoot.Find(), "src", "Generator"), "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)
                && !path.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar));

    [Theory]
    [InlineData("Cs.Raw")]
    [InlineData("catch")]
    [InlineData("net10")]
    [InlineData("net11")]
    public void GeneratorSourcesNeverMention(string forbidden)
    {
        Assert.DoesNotContain(GeneratorFiles(), path => File.ReadAllText(path).Contains(forbidden,
            StringComparison.Ordinal));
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
        var emit = File.ReadAllText(Path.Combine(RepoRoot.Find(), "src", "Emit", "Emit.csproj"));

        Assert.DoesNotContain("CodeAnalysis", emit, StringComparison.Ordinal);
    }
}
