using System.Text.RegularExpressions;
using LinqLite.Emit;
using LinqLite.Oracle;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

// ToArray and ToList of a select and of its window: one frame, the fill, between the interceptor and the selector.
public sealed class SelectFillFrameTests
{
    private const StringComparison Ordinal = StringComparison.Ordinal;

    [Theory]
    [InlineData("S", false)]
    [InlineData("SS", false)]
    [InlineData("SK", true)]
    [InlineData("ST", true)]
    [InlineData("KS", true)]
    [InlineData("SKT", true)]
    [InlineData("SKSK", true)]
    public void TheInterceptorOfTheSiteHoldsTheBodyAndAWindowIsInlinedIntoItsCaller(string chain, bool window)
    {
        foreach (var root in CorpusRoots.All)
        {
            foreach (var kind in new[] { TerminalKind.ToArray, TerminalKind.ToList })
            {
                var plan = EmitterPlans.Build(chain, kind) with { Root = root };
                var methods = Methods(plan);
                var bodies = methods.Where(method =>
                    Regex.IsMatch(method.Identifier.Text, "^" + kind + "[0-9]+(_[0-9]+)?$")).ToList();

                var body = Assert.Single(bodies);
                var attributes = body.AttributeLists.ToString();
                Assert.EndsWith("_0", body.Identifier.Text, Ordinal);
                Assert.Contains("InterceptsLocation", attributes, Ordinal);
                Assert.Equal(window, attributes.Contains("AggressiveInlining", Ordinal));
                Assert.Contains(
                    body.DescendantNodes().OfType<InvocationExpressionSyntax>(),
                    call => Regex.IsMatch(call.Expression.ToString(), "Fill(List)?$"));
            }
        }
    }

    [Theory]
    [InlineData("W")]
    [InlineData("WS")]
    [InlineData("SW")]
    [InlineData("KT")]
    public void AnotherCollectionSharesOneBodyAmongItsSites(string chain)
    {
        foreach (var kind in new[] { TerminalKind.ToArray, TerminalKind.ToList })
        {
            var plan = EmitterPlans.Build(chain, kind);
            var names = Methods(plan, plan).Select(method => method.Identifier.Text).ToList();

            Assert.Contains(kind.ToString() + chain.Length, names);
            Assert.Contains(kind.ToString() + chain.Length + "_0", names);
        }
    }

    private static List<MethodDeclarationSyntax> Methods(params ChainPlan[] sites) =>
    [
        .. CSharpSyntaxTree
            .ParseText(Emitter.Emit(sites).Render(), new CSharpParseOptions(LanguageVersion.Latest))
            .GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>(),
    ];
}
