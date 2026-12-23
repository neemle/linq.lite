using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class PerSiteTerminalShapeTests
{
    private static readonly string[] Chains = ["S", "SS", "WS", "SW", "WSW", "SWS", "SSW"];
    private static readonly string[] SlotNames =
        [SlotStripes.Put, SlotStripes.Take, SlotStripes.Free, SlotStripes.Wide];

    private const string Contained = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        foreach (var numbers in new[] { new int[0], new[] { 1 }, new[] { 1, 2, 3, 4 } })
            foreach (var value in new[] { 0, 3, 5 })
                for (var round = 0; round < 2; round++)
                    Console.WriteLine(G.All(numbers, new List<int>(numbers), x => x + 1, x => x > 1, value));

        foreach (var value in new[] { "a", "ab", "abb", null })
            for (var round = 0; round < 2; round++)
                Console.WriteLine(G.All(
                    new[] { "a", "b" }, new List<string> { "a", "b" }, x => x + "b", x => x != "b", value!));

        static class G
        {
            public static string All<T>(T[] a, List<T> l, Func<T, T> f, Func<T, bool> p, T v) => string.Join(
                " ",
                a.Select(f).Contains(v),
                a.Where(p).Select(f).Contains(v),
                a.Select(f).Select(f).Contains(v),
                a.Select(f).Where(p).Contains(v),
                a.Where(p).Select(f).Where(p).Select(f).Contains(v),
                l.Select(f).Contains(v),
                l.Where(p).Select(f).Contains(v),
                l.Select(f).Select(f).Contains(v),
                l.Select(f).Where(p).Contains(v));
        }
        """;

    [Fact]
    public void APerSiteContainsAnswersAsSystemLinqDoesForValueAndReferenceElements()
    {
        var generated = Harness.Run(Contained);

        Assert.Empty(generated.Diagnostics);
        Assert.Null(generated.Failure);
        Assert.Equal(Harness.Classic(Contained).Output, generated.Output);
        var intercepted = generated.GeneratedSources
            .Count(text => text.Contains(" bool Contains(", StringComparison.Ordinal));
        Assert.Equal(9, intercepted);
    }

    [Theory]
    [InlineData(RootKind.Array)]
    [InlineData(RootKind.List)]
    public void TheContainsLoopIsInAStaticBodyThatReceivesTheSlotFromAOneStatementForwarder(RootKind root)
    {
        foreach (var chain in Chains)
        {
            var document = Parse(root, chain, TerminalKind.Contains);

            var terminal = InterfaceMethod(document, TerminalKind.Contains);

            var statement = Assert.IsType<ReturnStatementSyntax>(Assert.Single(terminal.Body!.Statements));
            var call = Assert.IsType<InvocationExpressionSyntax>(statement.Expression);
            Assert.Single(Names(terminal), name => name == SlotStripes.Put);
            var target = Assert.Single(
                ((ClassDeclarationSyntax)terminal.Parent!).Members.OfType<MethodDeclarationSyntax>(),
                method => method.Identifier.Text == call.Expression.ToString());
            Assert.Contains(target.Modifiers, modifier => modifier.IsKind(SyntaxKind.StaticKeyword));
            Assert.True(Loops(target));
            Assert.DoesNotContain(Methods(document).Where(Loops), method => Names(method).Intersect(SlotNames).Any());
        }
    }

    private static SyntaxNode Parse(RootKind root, string chain, TerminalKind kind)
    {
        var plan = EmitterPlans.Generic(chain, kind);
        var rooted = new ChainPlan(root, plan.ElementType, plan.Stages, plan.Terminal, plan.TypeParameters);
        var text = Emitter.Emit(rooted).Render();
        return CSharpSyntaxTree.ParseText(text, new CSharpParseOptions(LanguageVersion.Latest)).GetRoot();
    }

    private static MethodDeclarationSyntax InterfaceMethod(SyntaxNode document, TerminalKind kind)
    {
        var carrier = Assert.Single(
            document.DescendantNodes().OfType<ClassDeclarationSyntax>(),
            type => type.BaseList?.Types.Any(
                one => one.ToString().StartsWith("IFused", StringComparison.Ordinal)) == true);
        return Assert.Single(
            carrier.Members.OfType<MethodDeclarationSyntax>(),
            method => method.Identifier.Text == kind.ToString());
    }

    private static IEnumerable<MethodDeclarationSyntax> Methods(SyntaxNode document) =>
        document.DescendantNodes().OfType<MethodDeclarationSyntax>();

    private static bool Loops(MethodDeclarationSyntax method) => method.DescendantNodes().Any(
        node => node is ForStatementSyntax or CommonForEachStatementSyntax or WhileStatementSyntax);

    private static IEnumerable<string> Names(MethodDeclarationSyntax method) =>
        method.DescendantNodes().OfType<SimpleNameSyntax>().Select(name => name.Identifier.Text);
}
