using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class EmitSourceHygieneTests
{
    private static IEnumerable<string> EmitFiles() =>
        Directory.EnumerateFiles(Path.Combine(RepoRoot.Find(), "src", "Emit"), "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)
                && !path.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar));

    [Theory]
    [InlineData("Cs.Raw")]
    [InlineData("Microsoft.CodeAnalysis")]
    public void EmitSourcesNeverMention(string forbidden)
    {
        Assert.DoesNotContain(EmitFiles(), path => File.ReadAllText(path).Contains(forbidden,
            StringComparison.Ordinal));
    }

    [Fact]
    public void NodesWithoutACsFactoryAreBuiltOnlyInNodeFactory()
    {
        var offenders = EmitFiles()
            .Where(path => Path.GetFileName(path) != "NodeFactory.cs")
            .Where(path => File.ReadAllText(path).Contains("ExpressionKind", StringComparison.Ordinal));

        Assert.Empty(offenders);
    }

    [Fact]
    public void EmitSourcesCarryNoCommentsBeyondOneHeaderLine()
    {
        foreach (var path in EmitFiles())
        {
            var comments = File.ReadAllLines(path)
                .Where(line => line.TrimStart().StartsWith("//", StringComparison.Ordinal)).ToList();

            Assert.True(comments.Count <= 1, path);
        }
    }
}
