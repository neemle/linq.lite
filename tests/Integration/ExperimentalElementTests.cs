using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ExperimentalElementTests
{
    private const string Closed = """
        #pragma warning disable EXP001
        using System;
        using System.Collections.Generic;
        using System.Diagnostics.CodeAnalysis;
        using System.Linq;

        Console.WriteLine(new[] { new Trial() }.Where(x => true).Count());
        Console.WriteLine(new[] { new Trial[1] }.Where(x => true).First().Length);
        Console.WriteLine(new List<List<Trial>> { new() }.Where(x => true).Single().Count);
        Console.WriteLine(new[] { new Outer.Inner() }.Where(x => true).Last());
        Console.WriteLine(new List<Pair<int>> { new() }.Where(x => true).Select(x => x).SingleOrDefault());
        Console.WriteLine(new[] { 1 }.Select(x => new Trial()).Where(x => true).Any());

        [Experimental("EXP001")]
        class Trial
        {
        }

        [Experimental("EXP001")]
        class Outer
        {
            public class Inner
            {
            }
        }

        [Experimental("EXP001")]
        class Pair<T>
        {
        }
        """;

    private const string Generic = """
        #pragma warning disable EXP001
        using System;
        using System.Diagnostics.CodeAnalysis;
        using System.Linq;

        Run.Chains(new[] { 1, 2 });

        static class Run
        {
            public static void Chains<T>(T[] values)
            {
                Console.WriteLine(values.Select(x => new Trial()).Where(x => true).Count());
                Console.WriteLine(values.Select(x => new Trial()).Where(x => true).First());
                Console.WriteLine(new[] { new Pair<T>() }.Where(x => true).Single());
            }
        }

        [Experimental("EXP001")]
        class Trial
        {
        }

        [Experimental("EXP001")]
        class Pair<T>
        {
        }
        """;

    [Fact]
    public void AClosedChainOverAnExperimentalTypeWritesNoTypeAndIsIntercepted()
    {
        var result = Parity.Intercepted(Closed);

        Assert.Null(result.Failure);
        var entries = ReportReader.Chains(Harness.Report(Closed).Report).ToList();
        Assert.Equal(6, entries.Count);
        Assert.All(
            entries,
            entry => Assert.Equal((ReportDescriptors.InterceptedId, string.Empty), (entry.Id, entry.Reason)));
    }

    [Fact]
    public void AGenericSiteOverAnExperimentalTypeStaysIntercepted()
    {
        var result = Parity.Intercepted(Generic);

        Assert.Null(result.Failure);
        Assert.Equal(8, Parity.InterceptorCount(result));
    }
}
