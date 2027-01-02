using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OptimizationLevelTests
{
    private const string Both =
        "global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining"
        + " | global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization";

    private const string SlotTake =
        @"Unsafe\.As<(?<held>[^()]+)>\(\s*global::System\.Threading\.Interlocked\.Exchange\(\s*"
        + @"ref global::System\.Runtime\.CompilerServices\.Unsafe\.As<\k<held>, object\?>\(";

    private static readonly OptimizationLevel[] All = [OptimizationLevel.Debug, OptimizationLevel.Release];

    [Theory]
    [InlineData("T", "a.Select(f).Count(p)")]
    [InlineData("T", "a.Where(p).Select(f).Any(p)")]
    [InlineData("T", "a.Select(f).Where(p).All(p)")]
    [InlineData("T", "a.Select(f).Aggregate(g)!")]
    [InlineData("T", "a.Select(f).Aggregate(1L, (t, x) => t + 1)")]
    [InlineData("T", "a.Select(f).Aggregate(1L, (t, x) => t + 1, t => t)")]
    [InlineData("T", "a.Select(f).Skip(1).Aggregate(1L, (t, x) => t + 1)")]
    [InlineData("T", "a.Select(f).Select(x => 1).Sum()")]
    public void AnInterceptorThatEndsInTheCarriersCallIsCompiledOptimizedAndHoldsNoLoop(string open, string chain)
    {
        var terminal = Terminal(Text(open, chain, OptimizationLevel.Release));
        var last = Assert.IsType<ReturnStatementSyntax>(terminal.Body!.Statements[^1]);

        Assert.Contains(Both, terminal.AttributeLists.ToString(), StringComparison.Ordinal);
        Assert.IsType<InvocationExpressionSyntax>(last.Expression);
        Assert.DoesNotContain(terminal.DescendantNodes(), Loops);
        var stepped = Terminal(Text(open, chain, OptimizationLevel.Debug));
        Assert.DoesNotContain("AggressiveOptimization", stepped.AttributeLists.ToString(), StringComparison.Ordinal);
        Assert.Contains(stepped.DescendantNodes(), Loops);
    }

    [Theory]
    [InlineData("a.Where(p).Select(f).Contains(a[0])")]
    [InlineData("a.Select(f).FirstOrDefault(p)!")]
    [InlineData("a.Select(f).LastOrDefault(p)!")]
    [InlineData("a.Select(f).ToArray()")]
    public void AnInterceptorOfATerminalSystemLinqJumpsOutOfIsCompiledOptimizedOnlyWithOptimization(string chain)
    {
        Assert.Contains(
            Both, Terminal(Text("T", chain, OptimizationLevel.Release)).AttributeLists.ToString(),
            StringComparison.Ordinal);
        Assert.DoesNotContain(Methods(Text("T", chain, OptimizationLevel.Debug)), Optimized);
    }

    [Theory]
    [InlineData("T", "a.Select(f).Aggregate(1L, (t, x) => t + 1)")]
    [InlineData("T", "a.Select(f).Aggregate(1L, (t, x) => t + 1, t => t)")]
    public void AClosedAccumulatorIsSteppedOnlyWithoutOptimization(string open, string chain)
    {
        var stepped = Text(open, chain, OptimizationLevel.Debug);
        var fused = Text(open, chain, OptimizationLevel.Release);

        Assert.Contains("interface IStepped<", stepped, StringComparison.Ordinal);
        Assert.Contains("IFused", fused, StringComparison.Ordinal);
        Assert.DoesNotContain("Stepped", fused, StringComparison.Ordinal);
        Assert.DoesNotContain("Unsafe", Regex.Replace(fused, SlotTake, string.Empty), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("a.Select(f).Count(p)")]
    [InlineData("a.Where(p).Select(f).Any(p)")]
    [InlineData("a.Select(f).Aggregate(1L, (t, x) => t + 1)")]
    public void TheCarriersMethodThatHandsOnToTheStaticBodyIsCompiledOptimizedAndTheStaticBodyIsNot(string chain)
    {
        var fused = Methods(Text("T", chain, OptimizationLevel.Release)).ToList();
        var forwarder = Assert.Single(fused, method => Optimized(method) && !Intercepts(method));
        var test = forwarder.Body!.Statements.OfType<IfStatementSyntax>()
            .Single(one => one.Condition.ToString().EndsWith("IsDynamicCodeSupported", StringComparison.Ordinal));
        var only = Assert.Single(Assert.IsType<BlockSyntax>(test.Statement).Statements);
        var call = Assert.IsType<InvocationExpressionSyntax>(Assert.IsType<ReturnStatementSyntax>(only).Expression);
        var target = Assert.Single(fused, method => method.Identifier.Text == call.Expression.ToString()
            && method.Parent == forwarder.Parent);

        var walkers = fused.Where(method => method.Parent == target.Parent
            && method.Identifier.Text == target.Identifier.Text + "Loop").Append(target);
        Assert.Contains(walkers.SelectMany(method => method.DescendantNodes()), Loops);
        Assert.Empty(target.AttributeLists);
        Assert.DoesNotContain(Methods(Text("T", chain, OptimizationLevel.Debug)), Optimized);
    }

    [Theory]
    [InlineData("int", "a.Where(p).Count(p)")]
    [InlineData("int", "a.Select(f).Aggregate(g)")]
    [InlineData("T", "a.Where(p).Count(p)")]
    [InlineData("T", "a.Skip(1).Select(f).First()!")]
    [InlineData("T", "a.Select(f).Any()")]
    [InlineData("T", "a.Select(f).First(p)!")]
    [InlineData("T", "a.Where(p).Select(f).ElementAt(1)!")]
    [InlineData("T", "a.Select(f).Aggregate(a[0], (t, x) => t)!")]
    public void EveryOtherSiteHasOneTextAtBothLevels(string open, string chain)
    {
        Assert.Equal(Text(open, chain, OptimizationLevel.Debug), Text(open, chain, OptimizationLevel.Release));
    }

    [Theory]
    [InlineData("a.Select(f).Count()")]
    [InlineData("a.Select(f).FirstOrDefault(p)!")]
    [InlineData("a.Select(f).ToArray().Length")]
    public void WithoutOptimizationTheCarriersOwnMethodHoldsTheLoopAndNoStaticBodyIsAFrameMore(string chain)
    {
        const string test = "RuntimeFeature.IsDynamicCodeSupported";

        Assert.Contains(test, Text("T", chain, OptimizationLevel.Release), StringComparison.Ordinal);
        Assert.DoesNotContain(
            Methods(Text("T", chain, OptimizationLevel.Debug)),
            method => method.Modifiers.ToString().Contains("static", StringComparison.Ordinal)
                && !method.Identifier.Text.EndsWith("Fill", StringComparison.Ordinal)
                && method.DescendantNodes().Any(Loops));
    }

    [Theory]
    [InlineData("a.Select(f).Aggregate(g)!")]
    [InlineData("a.Select(f).First(p)!")]
    [InlineData("a.Where(p).Select(f).ElementAt(1)!")]
    public void ATerminalThatRaisesHasNoStaticBodyAtEitherLevel(string chain)
    {
        Assert.All(All, level =>
        {
            var carried = Methods(Text("T", chain, level)).Where(OnACarrier).ToList();

            Assert.NotEmpty(carried);
            Assert.DoesNotContain(
                carried,
                method => method.Modifiers.ToString().Contains("static", StringComparison.Ordinal)
                    && method.DescendantNodes().Any(Loops));
        });
    }

    [Theory]
    [InlineData("T", "a.Select(f).Count(p)")]
    [InlineData("T", "a.Select(f).Aggregate(1L, (t, x) => t + 1)")]
    [InlineData("int", "a.Where(p).Count(p)")]
    public void OneLevelGivesOneTextEveryTime(string open, string chain)
    {
        Assert.All(All, level => Assert.Equal(Text(open, chain, level), Text(open, chain, level)));
    }

    [Fact]
    public void AnotherLevelWritesTheDocumentAgainAndTheFirstLevelGivesTheFirstTextBack()
    {
        var runs = Harness.Levels(
            Program("T", "a.Select(f).Count(p)"),
            OptimizationLevel.Debug,
            OptimizationLevel.Release,
            OptimizationLevel.Debug);

        var texts = runs.Select(run => Assert.Single(run.GeneratedSources).SourceText.ToString()).ToArray();
        Assert.NotEqual(texts[0], texts[1]);
        Assert.Equal(texts[0], texts[2]);
        Assert.Single(runs.Select(run => run.GeneratedSources[0].HintName).Distinct());
    }

    private static string Text(string open, string chain, OptimizationLevel level)
    {
        var run = Harness.Generate(Program(open, chain), level);

        Assert.DoesNotContain(
            run.Output.GetDiagnostics(TestContext.Current.CancellationToken),
            one => one.Severity == DiagnosticSeverity.Error);
        return Assert.Single(run.Sources);
    }

    private static string Program(string open, string chain) => $$"""
        using System;
        using System.Linq;

        Console.WriteLine(G.Run(new[] { 1, 2, 3 }, x => x, x => x > 1, (t, x) => t + x));

        static class G
        {
            public static object Run{{(open == "T" ? "<T>" : string.Empty)}}(
                {{open}}[] a,
                Func<{{open}}, {{open}}> f,
                Func<{{open}}, bool> p,
                Func<{{open}}, {{open}}, {{open}}> g) =>
                {{chain}};
        }
        """;

    private static MethodDeclarationSyntax Terminal(string text) => Methods(text).Last(Intercepts);

    private static IEnumerable<MethodDeclarationSyntax> Methods(string text) =>
        CSharpSyntaxTree.ParseText(text, new CSharpParseOptions(LanguageVersion.Latest)).GetRoot()
            .DescendantNodes().OfType<MethodDeclarationSyntax>();

    private static bool OnACarrier(MethodDeclarationSyntax method) =>
        method.Parent is ClassDeclarationSyntax type
        && (type.Identifier.Text.StartsWith("Carrier", StringComparison.Ordinal)
            || type.Identifier.Text.StartsWith("Held", StringComparison.Ordinal)
            || type.Identifier.Text.StartsWith("Prefix", StringComparison.Ordinal));

    private static bool Intercepts(MethodDeclarationSyntax method) =>
        method.AttributeLists.ToString().Contains("InterceptsLocation(", StringComparison.Ordinal);

    private static bool Optimized(MethodDeclarationSyntax method) =>
        method.AttributeLists.ToString().Contains("AggressiveOptimization", StringComparison.Ordinal);

    private static bool Loops(SyntaxNode node) =>
        node is ForStatementSyntax or CommonForEachStatementSyntax or WhileStatementSyntax;
}
