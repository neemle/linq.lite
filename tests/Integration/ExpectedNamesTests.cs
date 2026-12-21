using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ExpectedNamesTests
{
    [Fact]
    public void TheNamesAreTheTextBeforeTheFirstColonOfEveryLineOfTheRealFileInItsOrder()
    {
        var lines = File.ReadAllLines(Path.Combine(RepoRoot.Find(), "samples", "Demo", "expected.txt"));

        var names = InstrManifests.RealNames();

        Assert.Equal(lines.Select(line => line[..line.IndexOf(':', StringComparison.Ordinal)]), names);
    }

    [Fact]
    public void ALineWithTheNameBeforeTheFirstColonKeepsLaterColonsOutOfTheName()
    {
        Assert.Equal(["a", "b"], ExpectedNames.FromLines(["a: 1:2", "b:"]));
    }

    [Theory]
    [InlineData("no colon here")]
    [InlineData(": starts with a colon")]
    [InlineData("")]
    public void ALineWithoutANameIsRefused(string line)
    {
        Assert.Throws<ToolFailure>(() => ExpectedNames.FromLines(["a: 1", line]));
    }

    [Fact]
    public void ARepeatedNameIsRefusedAndNamed()
    {
        var failure = Assert.Throws<ToolFailure>(() => ExpectedNames.FromLines(["a: 1", "b: 2", "a: 3"]));

        Assert.Contains("a", failure.Message, StringComparison.Ordinal);
    }
}
