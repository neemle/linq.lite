using LinqLite.Emit;
using LinqLite.Oracle;
using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

// The oracle's families of carried, generic, proven and walked chains, each built and run as one program.
[Collection(nameof(WholeCorpusCollection))]
public sealed class OracleSpelledTests
{
    // Only the chains the cases here ask for are held: the whole walk would stay for the life of the process.
    private static readonly IReadOnlyList<ChainSpec> Chains =
    [
        .. OracleSet.Default.Chains().Where(chain => chain.Shape.Kind is not null || chain.Family
            is ChainFamily.Carried or ChainFamily.Generic or ChainFamily.Proven or ChainFamily.Walked),
    ];

    [Theory]
    [InlineData("Carried", OptimizationLevel.Release)]
    [InlineData("Generic", OptimizationLevel.Release)]
    [InlineData("Generic", OptimizationLevel.Debug)]
    [InlineData("Proven", OptimizationLevel.Release)]
    [InlineData("Walked", OptimizationLevel.Release)]
    public void EveryShapeOfTheFamilyIsInterceptedAndGivesTheRecordsOfSystemLinq(string name, OptimizationLevel level)
    {
        var chains = Of(Enum.Parse<ChainFamily>(name));
        var program = ProgramWriter.Write(chains);

        var classic = Harness.Classic(program);
        var run = Harness.Report(program);
        var generated = level == OptimizationLevel.Debug ? run.Result : Harness.Run(program, level);

        Assert.Empty(classic.Diagnostics);
        Assert.Empty(generated.Diagnostics);
        Assert.Null(classic.Failure);
        Assert.Null(generated.Failure);
        AssertAllIntercepted(chains, run, generated);
        var expected = Lines(classic);
        var records = Lines(generated);
        Assert.Equal(chains.Count, expected.Length);
        Assert.Equal(expected.Length, records.Length);
        var differing = expected.Zip(records).Where(pair => pair.First != pair.Second)
            .Select(pair => "System.Linq " + pair.First + Environment.NewLine + "generated   " + pair.Second).ToList();
        Assert.True(differing.Count == 0, differing.Count + " records differ" + Environment.NewLine
            + string.Join(Environment.NewLine, differing.Take(20)));
    }

    [Fact]
    public void TheFamiliesHoldTheKindsAndTheCellsTheirItemsName()
    {
        var kinds = Chains.Select(chain => chain.Shape.Kind?.Name).OfType<string>().ToHashSet();

        Assert.Subset(kinds, new HashSet<string>
        {
            "Anonymous", "Written", "FileClass", "FileStruct", "PrivateClass", "PrivateStruct", "GenericOfPrivate",
            "AnonymousOfTypeParameter", "RefStruct", "OpenFold", "ClosedFold", "Cast", "As",
            "CastOfAs", "Walked", "WalkedPast",
        });
        Assert.Contains(
            "Walked.Walked.Collection.Skip.Skip.Any.n5\tfalse\tGetEnumerator MoveNext MoveNext MoveNext MoveNext "
                + "MoveNext MoveNext Dispose",
            Lines(Harness.Classic(ProgramWriter.Write([.. Of(ChainFamily.Walked).Where(chain =>
                chain.Terminal == TerminalKind.Any && chain.Entry.Name == "n5")]))));
    }

    private static IReadOnlyList<ChainSpec> Of(ChainFamily family) =>
        [.. Chains.Where(chain => chain.Family == family)];

    private static string[] Lines(HarnessResult result) =>
        result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

    private static void AssertAllIntercepted(IReadOnlyList<ChainSpec> chains, ReportRun run, HarnessResult generated)
    {
        var shapes = chains.Select(chain => chain.Shape).DistinctBy(shape => shape.Key).ToList();
        var reported = ReportReader.Chains(run.Report).ToList();
        var left = reported.Where(item => item.Id != Generator.ReportDescriptors.InterceptedId)
            .Select(item => item.Chain + " " + item.Reason).ToList();
        Assert.True(left.Count == 0, string.Join(Environment.NewLine, left));
        Assert.Equal(shapes.Count, reported.Count);
        var links = shapes.Sum(shape => shape.Sites.Sum(site => site.Interceptors));
        Assert.Equal(links, reported.Sum(item => item.Chain.Split('.').Length));
        Assert.Equal(links, Parity.InterceptorCount(generated));
    }
}
