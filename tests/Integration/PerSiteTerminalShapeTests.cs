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

    public static TheoryData<RootKind, TerminalKind> Terminals()
    {
        var data = new TheoryData<RootKind, TerminalKind>();
        foreach (var kind in Enum.GetValues<TerminalKind>())
        {
            data.Add(RootKind.Array, kind);
            data.Add(RootKind.List, kind);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Terminals))]
    public void AWalkingPerSiteTerminalForwardsToAStaticBodyAndNoLoopSharesAMethodWithTheSlot(
        RootKind root,
        TerminalKind kind)
    {
        var audited = 0;
        foreach (var chain in Chains.Where(chain => Emitter.Check(Plan(root, chain, kind)).Accepted))
        {
            var document = Parse(root, chain, kind);
            var terminal = InterfaceMethod(document, kind);

            Assert.DoesNotContain(Methods(document).Where(Loops), method => Names(method).Intersect(SlotNames).Any());
            if (Target(terminal) is { } target)
            {
                Assert.Single(Names(terminal), name => name == SlotStripes.Put);
                Assert.True(Loops(target));
            }
            else
            {
                Assert.False(Loops(terminal));
            }

            audited++;
        }

        Assert.True(audited > 0);
    }

    private static MethodDeclarationSyntax? Target(MethodDeclarationSyntax terminal)
    {
        if (terminal.Body!.Statements is not [ReturnStatementSyntax { Expression: InvocationExpressionSyntax call }])
        {
            return null;
        }

        return ((ClassDeclarationSyntax)terminal.Parent!).Members.OfType<MethodDeclarationSyntax>()
            .SingleOrDefault(method => method.Identifier.Text == call.Expression.ToString()
                && method.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.StaticKeyword)));
    }

    private static ChainPlan Plan(RootKind root, string chain, TerminalKind kind)
    {
        var plan = EmitterPlans.Generic(chain, kind);
        var rooted = new ChainPlan(root, plan.ElementType, plan.Stages, plan.Terminal, plan.TypeParameters);
        return kind is TerminalKind.AggregateSeed or TerminalKind.AggregateSelector ? Accumulating(rooted) : rooted;
    }

    private static ChainPlan Accumulating(ChainPlan plan)
    {
        var kind = plan.Terminal.Kind;
        var result = kind == TerminalKind.AggregateSeed ? "long" : "string";
        var arguments = EmitterPlans.Arguments(kind, plan.Stages[^1].ResultElementType, "long", "string");
        string[] open = [FormSignatures.Accumulated, FormSignatures.Selected];
        return plan with
        {
            Terminal = new Terminal(kind, result, plan.Terminal.Location, arguments),
            TypeParameters = [.. plan.TypeParameters.Where(parameter => !open.Contains(parameter.Name))],
        };
    }

    private static SyntaxNode Parse(RootKind root, string chain, TerminalKind kind)
    {
        var text = Emitter.Emit(Plan(root, chain, kind)).Render();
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
