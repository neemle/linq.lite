using Microsoft.CodeAnalysis;

namespace LinqLite.Integration.Tests;

// The values the chains of one seed run over: the sizes 0, 1, 8 and 100, the other sequence's values and the
// optimisation level the programs are built at.
internal sealed record RandomChainInput(int[][] Sources, int[] Second, OptimizationLevel Level)
{
    public static readonly int[] Sizes = [0, 1, 8, 100];

    // The size and the lambda call that throws, for the runs beside the four that throw nowhere.
    public static readonly (int Source, int At)[] Throwing = [(2, 1), (2, 3), (3, 7)];

    public static RandomChainInput Draw(int seed)
    {
        var random = new Random(unchecked(seed * 7919));
        var wide = random.Next(5) == 0;
        var sources = new int[Sizes.Length][];
        for (var i = 0; i < Sizes.Length; i++)
        {
            sources[i] = Values(random, Sizes[i], wide);
        }

        var second = Values(random, new[] { 0, 1, 3, 8 }[random.Next(4)], wide: false);
        return new RandomChainInput(sources, second,
            seed % 4 == 0 ? OptimizationLevel.Debug : OptimizationLevel.Release);
    }

    // A wide seed holds values at the ends of int, so that sums overflow.
    private static int[] Values(Random random, int length, bool wide)
    {
        var values = new int[length];
        for (var i = 0; i < length; i++)
        {
            values[i] = wide && random.Next(6) == 0
                ? (random.Next(2) == 0 ? int.MaxValue : int.MinValue)
                : random.Next(-4, 10);
        }

        return values;
    }
}
