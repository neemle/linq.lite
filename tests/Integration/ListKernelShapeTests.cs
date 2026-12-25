using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ListKernelShapeTests
{
    private const string Jit = "global::System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported";

    private const string Put = "global::System.Threading.Volatile.Write(";

    [Theory]
    [InlineData("W")]
    [InlineData("WS")]
    [InlineData("WW")]
    [InlineData("WWS")]
    [InlineData("WWWS")]
    public void AClosedListCountRunsItsLoopInAStaticKernelUnderJit(string chain)
    {
        var plan = Listed(EmitterPlans.Build(chain, TerminalKind.Count));

        AssertKernel(TwoSites(plan), chain.Length);
    }

    [Theory]
    [InlineData("W")]
    [InlineData("WW")]
    public void ASharedGenericListCountRunsItsLoopInAKernelOfItsElementTypeAndNoSiteTag(string chain)
    {
        var plan = Listed(EmitterPlans.Generic(chain));

        AssertKernel(TwoSites(plan), chain.Length);
    }

    [Theory]
    [InlineData("W")]
    [InlineData("WS")]
    public void TheOnlySiteOfAShapeKeepsItsLoopInItsOwnFrame(string chain)
    {
        var text = Emitter.Emit(Listed(EmitterPlans.Build(chain, TerminalKind.Count))).Render();

        AssertNoKernel(text);
    }

    [Theory]
    [InlineData("S", TerminalKind.Count, RootKind.List, false)]
    [InlineData("SW", TerminalKind.Count, RootKind.List, false)]
    [InlineData("WSW", TerminalKind.Count, RootKind.List, false)]
    [InlineData("WS", TerminalKind.Sum, RootKind.List, false)]
    [InlineData("WS", TerminalKind.CountPredicate, RootKind.List, false)]
    [InlineData("WS", TerminalKind.Count, RootKind.Array, false)]
    [InlineData("WS", TerminalKind.Count, RootKind.List, true)]
    public void NoOtherBodyHasAKernelOrTestsForTheJit(string chain, TerminalKind kind, RootKind root, bool generic)
    {
        var plan = generic ? EmitterPlans.Generic(chain, kind) : EmitterPlans.Build(chain, kind);
        plan = new ChainPlan(root, plan.ElementType, plan.Stages, plan.Terminal, plan.TypeParameters);

        // The generic chain with a Select keeps its slot in its type and has one site only.
        AssertNoKernel(generic ? Emitter.Emit(plan).Render() : TwoSites(plan));
    }

    [Fact]
    public void AnInterceptedListCountCallsAndThrowsAsSystemLinqDoes()
    {
        var result = Parity.Intercepted("""
            using System;
            using System.Collections.Generic;
            using System.Linq;

            var list = new List<int> { 1, 2, 3, 4, 5, 6 };
            var calls = new List<string>();
            bool Kept(int x) { calls.Add("w" + x); return x % 2 != 0; }
            int Mapped(int x) { calls.Add("s" + x); return x * 2; }

            // Every shape stands at two sites: a shape of one site keeps its loop in the interceptor.
            for (var round = 0; round < 2; round++)
            {
                Console.WriteLine(list.Where(x => Kept(x)).Count());
                Console.WriteLine(list.Where(x => x > 2).Count());
                Console.WriteLine(list.Where(x => Kept(x)).Select(x => Mapped(x)).Count());
                Console.WriteLine(list.Where(x => x > 2).Select(x => Mapped(x)).Count());
                Console.WriteLine(list.Where(x => x > 1).Where(x => Kept(x)).Count());
                Console.WriteLine(list.Where(x => x > 1).Where(x => x > 2).Where(x => Kept(x))
                    .Select(x => Mapped(x)).Count());
                Console.WriteLine(list.Where(x => x > 2).Where(x => x > 3).Where(x => Kept(x))
                    .Select(x => Mapped(x)).Count());
                Console.WriteLine(Counted(list, x => Kept(x)));
                Console.WriteLine(CountedAgain(new List<string>(), x => x.Length > 0));
                try
                {
                    Console.WriteLine(list.Where(x => Kept(x)).Select(x => 1 / (x - 3)).Count());
                }
                catch (DivideByZeroException thrown)
                {
                    Console.WriteLine(thrown.GetType().Name);
                }

                var changed = new List<int> { 1, 2, 3 };
                Console.WriteLine(changed.Where(x => { changed.Add(x); return Kept(x); }).Count());
                Console.WriteLine(string.Join(",", calls));
                calls.Clear();
            }

            static int Counted<T>(List<T> items, Func<T, bool> keep) => items.Where(keep).Count();
            static int CountedAgain<T>(List<T> items, Func<T, bool> keep) => items.Where(keep).Count();
            """);

        Assert.Contains(result.GeneratedSources, text => text.Contains("Count1Loop(", StringComparison.Ordinal));
        Assert.Contains(result.GeneratedSources, text => text.Contains("Count2Loop(", StringComparison.Ordinal));
        Assert.Contains(result.GeneratedSources, text => text.Contains("Count4Loop(", StringComparison.Ordinal));
    }

    private static string TwoSites(ChainPlan plan) => Emitter.Emit([plan, plan]).Render();

    private static void AssertNoKernel(string text)
    {
        Assert.DoesNotContain(
            Methods(text),
            method => method.Identifier.Text.EndsWith("Loop", StringComparison.Ordinal));
    }

    private static void AssertKernel(string text, int stages)
    {
        var name = "Count" + stages;
        var body = Assert.Single(Methods(text), method => method.Identifier.Text == name);
        var kernel = Assert.Single(Methods(text), method => method.Identifier.Text == name + "Loop");

        Assert.Equal("private static", kernel.Modifiers.ToString());
        Assert.Empty(kernel.AttributeLists);
        Assert.Equal(TypeParameters(body).Where(one => one != ChainShape.SiteTag), TypeParameters(kernel));
        var parameters = kernel.ParameterList.Parameters.Select(one => one.Identifier.Text).ToList();
        Assert.Equal(ChainShape.ItemsName, parameters[0]);
        Assert.StartsWith("global::System.Span<", kernel.ParameterList.Parameters[0].Type!.ToString());
        Assert.Equal(stages + 1, parameters.Count);

        var statements = body.Body!.Statements;
        var test = Assert.Single(statements.OfType<IfStatementSyntax>(), one => one.Condition.ToString() == Jit);
        var taken = Assert.Single(Assert.IsType<BlockSyntax>(test.Statement).Statements);
        Assert.Equal("return " + name + "Loop(" + string.Join(", ", parameters) + ");", taken.ToString());
        var at = statements.IndexOf(test);
        Assert.Contains(statements.Take(at), one => one.ToString().StartsWith(Put, StringComparison.Ordinal));
        var after = statements.Skip(at + 1).ToList();
        var walked = Assert.Single(after.OfType<ForStatementSyntax>());
        Assert.Equal("position < " + ChainShape.ItemsName + ".Length", walked.Condition!.ToString());
        Assert.Equal(kernel.Body!.Statements.Select(Text), after.Select(Text));

        AssertNamesOnlyItsOwn(kernel, parameters);
    }

    // No carrier, no slot accessor and no static field: every name is a parameter, a local or a type parameter.
    private static void AssertNamesOnlyItsOwn(MethodDeclarationSyntax kernel, List<string> parameters)
    {
        var own = parameters
            .Concat(TypeParameters(kernel))
            .Concat(kernel.Body!.DescendantNodes().OfType<VariableDeclaratorSyntax>()
                .Select(one => one.Identifier.Text))
            .Append("Length")
            .ToHashSet(StringComparer.Ordinal);

        Assert.All(
            kernel.Body.DescendantNodes().OfType<SimpleNameSyntax>(),
            one => Assert.Contains(one.Identifier.Text, own));
    }

    private static ChainPlan Listed(ChainPlan plan) =>
        new(RootKind.List, plan.ElementType, plan.Stages, plan.Terminal, plan.TypeParameters);

    private static IEnumerable<string> TypeParameters(MethodDeclarationSyntax method) =>
        method.TypeParameterList?.Parameters.Select(one => one.Identifier.Text) ?? [];

    private static string Text(StatementSyntax statement) => statement.NormalizeWhitespace().ToFullString();

    private static List<MethodDeclarationSyntax> Methods(string text) =>
    [
        .. CSharpSyntaxTree.ParseText(text, new CSharpParseOptions(LanguageVersion.Latest))
            .GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>(),
    ];
}
