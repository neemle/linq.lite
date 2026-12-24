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
    }

    [Fact]
    public void TheSameChainRunAgainOverAListThatGrewBetweenTheRunsSeesTheNewElements()
    {
        var source = ListChainPrograms.Wrap(
            "List<int> a = new() { 1, 2, 3 };",
            "for (var i = 0; i < 3; i++)\n{\n    Console.WriteLine(a.Where(x => T.P(x)).Select(x => T.F(x)).Sum());\n "
                + "   a.Add(a.Count + 1);\n}");

        var result = Parity.Intercepted(source);

        Assert.Equal(3, Parity.InterceptorCount(result));
    }

    [Fact]
    public void AListReadFromInsideItsOwnLambdasIsInterceptedAndNeverModified()
    {
        var source = ListChainPrograms.Wrap(
            "List<int> a = new() { 1, 2, 3, 4, 5 };",
            "Console.WriteLine(a.Where(x => a.Where(y => T.P(y) && y > x).Select(y => y).Sum() > 3).Select(x => x * "
                + "2).Sum());");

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
                public static int Live<T>(List<T> items) where T : class, IDisposable, new() =>
                    items.Where(i => i is Item { Alive: true }).Count();
            }
            """;

        var result = Parity.Intercepted(source);

        Assert.Equal(2, Parity.InterceptorCount(result));
    }

    [Fact]
    public void ARootThatDerivesFromListIsAListToALinkAndAWrapperOverItIsARootTypeRefusal()
    {
        var source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            var a = new Mine { 1, 2, 3, 4 };
            Console.WriteLine(a.Where(x => x > 1).Count());
            Console.WriteLine(a.Append(5).Count());

            sealed class Mine : List<int>
            {
            }
            """;

        Assert.Equal(2, Parity.InterceptorCount(Parity.Intercepted(source)));
        var refused = Assert.Single(
            ReportReader.Chains(Harness.Report(source).Report), chain => chain.Chain == "Append.Count");

        Assert.Equal("RootTypeNotSupported", refused.Reason);
    }

    [Theory]
    [InlineData("IEnumerable<int> e = a; Console.WriteLine(e.Where(x => T.P(x)).Count());")]
    [InlineData("Console.WriteLine(a.AsEnumerable().Where(x => T.P(x)).Count());")]
    [InlineData("Console.WriteLine(a.Count());")]
    [InlineData("Console.WriteLine(a.Where(x => T.P(x)).Distinct().Count());")]
    public void ShapesOutsideTheListUnitsStayOnSystemLinq(string statement)
    {
        Parity.Untouched(ListChainPrograms.Wrap("List<int> a = new() { 1, 2, 3 };", statement));
    }

    [Fact]
    public void AToListThatIsContinuedIsInterceptedAndSoIsTheChainAfterItOverItsListRoot()
    {
        const string statement = "Console.WriteLine(a.Where(x => T.P(x)).ToList().Select(x => T.F(x)).Count());";
        var source = ListChainPrograms.Wrap("List<int> a = new() { 1, 2, 3 };", statement);

        var run = Harness.Report(source);

        Assert.Equal(["Where.ToList", "Select.Count"], ReportReader.Chains(run.Report).Select(chain => chain.Chain));
        Assert.Equal(["Intercepted", "Intercepted"], ReportReader.Chains(run.Report).Select(chain => chain.Outcome));
        Assert.Equal(4, Parity.InterceptorCount(run.Result));
        Parity.AssertIntercepted(Harness.Classic(source), run.Result);
        ReportAgreementTests.AssertAgreement(source, run);
    }

    [Theory]
    [InlineData("a.Where(x => T.P(x)).Sum()", "int.MaxValue, 1", 2)]
    [InlineData("a.Where(x => T.P(x)).Select(x => x).Sum()", "int.MaxValue, 1", 3)]
    [InlineData("a.Select(x => { Console.WriteLine(\"f\" + x); return x * 2; }).Sum()", "1073741825, 1073741825", 2)]
    public void SumOverAListThatOverflowsThrowsOverflowExceptionAfterTheSameLambdaCalls(string chain, string values,
        int links)
    {
        var statement = "try { Console.WriteLine(" + chain
            + "); } catch (OverflowException e) { Console.WriteLine(\"overflow \" + e.GetType().FullName); }";

        var result = Parity.Intercepted(ListChainPrograms.Wrap("List<int> a = new() { " + values + " };", statement));

        Assert.Contains("overflow System.OverflowException", result.Output, StringComparison.Ordinal);
        Assert.Equal(links, Parity.InterceptorCount(result));
    }

    [Theory]
    [InlineData("(m[0]).Where(x => T.P(x)).Count()", "Intercepted", true)]
    [InlineData("(a).Where(x => T.P(x)).Select(x => T.F(x)).Sum()", "Intercepted", true)]
    [InlineData("(a.Where(x => T.P(x))).Count()", "RootTypeNotSupported NoTerminal", false)]
    public void AParenthesisedListReceiverIsInterceptedAndAParenthesisedIntermediateChainIsNot(string chain,
        string reasons, bool intercepted)
    {
        var source = ListChainPrograms.Wrap("List<int> a = new() { 1, 2, 3 }; var m = new[] { a };",
            "Console.WriteLine(" + chain + ");");

        var result = intercepted ? Parity.Intercepted(source) : Parity.Untouched(source);

        var chains = ReportReader.Chains(Harness.Report(source).Report);
        Assert.Equal(reasons, string.Join(" ", chains.Select(item => item.Reason.Length == 0 ? item.Outcome
            : item.Reason)));
        Assert.Equal(intercepted, result.GeneratedSources.Length > 0);
    }
}
