using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

// The end of a stepped walk is a field of its last carrier alone, so no carrier before it grows by it.
public sealed class SteppedEndPlaceTests
{
    [Theory]
    [InlineData("a.Select(f).Where(p).Count(p)")]
    [InlineData("a.Select(f).Where(p).Select(f).Aggregate(g)!")]
    [InlineData("a.Where(p).Select(f).Skip(1).Any(p)")]
    public void OnlyTheLastCarrierOfASteppedWalkHoldsItsEnd(string chain)
    {
        var text = Text(chain);

        var last = Assert.Single(Holders(text));
        Assert.Contains(
            last.BaseList!.Types,
            parent => parent.ToString().StartsWith("IStepped", StringComparison.Ordinal));
        Assert.DoesNotContain("SteppedEnd", text, StringComparison.Ordinal);
        Assert.Contains("Unsafe.As<SteppedStep<", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ASteppedWalkOfOneStageHoldsItsEndInItsOneCarrier()
    {
        var text = Text("a.Select(f).Count(p)");

        Assert.Empty(Holders(text));
        Assert.DoesNotContain("SteppedStep", text, StringComparison.Ordinal);
        Assert.Contains("Unsafe.As<SteppedEnd>", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("a.Select(f).Skip(1).Select(f).Count(p)")]
    [InlineData("a.Select(f).Take(2).Select(f).Skip(1).Any(p)")]
    public void ACountBetweenTheSelectsTakesNoCarrierAndTheChainStillCompiles(string chain) =>
        Assert.Contains("class Carrier", Text(chain), StringComparison.Ordinal);

    private static IEnumerable<ClassDeclarationSyntax> Holders(string text) =>
        CSharpSyntaxTree.ParseText(text, new CSharpParseOptions(LanguageVersion.Latest)).GetRoot()
            .DescendantNodes().OfType<ClassDeclarationSyntax>()
            .Where(type => type.BaseList is { } parents && parents.Types.Any(
                parent => parent.ToString().StartsWith("SteppedStep<", StringComparison.Ordinal)));

    private static string Text(string chain)
    {
        var run = Harness.Generate(Program(chain), OptimizationLevel.Debug);

        Assert.DoesNotContain(
            run.Output.GetDiagnostics(TestContext.Current.CancellationToken),
            one => one.Severity == DiagnosticSeverity.Error);
        return Assert.Single(run.Sources);
    }

    private static string Program(string chain) => $$"""
        using System;
        using System.Linq;

        Console.WriteLine(G.Run(new[] { 1, 2, 3 }, x => x, x => x > 1, (t, x) => t + x));

        static class G
        {
            public static object Run<T>(T[] a, Func<T, T> f, Func<T, bool> p, Func<T, T, T> g) =>
                {{chain}};
        }
        """;
}
