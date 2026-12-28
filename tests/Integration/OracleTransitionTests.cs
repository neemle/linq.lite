using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

[SharedFixture(nameof(OracleRecords))]
[Collection(nameof(WholeCorpusCollection))]
public sealed class OracleTransitionTests
{
    private static IEnumerable<(string Id, string Method)> Methods(IEnumerable<string> source) =>
        OracleText.Split(source, "private static string C").Skip(1)
            .Where(part => part.Contains("Trace.Record(\"", StringComparison.Ordinal))
            .Select(part => (part.Split("Trace.Record(\"")[1].Split('"')[0], part));

    [Theory]
    [InlineData("Array")]
    [InlineData("List")]
    public void TheSelectAfterSelectRecordAtLengthFiveShowsTheComposedValues(string root)
    {
        var record = OracleRecords.Off[root + "Select.Select.n5"];

        Assert.Equal(
            root
                + "Select.Select.n5\t[5,-5,13,-1,9]\tSelect0(3) Select1(6) Select0(-2) Select1(-4) Select0(7) "
                + "Select1(14) Select0(0) Select1(0) Select0(5) Select1(10)",
            record);
    }

    [Fact]
    public void NoTransitionChainEndsInCount()
    {
        var operators = Enum.GetNames<OperatorKind>().ToHashSet(StringComparer.Ordinal);
        var transitions = Methods(DefaultOracle.Program.Source)
            .Where(chain => operators.Contains(chain.Id.Split('.')[1])).ToList();

        Assert.NotEmpty(transitions);
        Assert.All(transitions, chain => Assert.DoesNotContain(".Count()", chain.Method, StringComparison.Ordinal));
        Assert.All(transitions, chain => Assert.Contains(".ToList()", chain.Method, StringComparison.Ordinal));
    }
}
