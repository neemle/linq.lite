using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class CarriedAllocationTests
{
    private const int FirstCallAllowance = 48;

    private static readonly OperatorKind[] Straight = [OperatorKind.Where, OperatorKind.Skip, OperatorKind.Take];

    [Fact]
    public void AChainOverAnAnonymousTypeAllocatesNoMoreThanSystemLinq() =>
        AssertNoMore(CarriedKind.Anonymous, [.. CarriedRow.Over(Straight)]);

    [Fact]
    public void AnItemOfAPrivateStructIsNotBoxed() => AssertNoMore(
        CarriedKind.PrivateStruct,
        [.. CarriedRow.Over(OperatorKind.Append, OperatorKind.Prepend, OperatorKind.Concat)]);

    [Fact]
    public void ASelectToAnAnonymousTypeAllocatesNoMoreThanSystemLinq() => AssertNoMore(
        CarriedKind.Class, [.. CarriedRow.Over(OperatorKind.Select, OperatorKind.Where, OperatorKind.Skip)]);

    [Fact]
    public void ATypeHiddenByASelectAllocatesNoMoreThanSystemLinq() => AssertNoMore(
        CarriedKind.Class,
        [
            .. CarriedRow.Behind("Select(x => x.V)."),
            .. CarriedRow.Behind("Select(x => new { W = x }).Select(y => y.W.V)."),
        ]);

    [Fact]
    public void ACarriedAccumulatorBehindSkipTakeOrAnIndexLinkAllocatesNoMoreThanSystemLinq() =>
        AssertNoMore(CarriedKind.PrivateStruct, [.. CarriedRow.Windowed]);

    [Fact]
    public void AChainOverAnObsoleteStructAllocatesNoMoreThanSystemLinq() => AssertNoMore(
        CarriedKind.ObsoleteStruct, [.. CarriedRow.Over(OperatorKind.Select, OperatorKind.Where, OperatorKind.Skip)]);

    [Fact]
    public void AChainOverDynamicAllocatesNoMoreThanSystemLinq() => AssertNoMore(
        CarriedKind.Dynamic,
        [
            .. from root in new[] { RootKind.Array, RootKind.List }
            from call in new[] { "Count()", "ToList()", "ToArray()", "First()", "Any(x => H.Hit(true))" }
            select new CarriedRow(root, "Where(x => H.Hit(true))." + call),
        ]);

    [Fact]
    public void AChainOverAOneElementTupleOfAPrivateTypeAllocatesNoMoreThanSystemLinq() => AssertNoMore(
        CarriedKind.OneElementTuple,
        [
            .. from root in new[] { RootKind.Array, RootKind.List }
            from call in new[]
            {
                "Where(x => H.Hit(x.Item1.V != 2)).Count()",
                "Where(x => H.Hit(x.Item1.V != 2)).ToList()",
                "Where(x => H.Hit(x.Item1.V > 2)).First()",
                "Select(x => x.Item1).Where(x => H.Hit(x.V != 2)).ToArray()",
                "Skip(1).Take(3).Last()",
            }
            select new CarriedRow(root, call),
        ]);

    [Fact]
    public void ASetADictionaryOrAComparisonOfACarriedTypeAllocatesNoMoreThanSystemLinq() =>
        AssertNoMore(CarriedKind.Anonymous, [.. CarriedRow.Stored]);

    // No allowance for the first call: no row of an anonymous or a hidden type needs the one above.
    [Fact]
    public void TheFirstCallOverAnAnonymousOrAHiddenTypeAllocatesNoMoreThanSystemLinq()
    {
        AssertNoMore(CarriedKind.Anonymous, [.. CarriedRow.Over(Straight), .. CarriedRow.Stored], 0);
        AssertNoMore(
            CarriedKind.Class,
            [
                .. CarriedRow.Over(OperatorKind.Select, OperatorKind.Where, OperatorKind.Skip),
                .. CarriedRow.Behind("Select(x => x.V)."),
                .. CarriedRow.Behind("Select(x => new { W = x }).Select(y => y.W.V)."),
            ],
            0);
    }

    private const string Folding = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        Console.WriteLine("size-optimised " + (AppContext.TryGetSwitch(
            "System.Linq.Enumerable.IsSizeOptimized", out var on) && on));
        Folds.Run();

        static class Folds
        {
            private readonly struct Large(int v)
            {
                private readonly decimal _a = v, _b = v, _c = v, _d = v, _e = v, _f = v, _g = v, _h = v;

                public int V => (int)(_a + _b + _c + _d + _e + _f + _g + _h) / 8;
            }

            private static Func<T, int, T> Step<T>(T like, Func<T, int, T> fold) => fold;

            private static Func<int, int> Broken() => throw new InvalidOperationException();

            public static void Run()
            {
                var seed = new { S = 0 };
                var step = Step(seed, (t, v) => new { S = t.S + v });
                var total = Step(0, (t, v) => t + v);
                Func<Large, int> read = x => x.V;
                Func<int, int> keep = x => x;
                foreach (var n in new[] { 0, 3 })
                {
                    var array = new Large[n];
                    for (var i = 0; i < n; i++)
                    {
                        array[i] = new Large(i);
                    }

                    var list = new List<Large>(array);
        ROWS
                }
            }

            private static void Compare(string name, Func<object> generated, Func<object> linq) =>
                Console.WriteLine(name + "|" + Of(generated) + "|" + Of(linq));

            private static long Of(Func<object> go)
            {
                var least = long.MaxValue;
                for (var round = 0; round < 60; round++)
                {
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    try
                    {
                        go();
                    }
                    catch (InvalidOperationException)
                    {
                    }

                    var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                    if (round >= 30 && bytes < least)
                    {
                        least = bytes;
                    }
                }

                return least;
            }
        }
        """;

    private static readonly (string Fluent, string Static, int Links)[] LargeFolds =
    [
        ("@.Select(read).Aggregate(seed, step)",
            "Enumerable.Aggregate(Enumerable.Select(@, read), seed, step)", 2),
        ("@.Select(read).Aggregate(seed, step, t => t.S)",
            "Enumerable.Aggregate(Enumerable.Select(@, read), seed, step, t => t.S)", 2),
        ("@.Select(read).Aggregate(0, total, t => new { R = t })",
            "Enumerable.Aggregate(Enumerable.Select(@, read), 0, total, t => new { R = t })", 2),
        ("@.Select(read).Select(Broken()).Aggregate(seed, step)",
            "Enumerable.Aggregate(Enumerable.Select(Enumerable.Select(@, read), Broken()), seed, step)", 3),
        ("@.Select(read).Select(keep).Aggregate(seed, step)",
            "Enumerable.Aggregate(Enumerable.Select(Enumerable.Select(@, read), keep), seed, step)", 3),
    ];

    [Fact]
    public void ACarriedFoldOverALargeStructAllocatesNoMoreThanTheSizeOptimisedSystemLinq()
    {
        var rows =
            (from root in new[] { "array", "list" }
             from chain in LargeFolds
             let fluent = chain.Fluent.Replace("@", root, StringComparison.Ordinal)
             let written = chain.Static.Replace("@", root, StringComparison.Ordinal)
             select (Line: $"            Compare(n + \" {fluent}\", () => {fluent}, () => {written});", chain.Links))
            .ToList();

        var result = AllocationConsumer.Run(
            Folding.Replace("ROWS", string.Join("\n", rows.Select(row => row.Line)), StringComparison.Ordinal),
            "-p:Configuration=Release", "-p:UseSizeOptimizedLinq=true");

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        var lines = result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal("size-optimised True", lines[0].Trim());
        Assert.Equal(1 + (2 * rows.Count), lines.Length);
        Assert.Equal(rows.Sum(row => row.Links), Parity.InterceptorCount(result.GeneratedFiles));
        var over = lines.Skip(1).Select(line => line.Trim().Split('|'))
            .Where(row => long.Parse(row[1]) > long.Parse(row[2]))
            .Select(row => $"{row[0]}: generated {row[1]} B, System.Linq {row[2]} B")
            .ToList();
        Assert.True(over.Count == 0, string.Join(Environment.NewLine, over));
    }

    // The static slots taken before the first row, a run each. A step of a table of the runtime is billed to the row
    // that fills it, and a different number of slots puts it in a different row: a row that takes fewer slots than
    // the two numbers differ by is free of it in one run at least. What the row itself allocates is in every run.
    private static readonly int[] SlotsBefore = [0, 1021];

    private static void AssertNoMore(
        CarriedKind kind,
        IReadOnlyCollection<CarriedRow> rows,
        int allowance = FirstCallAllowance)
    {
        var classic = Measured(kind, rows, Harness.Classic, Enumerable.Min);
        var generated = Measured(kind, rows, source => Harness.Run(source), Enumerable.Max);

        Assert.NotEmpty(classic);
        Assert.Equal(classic.Select(row => row.Label), generated.Select(row => row.Label));
        // The whole list is the message: a collection assertion cuts a row before its bytes.
        var over = classic.Zip(generated)
            .Select((pair, at) => (Classic: pair.First, Generated: pair.Second, At: at))
            .Where(row => row.Generated.Steady > row.Classic.Steady
                || row.Generated.First > row.Classic.First + allowance)
            .Select(row => $"row {row.At} of {classic.Count}: System.Linq {row.Classic}, generated {row.Generated}")
            .ToList();
        Assert.True(over.Count == 0, string.Join(Environment.NewLine, over));
    }

    // The first call of a row is the least of its runs. A later call, which no step reaches, is the one of its runs
    // that the comparison is hardest on: the least of System.Linq, the most of the generated code.
    private static List<(string Label, long First, long Steady)> Measured(
        CarriedKind kind,
        IReadOnlyCollection<CarriedRow> rows,
        Func<string, HarnessResult> run,
        Func<IEnumerable<long>, long> later)
    {
        var runs = SlotsBefore.Select(slots => Read(run(CarriedPrograms.Measured(kind, rows, slots)))).ToList();
        Assert.All(runs, other => Assert.Equal(runs[0].Select(row => row.Label), other.Select(row => row.Label)));
        return
        [
            .. runs[0].Select((row, at) => (
                row.Label,
                runs.Min(other => other[at].First),
                later(runs.Select(other => other[at].Steady)))),
        ];
    }

    private static List<(string Label, long First, long Steady)> Read(HarnessResult result)
    {
        Assert.Empty(result.Diagnostics);
        Assert.Null(result.Failure);
        return
        [
            .. result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.Split('|'))
                .Select(parts => (parts[0], long.Parse(parts[1]), long.Parse(parts[2]))),
        ];
    }
}
