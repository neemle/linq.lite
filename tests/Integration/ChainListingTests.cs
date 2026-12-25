using LinqLite.Oracle;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

// The side table that tells the allocation gate which method of the oracle program writes which chain.
public sealed class ChainListingTests
{
    private const int Parts = 24;

    private static readonly OracleProgram Program = OracleProgram.Build(OracleSet.Default, new ShardSpec(0, Parts));

    private static readonly string Source = string.Concat(Program.Source);

    [Fact]
    public void EveryChainMethodOfTheProgramIsListedOnceAndNothingElseIs()
    {
        var chains = Program.Listed.Count(chain => chain.Entry.Method.StartsWith('C'));

        Assert.Equal(Source.Split("private static string C").Length - 1, chains);
        Assert.Equal(Program.Listed.Count, Program.Listed.Select(chain => chain.Entry).Distinct().Count());
        Assert.All(Program.Listed, chain => Assert.Contains(
            " " + chain.Entry.Method + "(", ClassOf(chain), StringComparison.Ordinal));
    }

    [Fact]
    public void TheAcceptedChainsAreThoseTheReportHasToCallIntercepted()
    {
        Assert.Equal(Program.Intercepted, Program.Listed.Count(chain => chain.Accepted));
        Assert.Contains(Program.Listed, chain => !chain.Accepted);
    }

    [Fact]
    public void TheCommandWritesTheTableItNamesAndEveryLineReadsBack()
    {
        var directory = Directory.CreateTempSubdirectory("chain-listing-").FullName;
        try
        {
            var table = Path.Join(directory, "chains.txt");
            using var printed = new StringWriter();

            var code = Cli.Run(
                [Path.Join(directory, "OracleProgram.cs"), "--shard", "0/" + Parts, "--chains", table], printed);

            Assert.Equal(0, code);
            Assert.Equal(Program.Listed, File.ReadAllLines(table).Select(ListedChain.Parse));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static string ClassOf(ListedChain chain)
    {
        var name = chain.Entry.Class[(chain.Entry.Class.IndexOf('.', StringComparison.Ordinal) + 1)..];
        var start = Source.IndexOf("internal static class " + name + "\n", StringComparison.Ordinal);
        var end = Source.IndexOf("\ninternal static class ", start + 1, StringComparison.Ordinal);
        return start < 0 ? string.Empty : Source[start..(end < 0 ? Source.Length : end)];
    }
}
