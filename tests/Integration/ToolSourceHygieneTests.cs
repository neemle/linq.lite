using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ToolSourceHygieneTests
{
    [Fact]
    public void ToolSourcesCarryNoCommentsBeyondOneHeaderLine()
    {
        var folder = Path.Join(RepoRoot.Find(), "tools", "Neemle.LinqLite.Tools");
        var files = Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)
                && !path.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar))
            .ToList();

        Assert.NotEmpty(files);
        Assert.All(files, path => Assert.True(
            File.ReadAllLines(path).Count(line => line.TrimStart().StartsWith("//", StringComparison.Ordinal)) <= 1,
            path));
    }
}
