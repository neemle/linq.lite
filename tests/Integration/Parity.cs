using LinqLite.Generator;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

internal static class Parity
{
    // Written here and not read from the generator: a chain that ends in one of these hands a sequence on.
    private static readonly HashSet<string> Lazy = new(StringComparer.Ordinal)
    {
        "AggregateBy", "Append", "AsEnumerable", "Cast", "Chunk", "Concat", "CountBy", "DefaultIfEmpty", "Distinct",
        "DistinctBy", "Empty", "Except", "ExceptBy", "GroupBy", "GroupJoin", "Index", "InfiniteSequence", "Intersect",
        "IntersectBy", "Join", "LeftJoin", "OfType", "Order", "OrderBy", "OrderByDescending", "OrderDescending",
        "Prepend", "Range", "Repeat", "Reverse", "RightJoin", "Select", "SelectMany", "Sequence", "Shuffle", "Skip",
        "SkipLast", "SkipWhile", "Take", "TakeLast", "TakeWhile", "ThenBy", "ThenByDescending", "Union", "UnionBy",
        "Where", "Zip", "query",
    };

    // Every chain the report names that ends in a terminal is intercepted, but those the test names in left, once per
    // call. chains are the intercepted chains as the test wrote them, links the number of call sites it wrote.
    public static HarnessResult Intercepted(string source, IReadOnlyDictionary<string, string>? properties = null,
        IEnumerable<string>? chains = null, IReadOnlyList<string>? left = null, int? links = null)
    {
        var classic = Harness.Classic(source);
        var run = Harness.Report(source, properties);
        AssertIntercepted(classic, run.Result);
        AssertProven(run, chains, left, links);
        return run.Result;
    }

    // The generated side may be the result of a report run of the same source: the report generator adds no source,
    // which ChainReportTests asserts byte for byte, so a caller that reads the report needs no second compilation.
    public static HarnessResult AssertIntercepted(HarnessResult classic, HarnessResult generated)
    {
        Assert.Empty(classic.Diagnostics);
        Assert.Empty(generated.Diagnostics);
        Assert.NotEmpty(generated.GeneratedSources);
        AssertSame(classic, generated);
        return generated;
    }

    // Answering as System.Linq does proves nothing of a chain that was not rewritten: System.Linq then answers both.
    public static void AssertProven(ReportRun run, IEnumerable<string>? chains = null,
        IReadOnlyList<string>? left = null, int? links = null)
    {
        var reported = ReportReader.Chains(run.Report);
        var taken = reported.Where(item => item.Id == ReportDescriptors.InterceptedId).Select(item => item.Chain)
            .Order(StringComparer.Ordinal).ToList();
        var refused = reported.Where(item => item.Id == ReportDescriptors.RefusedId
                && !Lazy.Contains(item.Chain.Split('.')[^1]))
            .Select(item => item.Chain + " " + item.Reason).Order(StringComparer.Ordinal).ToList();
        var named = (left ?? []).Order(StringComparer.Ordinal).ToList();

        Assert.True(named.SequenceEqual(refused),
            "left to System.Linq: named " + Counted(named) + ", reported " + Counted(refused));
        Assert.True(taken.Count > 0, "no chain is intercepted");
        var written = chains?.ToList();
        if (written is not null)
        {
            var expected = written.Select(chain => string.Join('.', Names(chain))).Order(StringComparer.Ordinal)
                .ToList();
            Assert.True(expected.SequenceEqual(taken), "intercepted: written " + Counted(expected)
                + ", reported " + Counted(taken));
        }

        if ((links ?? written?.Sum(Links)) is { } sites)
        {
            var generated = InterceptorCount(run.Result);
            Assert.True(sites == generated, "intercepted call sites: written " + sites + ", generated " + generated
                + ", of the reported chains " + taken.Sum(chain => chain.Split('.').Length));
        }
    }

    public static HarnessResult Untouched(string source, IReadOnlyDictionary<string, string>? properties = null)
    {
        var classic = Harness.Classic(source);
        var generated = Harness.Run(source, properties);

        Assert.Empty(classic.Diagnostics);
        Assert.Empty(generated.Diagnostics);
        Assert.Empty(generated.GeneratedSources);
        AssertSame(classic, generated);
        return generated;
    }

    public static void AssertSame(HarnessResult classic, HarnessResult generated)
    {
        Assert.Equal(classic.Output, generated.Output);
        Assert.Equal(classic.Error, generated.Error);
        Assert.Equal(classic.Failure, generated.Failure);
    }

    public static void AssertTaken(ReportRun run, int taken, int left = 0)
    {
        var chains = ReportReader.Chains(run.Report).Where(item => item.Reason != "NoTerminal").ToList();
        Assert.Equal(taken, chains.Count(item => item.Id == ReportDescriptors.InterceptedId));
        Assert.Equal(left, chains.Count(item => item.Id == ReportDescriptors.RefusedId));
    }

    public static int InterceptorCount(HarnessResult result) => InterceptorCount(result.GeneratedSources);

    public static int InterceptorCount(IEnumerable<string> generatedSources) =>
        generatedSources.Sum(text => text.Split("[InterceptsLocation(").Length - 1);

    public static int Links(string expression) => Names(expression).Count;

    // A chain the test wrote and the generator leaves to System.Linq, as left names it.
    public static string Left(string chain, string reason) => string.Join('.', Names(chain)) + " " + reason;

    // The names of the calls a chain is written as, from the first after its source to the last.
    private static List<string> Names(string expression)
    {
        var names = new List<string>();
        for (var node = SyntaxFactory.ParseExpression(expression);
            node is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax member };
            node = member.Expression)
        {
            names.Insert(0, member.Name.Identifier.Text);
        }

        return names;
    }

    private static string Counted(IEnumerable<string> names) => "["
        + string.Join(", ", names.GroupBy(name => name).Select(group => group.Count() + " " + group.Key)) + "]";
}
