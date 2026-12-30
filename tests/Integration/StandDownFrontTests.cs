using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

// An optimised build takes the stand-down of a closed call site into the caller: System.Linq alone runs (LINQ-678).
public sealed class StandDownFrontTests
{
    private const string Behind = "Own(";

    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        static class Program
        {
            static void Main()
            {
                Console.WriteLine(AppContext.TryGetSwitch("System.Linq.Enumerable.IsSizeOptimized", out var on) && on);
                int[] data = [3, 1, 4, 1, 5];
                int[] none = [];
                List<int> list = [2, 7, 1, 8];
                var set = new HashSet<int> { 5, 6 };
                var grid = new int[,] { { 1, 2 }, { 3, 4 } };
                Show(() => list.SkipWhile((x, i) => Seen(x) > i).Sum());
                Show(() => data.Where(x => Seen(x) > 2).Append(8).First());
                Show(() => data.Where(x => Seen(x) > 9).Append(8).Last(x => x < 0));
                Show(() => list.Where(x => Seen(x) > 2).Append(8).Count());
                Show(() => data.Select(x => Seen(x) * 2).Prepend(0).ToList().Count);
                Show(() => list.Concat(data).ToArray().Length);
                Show(() => data.Where(x => Seen(x) > 1).DefaultIfEmpty().Max());
                Show(() => none.Where(x => Seen(x) > 1).Append(2).Single());
                Show(() => none.Concat(none).First());
                Show(() => list.Where(x => Seen(x) > 1).Append(9).ToHashSet().Count);
                Show(() => data.Select(x => Seen(x)).Concat(list).SequenceEqual(data));
                Show(() => set.Select(x => Seen(x)).Sum());
                Show(() => grid.Cast<int>().Sum());
                Show(() => grid.Cast<int>().Where(x => Seen(x) > 9).First());
                Show(() => Generic(list, x => Seen(x) > 1));
            }

            static int Generic<T>(List<T> items, Func<T, bool> test) => items.Where(test).Append(items[0]).Count();

            static int Seen(int x)
            {
                Console.Write(x + ";");
                return x;
            }

            static void Show(Func<object> made)
            {
                try
                {
                    Console.WriteLine(made());
                }
                catch (Exception thrown)
                {
                    Console.WriteLine(thrown.GetType().Name + " " + (thrown as ArgumentException)?.ParamName);
                }
            }
        }
        """;

    [Fact]
    public void AnOptimisedBuildTakesTheStandDownOfAClosedSiteIntoTheCaller()
    {
        var run = Harness.Generate(Program, OptimizationLevel.Release);

        var standing = run.Sources.SelectMany(Intercepting)
            .Where(method => method.TypeParameterList is null)
            .Where(method => method.Body!.ToString().Contains("Mode.IsSizeOptimized", StringComparison.Ordinal))
            .ToList();

        Assert.All(standing, method => Assert.Contains(
            "AggressiveInlining", method.AttributeLists.ToString(), StringComparison.Ordinal));
        Assert.Contains(standing, method =>
            method.Body!.ToString().Contains(method.Identifier.Text + Behind, StringComparison.Ordinal));
    }

    // Unoptimised code inlines nothing: a front there would only add a frame.
    [Fact]
    public void AnUnoptimisedBuildWritesNoFront()
    {
        var run = Harness.Generate([Program]);

        Assert.NotEmpty(run.Sources);
        Assert.All(run.Sources, source => Assert.DoesNotContain(Behind, source, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheFrontedCodeGivesWhatSystemLinqGivesInBothModes(bool compact) =>
        SizeOptHost.AssertSameOptimised(Program, compact);

    private static IEnumerable<MethodDeclarationSyntax> Intercepting(string source) =>
        CSharpSyntaxTree.ParseText(source, cancellationToken: TestContext.Current.CancellationToken)
            .GetRoot(TestContext.Current.CancellationToken).DescendantNodes().OfType<MethodDeclarationSyntax>()
            .Where(method =>
                method.AttributeLists.ToString().Contains("InterceptsLocation(", StringComparison.Ordinal));
}
