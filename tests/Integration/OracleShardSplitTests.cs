using System.Globalization;
using LinqLite.Oracle;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

[Collection(nameof(WholeCorpusCollection))]
public sealed class OracleShardSplitTests
{
    private static readonly IReadOnlyDictionary<string, string> GeneratorOff =
        new Dictionary<string, string> { ["LinqLiteEnabled"] = "false" };

    // Walked for the case that asks and dropped with it: held by the class they stay for the whole process.
    private IReadOnlyList<ChainSpec>? chains;

    private IReadOnlySet<string>? ids;

    private IReadOnlyList<ChainSpec> Chains => chains ??= OracleSet.Default.Chains();

    private IReadOnlySet<string> Ids => ids ??= Chains.Select(chain => chain.Id).ToHashSet();

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(7)]
    public void TheShardsAreDisjointAndTogetherHoldEveryChainAndEveryShapeStaysWhole(int count)
    {
        var shards = Programs(count)
            .Select(program => OracleGeneratorRun.Ids(program.Source, Ids))
            .ToList();

        var written = shards.SelectMany(ids => ids).ToList();
        Assert.Equal(written.Count, written.Distinct().Count());
        Assert.True(Ids.SetEquals(written), "every chain of the whole program is in a shard");
        var shardOf = shards.SelectMany((ids, shard) => ids.Select(id => (id, shard))).ToDictionary();
        var split = Chains.GroupBy(chain => chain.Shape.Key)
            .Where(shape => shape.Select(chain => shardOf[chain.Id]).Distinct().Count() != 1);
        Assert.Empty(split);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(5)]
    public void TheCountsAndTheRefusalsOfTheShardsAddUpToTheWholeProgram(int count)
    {
        var whole = OracleProgram.Build();

        var shards = Programs(count);

        Assert.Equal(whole.Chains, shards.Sum(program => program.Chains));
        Assert.Equal(whole.Interceptors, shards.Sum(program => program.Interceptors));
        Assert.Equal(whole.Intercepted, shards.Sum(program => program.Intercepted));
        Assert.Equal(whole.Refused, shards.Sum(program => program.Refused));
        Assert.Equal(whole.Records, shards.Sum(program => program.Records));
        Assert.Equal(Refusals(whole.Refusals), Refusals(shards.SelectMany(program => program.Refusals)));
        Assert.All(shards, program => Assert.Equal(whole.Modes, program.Modes));
    }

    [Fact]
    public void OneShardOfOneIsTheProgramAndTheOutputOfARunWithoutAShardArgument()
    {
        var plain = OracleGeneratorRun.With();

        var one = OracleGeneratorRun.Shard(0, 1);

        Assert.Equal((0, 0), (plain.Code, one.Code));
        Assert.Equal(plain.Source, one.Source);
        Assert.DoesNotContain("shard: ", plain.Printed, StringComparison.Ordinal);
        var marker = "shard: 0/1" + Environment.NewLine;
        Assert.Equal(plain.Printed, one.Printed.Replace(marker, string.Empty, StringComparison.Ordinal));
    }

    [Fact]
    public void TheRecordIdFileNamesEveryRecordOfItsProgramOnceAndTheShardsSplitTheWholeFile()
    {
        var whole = Named(OracleGeneratorRun.With());
        var shards = Enumerable.Range(0, 2).Select(index => OracleGeneratorRun.Shard(index, 2)).ToList();

        Assert.Equal(whole.Length, whole.Distinct().Count());
        Assert.True(Ids.SetEquals(whole), "the file of the whole program names every chain");
        Assert.All(shards, shard => Assert.True(
            OracleGeneratorRun.Ids(shard.Source, Ids).ToHashSet().SetEquals(Named(shard)),
            "the file of a shard names the records of its program"));
        var split = shards.SelectMany(Named).Order(StringComparer.Ordinal);
        Assert.Equal(whole.Order(StringComparer.Ordinal), split);
    }

    private static string[] Named(OracleGeneratorRun run) => [.. OracleGeneratorRun.Lines(run.Recorded)];

    [Theory]
    [InlineData("--shard")]
    [InlineData("--ids")]
    [InlineData("--shard 3/3")]
    [InlineData("--shard 0/0")]
    [InlineData("--shard 1")]
    [InlineData("--shard 0/2 --shard 1/2")]
    [InlineData("--shrad 0/2")]
    [InlineData("--shards")]
    public void AnArgumentListThatNamesNoShardWritesNoProgram(string options)
    {
        var run = OracleGeneratorRun.With(options.Split(' '));

        Assert.Equal(1, run.Code);
        Assert.StartsWith("arguments: ", run.Printed, StringComparison.Ordinal);
        Assert.Empty(run.Source);
    }

    [Fact]
    public void TheProgramOfOneShardBuildsAndPrintsOneRecordForEachOfItsChains()
    {
        var program = OracleProgram.Build(OracleSet.Default, new ShardSpec(1, 8));
        var cut = OracleProgram.Cut(OracleSet.Default, 48);

        // The shard is compiled as the six 48th parts that make it up: one compilation of it outgrows a runner.
        var ids = Enumerable.Range(0, 6).SelectMany(part => Printed(cut.ElementAt(1 + (8 * part)))).ToList();

        Assert.Equal(program.Records, ids.Distinct().Count());
        Assert.Equal(program.Records, ids.Count);
        Assert.Equal(program.Ids.Order(StringComparer.Ordinal), ids.Order(StringComparer.Ordinal));
        Assert.True(Ids.IsSupersetOf(ids), "every record names a chain of the whole program");
    }

    private static List<string> Printed(OracleProgram part)
    {
        var result = Harness.Run(string.Concat(part.Source), GeneratorOff);

        Assert.Empty(result.Diagnostics);
        Assert.Null(result.Failure);
        var records = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(part.Records, records.Length);
        return [.. records.Select(record => record.Split('\t')[0])];
    }

    private static List<OracleProgram> Programs(int count) => Enumerable.Range(0, count)
        .Select(index => OracleProgram.Build(OracleSet.Default, new ShardSpec(index, count)))
        .ToList();

    private static Dictionary<string, int> Refusals(IEnumerable<string> lines) => lines
        .Select(line => (Key: line[..line.LastIndexOf(' ')], Count: line[(line.LastIndexOf(' ') + 1)..]))
        .GroupBy(line => line.Key)
        .ToDictionary(g => g.Key, g => g.Sum(line => int.Parse(line.Count, CultureInfo.InvariantCulture)));
}
