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

    // One chain a program, so that a chain which stops being intercepted cannot pass on System.Linq alone.
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        for (var stop = 0; stop <= 6; stop++)
        {
            var array = new[] { 1, 2, 3, 4, 5 };
            var list = new List<int>(array);
            var calls = "";
            _ = (Func<int, bool>)Seen;
            bool Seen(int x)
            {
                calls += x;
                return x == stop ? throw new InvalidOperationException("at " + x) : x % 2 == 1;
            }

            try
            {
                Console.Write(CHAIN);
            }
            catch (InvalidOperationException thrown)
            {
                Console.Write(thrown.GetType().Name);
            }

            Console.WriteLine(" " + calls + " " + string.Join(",", array) + " " + string.Join(",", list));
        }

        MEMBER
        """;

    // The chain and the method its walk stands in.
    [Theory]
    [InlineData("array.Where(x => Seen(x)).Count()", "int Count1Loop")]
    [InlineData("list.Where(x => Seen(x)).Count()", "int Count1Loop")]
    [InlineData("array.Where(x => Seen(x)).Where(x => x > 1).Count()", "int Count2Loop")]
    [InlineData("list.Where(x => Seen(x)).Select(x => x * 2).Count()", "int Count2Loop")]
    [InlineData("array.Select(x => Seen(x) ? x : 0).Count()", "int Count1Loop")]
    [InlineData("array.Where(x => Seen(x)).LongCount()", "long LongCount1Loop")]
    [InlineData("array.Where(x => Seen(x)).Any()", "bool Any1Loop")]
    [InlineData("list.Where(x => Seen(x) && x > 2).Any()", "bool Any1Loop")]
    [InlineData("array.Where(x => { array[^1] = 100; return x > 50; }).Count()", "int Count1Loop")]
    [InlineData("list.Where(x => { list.Add(x); return x > 2; }).Count()", "int Count1Loop")]
    [InlineData("list.Where(x => { list.Clear(); return x > 2; }).Count()", "int Count1Loop")]
    [InlineData("list.Where(x => { list.RemoveAt(0); return x > 2; }).Count()", "int Count1Loop")]
    [InlineData("list.Where(x => { list[^1] = 100; return x > 50; }).Count()", "int Count1Loop")]
    [InlineData("list.Where(x => { list.Add(x); return x > 2; }).Any()", "bool Any1Loop")]
    [InlineData("new int[0].Where(x => Seen(x)).Count()", "int Count1Loop")]
    [InlineData("new List<int>().Where(x => Seen(x)).Count()", "int Count1Loop")]
    [InlineData("((object[])new string[] { \"x\", \"y\" }).Where(x => x is string).Count()", "int Count1Loop")]
    [InlineData("array.Select(x => new { x }).ToArray().Where(v => Seen(v.x)).Count()", "int Count1Loop")]
    public void TheChainRunsInItsKernelAndAnswersAsSystemLinqDoes(string chain, string kernel)
    {
        var generated = Parity.Intercepted(Written(chain, string.Empty));

        Assert.Contains(generated.GeneratedSources, text => text.Contains("static " + kernel + "(", Ordinal));
    }

    // A terminal that calls a lambda of its own has System.Linq's frame under it and no other: a kernel there is one
    // frame more wherever the call to it is no jump, as in code compiled without optimisation. Its walk stays put.
    [Theory]
    [InlineData("array.Where(x => x > 0).Count(x => Seen(x))")]
    [InlineData("array.Where(x => x > 0).LongCount(x => Seen(x))")]
    [InlineData("array.Where(x => x > 0).Any(x => Seen(x))")]
    [InlineData("array.Where(x => x > 0).All(x => Seen(x))")]
    [InlineData("array.Select(x => x * 2).Where(x => x > 0).Select(x => x).Where(x => x > 2).Count(x => Seen(x / 2))")]
    [InlineData("list.Where(x => x > 0).Select(x => x * 2).Any(x => Seen(x / 2))")]
    public void ATerminalWithALambdaOfItsOwnIsInterceptedWithoutAKernel(string chain)
    {
        var generated = Parity.Intercepted(Written(chain, string.Empty));

        Assert.DoesNotContain(generated.GeneratedSources, text => text.Contains("Loop(", Ordinal));
    }

    [Theory]
    [InlineData("int Run<T>(T[] s, Func<T, T> f, Func<T, bool> p) => s.Select(f).Count(p);")]
    [InlineData("long Run<T>(T[] s, Func<T, T> f, Func<T, bool> p) => s.Select(f).LongCount(p);")]
    [InlineData("bool Run<T>(T[] s, Func<T, T> f, Func<T, bool> p) => s.Select(f).Any(p);")]
    [InlineData("bool Run<T>(T[] s, Func<T, T> f, Func<T, bool> p) => s.Select(f).All(p);")]
    public void AnInterfaceReceiverSiteOfSuchATerminalHasNoKernel(string member)
    {
        var program = Written(
            "G.Run(array, x => x * 2, x => Seen(x))", "static class G { public static " + member + " }");

        var generated = Parity.AssertIntercepted(
            Harness.Classic(program), Harness.Run(program, OptimizationLevel.Release));

        Assert.Contains(generated.GeneratedSources, text => text.Contains("IFused", Ordinal));
        Assert.DoesNotContain(generated.GeneratedSources, text => text.Contains("Loop(", Ordinal));
    }

    // A list walked by its enumerator is still intercepted, has no kernel and still throws on a change.
    [Theory]
    [InlineData("list.Where(x => Seen(x)).LongCount()")]
    [InlineData("list.Where(x => x > 0).Count(x => Seen(x))")]
    [InlineData("list.Select(x => Seen(x)).Count()")]
    [InlineData("list.Where(x => { list.Add(x); return true; }).LongCount()")]
    public void AListWalkedByItsEnumeratorIsInterceptedWithoutAKernel(string chain)
    {
        var generated = Parity.Intercepted(Written(chain, string.Empty));

        Assert.DoesNotContain(generated.GeneratedSources, text => text.Contains("Loop(", Ordinal));
    }

    // A generic site whose result element is its own type parameter reaches the carrier through an interface: over an
    // array the kernel is a member of the carrier, over a list it stays inside the interface method.
    [Theory]
    [InlineData(
        "G.Run(array, x => Seen(x), x => x * 2)",
        "int Run<T>(T[] s, Func<T, bool> p, Func<T, T> f) => s.Where(p).Select(f).Count();",
        "internal static int Count2Loop")]
    [InlineData(
        "G.Run(array, x => Seen(x), x => x * 2)",
        "long Run<T>(T[] s, Func<T, bool> p, Func<T, T> f) => s.Where(p).Select(f).LongCount();",
        "internal static long LongCount2Loop")]
    [InlineData(
        "G.Run(list, x => Seen(x), x => x * 2)",
        "int Run<T>(List<T> s, Func<T, bool> p, Func<T, T> f) => s.Where(p).Select(f).Count();",
        "static int Count2Loop")]
    public void AnInterfaceReceiverSiteRunsTheSameKernel(string chain, string member, string kernel)
    {
        var program = Written(chain, "static class G { public static " + member + " }");

        var generated = Parity.AssertIntercepted(
            Harness.Classic(program), Harness.Run(program, OptimizationLevel.Release));

        Assert.Contains(generated.GeneratedSources, text => text.Contains("IFused", Ordinal)
            && text.Contains(kernel + "(", Ordinal));
    }

    // Before C# 11 the document has no static local function: each kernel is hoisted to a member.
    [Theory]
    [InlineData(LanguageVersion.CSharp7_3)]
    [InlineData(LanguageVersion.CSharp10)]
    public void AnOlderConsumerCompilesTheHoistedKernels(LanguageVersion version)
    {
        var (errors, generated) = Harness.AtVersion(Older, version);

        Assert.Empty(errors);
        string[] kernels =
        [
            "int Count1Loop", "long LongCount1Loop", "bool Any1Loop", "int Count2Loop",
        ];
        Assert.All(kernels, kernel => Assert.Contains(
            generated, text => text.Contains("static " + kernel, Ordinal)));
        Assert.DoesNotContain(
            generated.SelectMany(text => CSharpSyntaxTree.ParseText(text).GetRoot().DescendantNodes()),
            node => node is LocalFunctionStatementSyntax);
    }

    private const string Older = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        internal static class Program
        {
            private static void Main()
            {
                int[] a = { 1, 2, 3 };
                var l = new List<int>(a);
                Console.WriteLine(a.Where(x => x > 1).Count());
                Console.WriteLine(l.Where(x => x > 1).Count());
                Console.WriteLine(a.Where(x => x > 1).LongCount());
                Console.WriteLine(a.Where(x => x > 1).Any());
                Console.WriteLine(a.Where(x => x > 1).Count(x => x > 2));
                Console.WriteLine(a.Where(x => x > 1).All(x => x > 0));
                Console.WriteLine(Mapped(a, x => x > 1, x => x));
            }

            private static int Mapped<T>(T[] s, Func<T, bool> p, Func<T, T> f) => s.Where(p).Select(f).Count();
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
    [InlineData(RootKind.Array, "W", TerminalKind.CountPredicate)]
    [InlineData(RootKind.Array, "W", TerminalKind.AllPredicate)]
    [InlineData(RootKind.Array, "WS", TerminalKind.AnyPredicate)]
    [InlineData(RootKind.Array, "KW", TerminalKind.Count)]
    [InlineData(RootKind.Array, "W", TerminalKind.Sum)]
    public void AnyOtherWalkStaysWhereItWas(RootKind root, string chain, TerminalKind kind)
    {
        var methods = Methods(EmitterPlans.Build(chain, kind) with { Root = root });

        Assert.DoesNotContain(
            methods.SelectMany(method => method.DescendantNodes()).OfType<LocalFunctionStatementSyntax>(),
            function => function.Identifier.Text.EndsWith("Loop", Ordinal));
    }

    private static string Written(string chain, string member) =>
        Program.Replace("CHAIN", chain, Ordinal).Replace("MEMBER", member, Ordinal);

    private static bool Loops(SyntaxNode node) =>
        node is ForStatementSyntax or CommonForEachStatementSyntax or WhileStatementSyntax;

    private static List<MethodDeclarationSyntax> Methods(ChainPlan plan) =>
    [
        .. CSharpSyntaxTree
            .ParseText(Emitter.Emit(plan).Render(), new CSharpParseOptions(LanguageVersion.Latest))
            .GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>(),
    ];
}
