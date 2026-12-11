using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ListChainTests
{
    public static TheoryData<string, int> Cases
    {
        get
        {
            var data = new TheoryData<string, int>();
            foreach (var name in ListChainPrograms.Names)
            {
                foreach (var length in ListChainPrograms.Lengths)
                {
                    data.Add(name, length);
                }
            }

            return data;
        }
    }

    public static TheoryData<string> Names => [.. ListChainPrograms.Names];

    [Theory]
    [MemberData(nameof(Cases))]
    public void InterceptedChainOverAListPrintsWhatSystemLinqPrints(string name, int length)
    {
        var result = Parity.Intercepted(ListChainPrograms.Source(name, length));

        Assert.Null(result.Failure);
        Assert.NotEmpty(result.Output);
        Assert.Single(result.GeneratedSources);
        Assert.Equal(ListChainPrograms.Links(name), Parity.InterceptorCount(result));
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void ReportListsTheChainOverAListAsInterceptedOnce(string name)
    {
        var run = Harness.Report(ListChainPrograms.Source(name, 5));

        var chain = Assert.Single(ReportReader.Chains(run.Report));
        Assert.Equal(ReportDescriptors.InterceptedId, chain.Id);
        Assert.Equal("Intercepted", chain.Outcome);
        Assert.Empty(chain.Reason);
        Assert.Equal(ListChainPrograms.Chain(name), chain.Chain);
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void TheGeneratedChainReadsTheListAndNeverTheArrayPath(string name)
    {
        var source = Assert.Single(Harness.Run(ListChainPrograms.Source(name, 5)).GeneratedSources);

        Assert.Contains("global::System.Collections.Generic.List<int>", source, StringComparison.Ordinal);
        Assert.DoesNotContain("int[]", source, StringComparison.Ordinal);
        Assert.Equal(name == "WhereSelectSum", !source.Contains("CollectionsMarshal.AsSpan", StringComparison.Ordinal));
    }

    [Fact]
    public void TheSameChainRunAgainOverAListThatGrewBetweenTheRunsSeesTheNewElements()
    {
        var source = ListChainPrograms.Wrap(
            "List<int> a = new() { 1, 2, 3 };",
            "for (var i = 0; i < 3; i++)\n{\n    Console.WriteLine(a.Where(x => T.P(x)).Select(x => T.F(x)).Sum());\n    a.Add(a.Count + 1);\n}");

        var result = Parity.Intercepted(source);

        Assert.Equal(3, Parity.InterceptorCount(result));
    }

    [Fact]
    public void AListReadFromInsideItsOwnLambdasIsInterceptedAndNeverModified()
    {
        var source = ListChainPrograms.Wrap(
            "List<int> a = new() { 1, 2, 3, 4, 5 };",
            "Console.WriteLine(a.Where(x => a.Where(y => T.P(y) && y > x).Select(y => y).Sum() > 3).Select(x => x * 2).Sum());");

        var result = Parity.Intercepted(source);

        Assert.Equal(6, Parity.InterceptorCount(result));
    }

    [Fact]
    public void ListOfReferenceElementsKeepsTheNullabilityOfTheCallSite()
    {
        var source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            List<string?> a = new() { "x", null, "yyy" };
            Console.WriteLine(a.Where(s => s is not null).Select(s => s!.Length).Sum());
            Console.WriteLine(a.Where(s => s is not null).Count());
            Console.WriteLine(string.Join(",", a.Select(s => s?.Length ?? -1).ToList()));
            Console.WriteLine(string.Join(",", a.Where(s => s is not null).ToList()));
            """;

        var result = Parity.Intercepted(source);

        Assert.Equal(9, Parity.InterceptorCount(result));
    }

    [Fact]
    public void ListOfStructsAndOfNestedGenericElementsIsIntercepted()
    {
        var source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            List<DateTime> days = new() { new DateTime(2020, 1, 1), new DateTime(2021, 2, 3) };
            List<List<int>> rows = new() { new() { 1 }, new() { 1, 2 }, new() };
            Console.WriteLine(days.Where(d => d.Year > 2020).Count());
            Console.WriteLine(rows.Where(r => r.Count > 0).Select(r => r.Count).Sum());
            Console.WriteLine(rows.Select(r => r.Count).ToList().Count);
            """;

        Parity.Intercepted(source);
    }

    [Fact]
    public void GenericMethodOverAListOfAConstrainedTypeParameterIsInterceptedForWhereAndCount()
    {
        var source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            Console.WriteLine(Holder.Live(new List<Item> { new(true), new(false), new(true) }));

            sealed class Item(bool alive) : IDisposable
            {
                public Item()
                    : this(false)
                {
                }

                public bool Alive => alive;

                public void Dispose()
                {
                }
            }

            static class Holder
            {
                public static int Live<T>(List<T> items) where T : class, IDisposable, new() => items.Where(i => i is Item { Alive: true }).Count();
            }
            """;

        var result = Parity.Intercepted(source);

        Assert.Equal(2, Parity.InterceptorCount(result));
    }

    [Fact]
    public void ARootThatDerivesFromListStaysOnSystemLinqAndIsReportedAsARootTypeRefusal()
    {
        var source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            var a = new Mine { 1, 2, 3, 4 };
            Console.WriteLine(a.Where(x => x > 1).Count());

            sealed class Mine : List<int>
            {
            }
            """;

        Parity.Untouched(source);
        var refused = Assert.Single(ReportReader.Chains(Harness.Report(source).Report));

        Assert.Equal("RootTypeNotSupported", refused.Reason);
    }

    [Theory]
    [InlineData("IEnumerable<int> e = a; Console.WriteLine(e.Where(x => T.P(x)).Count());")]
    [InlineData("Console.WriteLine(a.AsEnumerable().Where(x => T.P(x)).Count());")]
    [InlineData("Console.WriteLine(a.Select(x => T.F(x)).Where(x => T.Q(x)).Count());")]
    [InlineData("Console.WriteLine(a.Count());")]
    [InlineData("Console.WriteLine(a.Where(x => T.P(x)).Distinct().Count());")]
    public void ShapesOutsideTheListUnitsStayOnSystemLinq(string statement)
    {
        Parity.Untouched(ListChainPrograms.Wrap("List<int> a = new() { 1, 2, 3 };", statement));
    }

    [Fact]
    public void AToListThatIsContinuedStaysClassicAndTheChainAfterItIsInterceptedOverItsListRoot()
    {
        const string statement = "Console.WriteLine(a.Where(x => T.P(x)).ToList().Select(x => T.F(x)).Count());";
        var source = ListChainPrograms.Wrap("List<int> a = new() { 1, 2, 3 };", statement);

        var run = Harness.Report(source);

        Assert.Equal(["Where.ToList", "Select.Count"], ReportReader.Chains(run.Report).Select(chain => chain.Chain));
        Assert.Equal(["ChainShapeNotSupported", "Intercepted"], ReportReader.Chains(run.Report).Select(chain => chain.Reason.Length == 0 ? chain.Outcome : chain.Reason));
        Assert.Equal(2, Parity.InterceptorCount(run.Result));
        Assert.Equal(Harness.Classic(source).Output, run.Result.Output);
    }
}
