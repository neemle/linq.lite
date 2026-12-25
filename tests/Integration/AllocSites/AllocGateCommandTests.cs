using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

// The command on a small real image in the place where an oracle leg leaves its own.
public sealed class AllocGateCommandTests : IDisposable
{
    private const string Program = """
        using System;
        using System.Linq;

        namespace Oracle
        {
            internal static class PlainChains
            {
                public static int C0000(int[] source) => source.Where(x => x > 1).Count();

                public static int C0001(int[] source) => source.Length;

                public static int C0002(int[] source)
                {
                    Func<int[], int> later = items => items.Where(x => x > 2).Count();
                    return later(source) + H0002(source);
                }

                public static int H0002(int[] source) => source.Length;
            }

            internal static class Program
            {
                private static int Main() => PlainChains.C0000([1]) + PlainChains.C0001([1]) + PlainChains.C0002([1]);
            }
        }
        """;

    private static readonly Lazy<byte[]> Image = new(() =>
    {
        var image = Harness.Image([Program]);
        Assert.Empty(image.Diagnostics);
        return [.. image.Bytes];
    });

    private static readonly Cell Counted = new("Count", new CellShape("Array", ChainLayout.ClosedValue));

    private readonly string work = Directory.CreateTempSubdirectory("alloc-gate-").FullName;

    [Fact]
    public void AnUndecidedAllocationIsRedAndNamedWithItsCell()
    {
        var failure = Run(ExceptionList.Of(), Listed("C0000", true));

        GateAssert.Names(failure, "undecided (");
        GateAssert.Names(failure, "newobj chain object | null test: a value from a slot is null");
        GateAssert.Names(failure, "Count over Array, ClosedValue");
        GateAssert.Names(failure, "first C0000");
    }

    [Fact]
    public void AChainWrittenInALambdaOfItsMethodIsRead()
    {
        var failure = Run(ExceptionList.Of(), Listed("C0002", true));

        GateAssert.Names(failure, "newobj chain object");
        Assert.DoesNotContain("not covered", failure, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("C0001", true, "listed as intercepted but calls no generated code: C0001")]
    [InlineData("C0000", false, "listed as refused but calls generated code: C0000")]
    [InlineData("C0009", true, "the image has no single method for C0009")]
    public void AListedChainThatTheImageContradictsIsRed(string method, bool accepted, string expected) =>
        GateAssert.Names(Run(ExceptionList.Of(), Listed(method, accepted)), expected);

    [Fact]
    public void ARefusedChainWithoutGeneratedCodeIsCleanAndTheLegFileIsWritten()
    {
        Assert.Empty(Run(ExceptionList.Of(), Listed("C0001", false)));

        var leg = Assert.Single(ManifestFiles.ReadAll<AllocationLeg>(work, OracleArtifacts.Alloc));
        Assert.Equal(1, leg.Chains);
        Assert.Empty(leg.Matches);
    }

    [Fact]
    public void TheLegFileNamesTheEntryThatMatchedAndItsCell()
    {
        var entry = new AllocationException(
            "chain object under an empty slot",
            new SiteSubject("newobj", SubjectNames.ChainObject),
            new CellSet([Counted.Terminal], [Counted.Shape]),
            new SiteFacts(false, false, Guard.Null(GuardOrigin.Slot, true)),
            "the sample stands for the case");

        Run(ExceptionList.Of(entry), Listed("C0000", true));

        var leg = Assert.Single(ManifestFiles.ReadAll<AllocationLeg>(work, OracleArtifacts.Alloc));
        Assert.Equal([new EntryMatch(entry.Name, Counted)], leg.Matches);
    }

    [Fact]
    public void AMissingImageAMissingTableAndAnEmptyTableAreRed()
    {
        GateAssert.Names(Execute(ExceptionList.Of()), "is missing");
        WriteImage();
        GateAssert.Names(Execute(ExceptionList.Of()), "is missing");
        File.WriteAllText(Path.Join(work, AllocGateCommand.ChainTable), string.Empty);
        GateAssert.Names(Execute(ExceptionList.Of()), "lists no chain");
    }

    [Theory]
    [InlineData("")]
    [InlineData("Oracle.PlainChains\tC0000\tCount\tArray\tClosedValue\taccepted")]
    [InlineData("Oracle.PlainChains\tC0000\tCount\tArray\t7\taccepted\tlabel")]
    [InlineData("Oracle.PlainChains\tC0000\tCount\tArray\tClosedValue\tmaybe\tlabel")]
    public void ALineThatNamesNoChainIsRefused(string line) =>
        Assert.Throws<ToolFailure>(() => ListedChain.Parse(line));

    [Fact]
    public void ALineReadsBackAsTheChainItWasWrittenFrom()
    {
        var chain = Listed("C0000", true);

        Assert.Equal(chain, ListedChain.Parse(chain.Line));
    }

    [Fact]
    public void AClosedEntryThatNoLegUsedIsStaleOverAllLegs()
    {
        var entry = new AllocationException(
            "never used",
            new SiteSubject("newobj", SubjectNames.ChainObject),
            new CellSet([Counted.Terminal], [Counted.Shape]),
            new SiteFacts(false, false, Guard.Value),
            "the sample stands for the case");
        ManifestFiles.Write(work, OracleArtifacts.Alloc, new AllocationLeg(1, []));
        var identity = new ArtifactIdentity(OracleArtifacts.Jit, "10.0.x", OracleArtifacts.On, "3333");
        var leg = new LoadedArtifact(work, new ArtifactManifest(identity, [], new Dictionary<string, string>()));

        var problems = AllocationLegs.Problems([leg], ExceptionList.Of(entry));

        Assert.Equal(2, problems.Count);
        Assert.All(problems, problem => GateAssert.Names(problem, "stale entry 'never used'"));
    }

    public void Dispose() => Directory.Delete(work, true);

    private static ListedChain Listed(string method, bool accepted) =>
        new(new ChainEntry("Oracle.PlainChains", method), Counted, accepted, method);

    private string Run(ExceptionList exceptions, params ListedChain[] chains)
    {
        WriteImage();
        File.WriteAllLines(Path.Join(work, AllocGateCommand.ChainTable), chains.Select(chain => chain.Line));
        return Execute(exceptions);
    }

    private void WriteImage()
    {
        var folder = Directory.CreateDirectory(Path.Join(work, OracleArtifacts.On, "bin")).FullName;
        File.WriteAllBytes(Path.Join(folder, "Run.dll"), Image.Value);
    }

    private string Execute(ExceptionList exceptions)
    {
        using var output = new StringWriter();
        try
        {
            new AllocGateCommand(exceptions, new ToolContext(output, _ => null)).Run([work]);
            return string.Empty;
        }
        catch (ToolFailure failure)
        {
            return failure.Message;
        }
    }
}
