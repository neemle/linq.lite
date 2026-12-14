using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

internal static class Parity
{
    public static HarnessResult Intercepted(string source, IReadOnlyDictionary<string, string>? properties = null)
    {
        var classic = Harness.Classic(source);
        var generated = Harness.Run(source, properties);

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
