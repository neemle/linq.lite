using Microsoft.CodeAnalysis;
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

// Two referenced assemblies declare Shared.Row, so no code of the consumer can write that name.
public sealed class AmbiguousNameTests
{
    private const string Consumer = """
        using System;
        using System.Linq;

        var rows = Shared.MakerOfRows.Rows();
        Console.WriteLine(rows.Where(x => x.V > 1).Count());
        Console.WriteLine(rows.Where(x => x.V > 1).ToList().Count);
        Console.WriteLine(rows.Where(x => x.V > 0).Aggregate((left, right) => left.V > right.V ? left : right).V);
        Console.WriteLine(new[] { 1, 2 }.Select(i => Shared.MakerOfRows.One(i)).Where(x => x.V > 1).ToArray().Length);
        """;

    private static readonly MetadataReference[] Libraries = TwoRows();

    [Fact]
    public void AnElementTypeWhoseFullNameIsAmbiguousBuildsWithTheGeneratorOnAsItDoesOff()
    {
        Assert.Empty(Harness.Build(Consumer, generatorsOn: false, Libraries));
        Assert.Empty(Harness.Build(Consumer, generatorsOn: true, Libraries));
    }

    [Fact]
    public void EveryChainOverAnAmbiguouslyNamedTypeIsIntercepted()
    {
        var reported = Harness.Reported(Consumer, Libraries);

        var chains = reported.Where(one => one.Id != ReportDescriptors.SummaryId).ToList();
        Assert.Equal(4, chains.Count);
        Assert.All(chains, one => Assert.Equal(ReportDescriptors.InterceptedId, one.Id));
    }

    private static MetadataReference[] TwoRows()
    {
        var first = Harness.Library(
            """
            namespace Shared
            {
                public sealed class Row
                {
                    public int V;
                }

                public static class MakerOfRows
                {
                    public static Row[] Rows() => new[] { One(1), One(2), One(3) };

                    public static Row One(int value) => new Row { V = value };
                }
            }
            """,
            "FirstRows");
        var second = Harness.Library("namespace Shared { public sealed class Row { } }", "SecondRows");
        return [first, second];
    }
}
