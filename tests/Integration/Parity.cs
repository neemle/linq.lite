using LinqLite.Generator;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

internal static class Parity
{
    public static HarnessResult Intercepted(string source, IReadOnlyDictionary<string, string>? properties = null)
    {
        var classic = Harness.Classic(source);
        return AssertIntercepted(classic, Harness.Run(source, properties));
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

    public static int InterceptorCount(HarnessResult result) =>
        result.GeneratedSources.Sum(text => text.Split("[InterceptsLocation(").Length - 1);

    public static int Links(string expression)
    {
        var links = 0;
        for (var node = SyntaxFactory.ParseExpression(expression);
            node is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax member };
            node = member.Expression)
        {
            links++;
        }

        return links;
    }
}
