using System.Diagnostics;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Neemle.LinqLite.Roslyn;

internal static class ConcatScalingTests
{
    private const int Calls = 20;

    internal static readonly (string Name, Action Check)[] All =
    [
        ("the guard makes as many conversion queries for a lazy chain of ten times the length", Shape),
        ("the guard makes a linear number of queries for a lazy chain, one symbol query per call and no other",
            Scaling),
    ];

    private sealed record Measured(QueryCounter Counter, IReadOnlySet<ExpressionSyntax> Inside, long Milliseconds);

    private static Measured Measure(int calls)
    {
        var chain = "b" + string.Concat(Enumerable.Repeat(".Where(y => y > 1)", calls));
        var call = $"a.Where(x => x > 1).Concat({chain}).ToArray()";
        var (root, compilation) = ConcatLazyTests.Compile(call);
        var operand = root.DescendantNodes().OfType<InvocationExpressionSyntax>()
            .First(i => i.Expression is MemberAccessExpressionSyntax { Name.Identifier.Text: "Concat" })
            .ArgumentList.Arguments[0].Expression;
        var counter = new QueryCounter();
        var watch = Stopwatch.StartNew();
        var queries = new ModelQueries(compilation.Model, counter);
        var moves = ConcatOperands.StepsMove(ConcatLazyTests.StepsOf(root), queries);
        watch.Stop();
        Harness.Require(moves, $"a lazy chain of {calls} calls did not move");
        Console.WriteLine(
            $"lazy operand guard: {calls} calls, {counter.Queries.Count} queries, {watch.ElapsedMilliseconds} ms");
        var inside = operand.DescendantNodesAndSelf().OfType<ExpressionSyntax>()
            .Where(node => node is InvocationExpressionSyntax or MemberAccessExpressionSyntax).ToHashSet();
        return new Measured(counter, inside, watch.ElapsedMilliseconds);
    }

    private static int Of(Measured measured, QueryKind kind) =>
        measured.Counter.Queries.Count(query => query.Kind == kind);

    private static string? Inside(Measured measured)
    {
        foreach (var node in measured.Inside)
        {
            var own = measured.Counter.Queries.Where(query => query.Node == node).Select(query => query.Kind).ToList();
            QueryKind[] expected = node is InvocationExpressionSyntax ? [QueryKind.Symbol] : [];
            if (!own.SequenceEqual(expected)) return $"{node.Kind()} made {string.Join(", ", own)}";
        }
        return null;
    }

    private static void Shape()
    {
        var shorter = Measure(Calls);
        var longer = Measure(10 * Calls);
        Harness.Require(Of(shorter, QueryKind.Conversion) == Of(longer, QueryKind.Conversion),
            $"the chain of {10 * Calls} calls made {Of(longer, QueryKind.Conversion)} conversion queries "
            + $"against {Of(shorter, QueryKind.Conversion)}");
    }

    private static void Scaling()
    {
        var c = Measure(0).Counter.Queries.Count;
        var totals = new[] { 1, 2, 4, 8 }.Select(factor => Measure(factor * Calls)).ToArray();
        var counts = totals.Select(measured => measured.Counter.Queries.Count).ToArray();
        Harness.Require(counts[2] <= 4 * counts[0] + c && counts[3] <= 4 * counts[1] + c,
            $"the guard made {counts[2]} queries for {4 * Calls} calls against {counts[0]} for {Calls}, "
            + $"and {counts[3]} for {8 * Calls} against {counts[1]} for {2 * Calls}, with {c} for none");
        var misused = totals.Select(Inside).FirstOrDefault(found => found != null);
        Harness.Require(misused == null,
            "a node inside the chain was queried other than once for its symbol: " + misused);
    }
}
