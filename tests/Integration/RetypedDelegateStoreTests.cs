using LinqLite.Emit;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class RetypedDelegateStoreTests
{
    private const string Reread = "global::System.Runtime.CompilerServices.Unsafe.As";

    public static TheoryData<string, TerminalKind> IntChains()
    {
        var data = new TheoryData<string, TerminalKind>();
        foreach (var chain in new[] { "S", "WS", "SW", "SS", "WSW" })
        {
            data.Add(chain, TerminalKind.Sum);
            data.Add(chain, TerminalKind.Min);
            data.Add(chain, TerminalKind.Max);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(IntChains))]
    public void ADelegateReadInItsIntFormIsStoredWithoutACheckedCast(string chain, TerminalKind kind)
    {
        var nodes = Nodes(EmitterPlans.Generic(chain, kind));

        Assert.DoesNotContain(nodes.OfType<CastExpressionSyntax>(), cast => cast.Type.ToString() == "object");
        var stores = nodes.OfType<InvocationExpressionSyntax>().Where(Rereads).ToList();
        Assert.Equal(chain.Length - chain.LastIndexOf('S'), stores.Count);
        Assert.All(stores, store =>
        {
            Assert.IsType<IdentifierNameSyntax>(Assert.Single(store.ArgumentList.Arguments).Expression);
            var stored = Assert.IsType<AssignmentExpressionSyntax>(store.Parent);
            Assert.Same(store, stored.Right);
        });
    }

    private static List<Microsoft.CodeAnalysis.SyntaxNode> Nodes(ChainPlan plan) =>
    [
        .. CSharpSyntaxTree
            .ParseText(Emitter.Emit(plan).Render(), new CSharpParseOptions(LanguageVersion.Latest))
            .GetRoot().DescendantNodes(),
    ];

    private static bool Rereads(InvocationExpressionSyntax call) =>
        call.Expression is MemberAccessExpressionSyntax { Name: GenericNameSyntax name } member
        && member.ToString().StartsWith(Reread + "<", StringComparison.Ordinal)
        && name.TypeArgumentList.Arguments is [var type]
        && type.ToString().StartsWith("global::System.Func<", StringComparison.Ordinal);
}
