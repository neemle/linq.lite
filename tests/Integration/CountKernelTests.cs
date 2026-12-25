using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

// A counting or deciding walk by position stands in a static method over a ReadOnlySpan, and answers as before.
public sealed class CountKernelTests
{
    private const StringComparison Ordinal = StringComparison.Ordinal;

    private const string Behaviour = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        for (var round = 0; round < 2; round++)
        {
            for (var stop = 0; stop <= 6; stop++)
            {
                Run((array, list, seen) => array.Where(x => seen(x, stop)).Count());
                Run((array, list, seen) => list.Where(x => seen(x, stop)).Count());
                Run((array, list, seen) => array.Where(x => seen(x, stop)).Where(x => seen(x, 9)).Count());
                Run((array, list, seen) => list.Where(x => seen(x, stop)).Select(x => x * 2).Count());
                Run((array, list, seen) => array.Select(x => seen(x, stop) ? x : 0).Count());
                Run((array, list, seen) => array.Where(x => seen(x, stop)).LongCount());
                Run((array, list, seen) => array.Where(x => seen(x, stop)).Any());
                Run((array, list, seen) => list.Where(x => seen(x, stop) && x > 2).Any());
                Run((array, list, seen) => array.Where(x => seen(x, 9)).All(x => seen(x, stop)));
                Run((array, list, seen) => list.Where(x => seen(x, stop)).Count(x => x > 2));
            }

            Changed((array, list) => array.Where(x => { array[^1] = 100; return x > 50; }).Count());
            Changed((array, list) => list.Where(x => { list.Add(x); return x > 2; }).Count());
            Changed((array, list) => list.Where(x => { list.Clear(); return x > 2; }).Count());
            Changed((array, list) => list.Where(x => { list.RemoveAt(0); return x > 2; }).Count());
            Changed((array, list) => list.Where(x => { list[^1] = 100; return x > 50; }).Count());
            Changed((array, list) => list.Where(x => { list.Add(x); return x > 2; }).Any());

            Console.WriteLine(new int[0].Where(x => x > 0).Count() + " " + new List<int>().Where(x => x > 0).Count());
            Console.WriteLine(G.Counted(new[] { "a", "bb" }, x => x.Length > 1));
            object[] covariant = new string[] { "x", "yy" };
            Console.WriteLine(covariant.Where(x => x is string).Count());
            Console.WriteLine(new[] { 1, 2, 3 }.Select(x => new { x }).ToArray().Where(v => v.x > 1).Count());
        }

        static void Run(Func<int[], List<int>, Func<int, int, bool>, object> run)
        {
            var array = new[] { 1, 2, 3, 4, 5 };
            var calls = "";
            bool Seen(int x, int stop)
            {
                calls += x;
                return x == stop ? throw new InvalidOperationException("at " + x) : x % 2 == 1;
            }

            try
            {
                Console.WriteLine(run(array, new List<int>(array), Seen) + " " + calls);
            }
            catch (InvalidOperationException thrown)
            {
                Console.WriteLine(thrown.GetType().Name + " " + calls);
            }
        }

        static void Changed(Func<int[], List<int>, object> run)
        {
            var array = new[] { 1, 2, 3, 4, 5 };
            var list = new List<int>(array);
            try
            {
                Console.WriteLine(run(array, list) + " " + string.Join(",", array) + " " + string.Join(",", list));
            }
            catch (Exception thrown)
            {
                Console.WriteLine(thrown.GetType().Name + " " + string.Join(",", list));
            }
        }

        static class G
        {
            public static int Counted<T>(T[] source, Func<T, bool> predicate) => source.Where(predicate).Count();
        }
        """;

    [Theory]
    [InlineData(RootKind.Array, "W", TerminalKind.Count)]
    [InlineData(RootKind.List, "W", TerminalKind.Count)]
    [InlineData(RootKind.Array, "WS", TerminalKind.Count)]
    [InlineData(RootKind.List, "WS", TerminalKind.Count)]
    [InlineData(RootKind.Array, "S", TerminalKind.Count)]
    [InlineData(RootKind.Array, "W", TerminalKind.LongCount)]
    [InlineData(RootKind.Array, "W", TerminalKind.Any)]
    [InlineData(RootKind.List, "W", TerminalKind.Any)]
    [InlineData(RootKind.Array, "W", TerminalKind.CountPredicate)]
    [InlineData(RootKind.Array, "W", TerminalKind.AllPredicate)]
    public void AWalkByPositionStandsInAStaticMethodOverAReadOnlySpan(RootKind root, string chain, TerminalKind kind)
    {
        var methods = Methods(EmitterPlans.Build(chain, kind) with { Root = root });

        var kernel = Assert.Single(methods.SelectMany(method => method.DescendantNodes())
            .OfType<LocalFunctionStatementSyntax>());
        Assert.Equal(kind.ToString() + chain.Length + "Loop", kernel.Identifier.Text);
        Assert.Equal("static", kernel.Modifiers.ToString());
        Assert.Contains("NoInlining", kernel.AttributeLists.ToString(), Ordinal);
        Assert.StartsWith(
            "global::System.ReadOnlySpan<", kernel.ParameterList.Parameters[0].Type!.ToString(), Ordinal);
        Assert.Contains(kernel.DescendantNodes(), Loops);
        var holder = kernel.Ancestors().OfType<MethodDeclarationSyntax>().First();
        Assert.DoesNotContain(
            holder.DescendantNodes(node => node is not LocalFunctionStatementSyntax), Loops);
    }

    // A list walked by its enumerator keeps that walk, which throws on a change as System.Linq's does.
    [Theory]
    [InlineData(RootKind.List, "S", TerminalKind.Count)]
    [InlineData(RootKind.List, "W", TerminalKind.CountPredicate)]
    [InlineData(RootKind.Array, "KW", TerminalKind.Count)]
    [InlineData(RootKind.Array, "W", TerminalKind.Sum)]
    public void AnyOtherWalkStaysWhereItWas(RootKind root, string chain, TerminalKind kind)
    {
        var methods = Methods(EmitterPlans.Build(chain, kind) with { Root = root });

        Assert.DoesNotContain(
            methods.SelectMany(method => method.DescendantNodes()).OfType<LocalFunctionStatementSyntax>(),
            function => function.Identifier.Text.EndsWith("Loop", Ordinal));
    }

    [Fact]
    public void ResultsCallsAndChangedSourcesAreSystemLinqs()
    {
        var generated = Parity.Intercepted(Behaviour);

        Assert.Contains(generated.GeneratedSources, text => text.Contains("Count1Loop(", Ordinal));
        Assert.Contains(generated.GeneratedSources, text => text.Contains("Any1Loop(", Ordinal));
    }

    private static bool Loops(SyntaxNode node) =>
        node is ForStatementSyntax or CommonForEachStatementSyntax or WhileStatementSyntax;

    private static List<MethodDeclarationSyntax> Methods(ChainPlan plan) =>
    [
        .. CSharpSyntaxTree
            .ParseText(Emitter.Emit(plan).Render(), new CSharpParseOptions(LanguageVersion.Latest))
            .GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>(),
    ];
}
