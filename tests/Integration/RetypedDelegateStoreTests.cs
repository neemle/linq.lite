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

    // An item is no reference: it keeps the cast through object.
    [Fact]
    public void AnItemBehindASelectorToIntAtAGenericSiteAnswersAsSystemLinqDoes()
    {
        const string program = """
            using System;
            using System.Linq;

            for (var round = 0; round < 2; round++)
            {
                Console.WriteLine(G.Run(new[] { 1, 2 }, x => x + 1, 5) + " " + G.Run(new[] { "a" }, x => x.Length, 7));
            }

            static class G
            {
                public static string Run<T>(T[] a, Func<T, int> f, int more) => string.Join(
                    " ",
                    a.Select(f).Append(more).Sum(),
                    a.Select(f).Prepend(more).Max(),
                    a.Select(f).Append(more).Concat(new[] { 1 }).Min());
            }
            """;

        var generated = Harness.Run(program);

        Assert.Empty(generated.Diagnostics);
        Assert.Null(generated.Failure);
        Assert.Equal(Harness.Classic(program).Output, generated.Output);
    }

    [Theory]
    [InlineData("WSA")]
    [InlineData("WSP")]
    public void AnAppendedValueIsNotReadThroughUnsafeAs(string chain)
    {
        var rereads = Nodes(EmitterPlans.Generic(chain, TerminalKind.Sum)).OfType<InvocationExpressionSyntax>()
            .Where(call => call.Expression.ToString().StartsWith(Reread + "<", StringComparison.Ordinal));

        Assert.DoesNotContain(rereads, call => call.Expression.ToString() == Reread + "<int>");
    }

    [Theory]
    [InlineData("Append", "_append")]
    [InlineData("Prepend", "_prepend")]
    public void AValueAddedBehindAnIndexLinkIsNotReadThroughUnsafeAs(string added, string field)
    {
        var program = $$"""
            using System;
            using System.Linq;

            Console.WriteLine(Added(new[] { 1, 2, 3 }, x => x * 2));
            Console.WriteLine(Added(new[] { "a", "bb" }, x => x.Length));

            static int Added<T>(T[] source, Func<T, int> selector) =>
                source.Select(selector).Where((x, i) => i >= 0).{{added}}(5).Sum();
            """;

        var generated = Parity.Intercepted(program);

        Assert.Contains(generated.GeneratedSources, text => text.Contains(field, StringComparison.Ordinal));
        var rereads = generated.GeneratedSources.SelectMany(Parsed).OfType<InvocationExpressionSyntax>()
            .Where(call => call.Expression.ToString().StartsWith(Reread + "<", StringComparison.Ordinal));
        Assert.DoesNotContain(rereads, call => call.Expression.ToString() == Reread + "<int>");
    }

    [Fact]
    public void AValueAppendedAtAGenericSiteCompilesAndAnswersAsSystemLinq() => Parity.Intercepted("""
        using System;
        using System.Linq;

        int[] numbers = { 1, 2, 3 };
        Console.WriteLine(Appended(numbers, x => x * 2));
        Console.WriteLine(Appended(new[] { "a", "bb" }, x => x.Length));
        Console.WriteLine(Prepended(numbers, x => x * 2));
        Console.WriteLine(Indexed(numbers, x => x * 2));
        Console.WriteLine(Indexed(new[] { "a", "bb" }, x => x.Length));

        static int Appended<T>(T[] source, Func<T, int> selector) => source.Select(selector).Append(5).Sum();

        static int Prepended<T>(T[] source, Func<T, int> selector) => source.Select(selector).Prepend(5).Max();

        static int Indexed<T>(T[] source, Func<T, int> selector) =>
            source.Select(selector).Where((x, i) => i >= 0).Append(5).Sum();
        """);

    private static List<Microsoft.CodeAnalysis.SyntaxNode> Nodes(ChainPlan plan) => Parsed(Emitter.Emit(plan).Render());

    private static List<Microsoft.CodeAnalysis.SyntaxNode> Parsed(string text) =>
    [
        .. CSharpSyntaxTree.ParseText(text, new CSharpParseOptions(LanguageVersion.Latest))
            .GetRoot().DescendantNodes(),
    ];

    private static bool Rereads(InvocationExpressionSyntax call) =>
        call.Expression is MemberAccessExpressionSyntax { Name: GenericNameSyntax name } member
        && member.ToString().StartsWith(Reread + "<", StringComparison.Ordinal)
        && name.TypeArgumentList.Arguments is [var type]
        && type.ToString().StartsWith("global::System.Func<", StringComparison.Ordinal);
}
