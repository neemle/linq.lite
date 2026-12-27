// Bytes of the first and the next call of single chains, one theory per group, each side in fresh processes.
using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ChainFirstCallAllocationTests
{
    private const long Holder = 48;

    private const long ListOfTwo = 64;

    private const string Release = "-p:Configuration=Release";

    private const string Debug = "-p:Configuration=Debug";

    private static readonly string[] CollectionRoots = ["array", "list"];

    private static readonly int[] Kept = [0, 4, 8, 16, 100];

    [Theory]
    [InlineData(Release)]
    [InlineData(Debug)]
    public void AListSubclassOperandAtALaterConcatLinkAllocatesAsSystemLinqAfterTheFirstCall(string configuration)
    {
        var chains = new List<ChainRow>();
        foreach (var root in CollectionRoots)
        {
            chains.Add(new(root + " Concat+Concat(own) Count", "struct", root, 8, 4,
                "Concat(more)", "Concat(own)", "Count()"));
            chains.Add(new(root + " Concat+Concat(own) Sum", "int", root, 8, 4,
                "Concat(more)", "Concat(own)", "Sum()"));
            chains.Add(new(root + " Concat+Concat(own) ToList", "struct", root, 8, 4,
                "Concat(more)", "Concat(own)", "ToList()"));
            chains.Add(new(root + " Concat+Concat+Concat(own) Count", "class", root, 8, 4,
                "Concat(more)", "Concat(more)", "Concat(own)", "Count()"));
        }

        Check(chains, configuration, WithinAHolder, AsLinq);
    }

    [Theory]
    [InlineData(Release)]
    [InlineData(Debug)]
    public void AnEmptyArrayOperandAtTheFirstConcatLinkBehindALambdaAllocatesFewerBytesThanSystemLinq(
        string configuration)
    {
        Check(EmptyOperand(string.Empty), configuration, Fewer, Fewer);
    }

    [Theory]
    [InlineData(Release)]
    [InlineData(Debug)]
    public void AnEmptyArrayOperandAtALaterConcatLinkBehindALambdaAllocatesAsSystemLinqAfterTheFirstCall(
        string configuration)
    {
        List<ChainRow> chains = [.. EmptyOperand("Concat(more)"), .. EmptyOperand("Concat(more)", 0)];

        Check(chains, configuration, WithinAHolder, AsLinq);
    }

    [Theory]
    [InlineData(Release)]
    [InlineData(Debug)]
    public void AHundredElementWindowUnderAWrapperAllocatesFewerBytesThanSystemLinq(string configuration)
    {
        var chains = new List<ChainRow>();
        foreach (var root in CollectionRoots)
        {
            foreach (var terminal in new[] { "ToArray()", "ToList()" })
            {
                chains.Add(new(root + " Skip+Append " + terminal, "struct", root, 101, 0,
                    "Skip(1)", "Append(item)", terminal));
                chains.Add(new(root + " Skip+Concat " + terminal, "class", root, 101, 4,
                    "Skip(1)", "Concat(more)", terminal));
                chains.Add(new(root + " Skip+Take+Append " + terminal, "int", root, 200, 0,
                    "Skip(10)", "Take(100)", "Append(item)", terminal));
                chains.Add(new(root + " Skip+Concat+Concat " + terminal, "struct", root, 101, 4,
                    "Skip(1)", "Concat(more)", "Concat(more)", terminal));
            }
        }

        Check(chains, configuration, Fewer, Fewer);
    }

    [Theory]
    [InlineData(Release)]
    [InlineData(Debug)]
    public void ABufferedResultOverAWrapperAllocatesFewerBytesThanSystemLinq(string configuration)
    {
        const string Keep = "Where(static x => true)";
        var chains = new List<ChainRow>();
        foreach (var kept in Kept)
        {
            var label = " kept " + kept.ToString(CultureInfo.InvariantCulture);
            chains.Add(new("Where+Append+Append ToArray" + label, "struct", "array", kept, 0,
                Keep, "Append(item)", "Append(item)", "ToArray()"));
            chains.Add(new("Where+Append ToList" + label, "struct", "array", kept, 0,
                Keep, "Append(item)", "ToList()"));
            if (kept > 0)
            {
                chains.Add(new("Where+Concat ToList" + label, "struct", "array", kept, 2,
                    Keep, "Concat(more)", "ToList()"));
            }

            chains.Add(new("Select+Concat+Concat ToList" + label, "struct", "array", kept, 2,
                "Select(static x => x)", "Concat(more)", "Concat(more)", "ToList()"));
        }

        const string None = "Where(static x => false)";
        chains.Add(new("Where+Append+Append ToArray kept 0 of 4", "struct", "array", 4, 0,
            None, "Append(item)", "Append(item)", "ToArray()"));
        chains.Add(new("Where+Append ToList kept 0 of 4", "struct", "array", 4, 0, None, "Append(item)", "ToList()"));
        chains.Add(new("Where+Concat ToList kept 0 of 4", "struct", "array", 4, 2, None, "Concat(more)", "ToList()"));

        Check(chains, configuration, Fewer, Fewer);
    }

    // System.Linq answers a Where over an empty array with the empty array and a Concat of that with its operand: the
    // one allocation of either side is the list of the two operand items (32 bytes and its array of 32), and before
    // it, once, the delegate the compiler caches for the static lambda. Nothing is left to save, on any call.
    [Theory]
    [InlineData(Release)]
    [InlineData(Debug)]
    public void AListOfAnOperandBehindAFilterOverAnEmptyArrayIsTheOnlyAllocationOfEitherSide(string configuration)
    {
        Check(
            [
                new("Where+Concat ToList kept 0", "struct", "array", 0, 2,
                    "Where(static x => true)", "Concat(more)", "ToList()"),
            ],
            configuration,
            AsLinq,
            ResultOfTwoOnly);
    }

    [Theory]
    [InlineData(Release)]
    [InlineData(Debug)]
    public void AProjectedRangeOrRepeatUnderAWrapperAllocatesFewerBytesThanSystemLinq(string configuration)
    {
        var chains = new List<ChainRow>();
        foreach (var root in new[] { "range", "repeat" })
        {
            foreach (var element in new[] { "int", "struct" })
            {
                chains.Add(new(root + " Select+Append ToList " + element, element, root, 1000, 0,
                    "Select(convert)", "Append(item)", "ToList()"));
                chains.Add(new(root + " Select+Prepend ToList " + element, element, root, 1000, 0,
                    "Select(convert)", "Prepend(item)", "ToList()"));
            }
        }

        Check(chains, configuration, Fewer, Fewer);
    }

    [Theory]
    [InlineData(Release)]
    [InlineData(Debug)]
    public void ToDictionaryBehindAWrapperOverACountedCollectionAllocatesFewerBytesThanSystemLinq(
        string configuration)
    {
        var chains = new List<ChainRow>();
        foreach (var root in new[] { "ilist", "icollection", "watched" })
        {
            foreach (var link in new[] { "Append(item)", "Prepend(item)", "Concat(more)" })
            {
                chains.Add(new(root + " " + link + " ToDictionary", "struct", root, 8, 4,
                    link, "ToDictionary(static x => x)"));
            }
        }

        Check(chains, configuration, Fewer, Fewer);
    }

    private static bool Fewer(long generated, long linq) => linq == 0 ? generated == 0 : generated < linq;

    private static bool WithinAHolder(long generated, long linq) => generated <= linq + Holder;

    private static bool AsLinq(long generated, long linq) => generated == linq;

    private static bool ResultOfTwoOnly(long generated, long linq) => generated == linq && linq == ListOfTwo;

    private static List<ChainRow> EmptyOperand(string before, int length = 8)
    {
        var chains = new List<ChainRow>();
        foreach (var root in CollectionRoots)
        {
            foreach (var lambda in new[] { "Where(static x => true)", "Select(static x => x)" })
            {
                foreach (var terminal in new[] { "Count()", "ToList()" })
                {
                    string[] links = before.Length == 0
                        ? [lambda, "Concat(empty)", terminal]
                        : [lambda, before, "Concat(empty)", terminal];
                    var name = root + " of " + length.ToString(CultureInfo.InvariantCulture) + " "
                        + string.Join('+', links);
                    chains.Add(new(name, "struct", root, length, 4, links));
                }
            }
        }

        return chains;
    }

    private static void Check(
        IReadOnlyList<ChainRow> chains,
        string configuration,
        Func<long, long, bool> first,
        Func<long, long, bool> next)
    {
        var (names, sites, source) = ChainFirstCallPrograms.Source(chains);

        var result = AllocationConsumer.Run(source, configuration, "-p:TieredCompilation=false");

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.Equal(sites, result.GeneratedFiles.Sum(text => text.Split("[InterceptsLocation(").Length - 1));
        var lines = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToArray();
        Assert.DoesNotContain(lines, parts => parts[0] == "FAILED");
        Assert.Equal(names.Count * SegmentedRowProcesses.FreshProcesses, lines.Length);
        var least = lines.GroupBy(parts => parts[0] + "|" + parts[1]).ToDictionary(row => row.Key, Least);
        var report = new List<string>();
        var over = new List<string>();
        foreach (var chain in chains)
        {
            var generated = least[chain.Name + ChainFirstCallPrograms.GeneratedFirst];
            var linq = least[chain.Name + ChainFirstCallPrograms.LinqFirst];
            var line = chain.Name + ": first " + generated[0] + "/" + linq[1] + ", next " + generated[2] + "/"
                + generated[3] + ", next with System.Linq first " + linq[2] + "/" + linq[3];
            report.Add(line);
            if (!first(generated[0], linq[1]) || !next(generated[2], generated[3]) || !next(linq[2], linq[3]))
            {
                over.Add(line);
            }
        }

        TestContext.Current.TestOutputHelper?.WriteLine(string.Join(Environment.NewLine, report));
        Assert.True(over.Count == 0, over.Count + " over (generated/System.Linq): "
            + string.Join(Environment.NewLine, over));
    }

    private static long[] Least(IEnumerable<string[]> runs) => runs
        .Select(parts => parts.Skip(2).Select(text => long.Parse(text, CultureInfo.InvariantCulture)).ToArray())
        .Aggregate((least, run) => [.. least.Zip(run, Math.Min)]);
}
