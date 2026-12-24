using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

// A second selector that throws abandons the first carrier at every call, so that carrier must not hold the cursor.
public sealed class SteppedThrowingArgumentTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Runtime.CompilerServices;

        ROOT items = [1, 2, 3];
        Func<int, int> select = static x => x;
        Func<int, int, int> fold = static (a, b) => a + b;

        _ = Probe.Measure(items, select, fold, false);
        var generated = Probe.Measure(items, select, fold, true);
        var classic = Probe.Measure(items, select, fold, false);
        Console.WriteLine(generated + "|" + classic);

        static class Probe
        {
            private static long s_start;
            private static long s_atSelector;

            [MethodImpl(MethodImplOptions.NoInlining)]
            public static long Measure(ROOT items, Func<int, int> select, Func<int, int, int> fold, bool generated)
            {
                s_start = GC.GetAllocatedBytesForCurrentThread();
                try
                {
                    if (generated) _ = Generated(items, select, 0, fold);
                    else _ = Classic(items, select, 0, fold);
                }
                catch (InvalidOperationException) { }

                return s_atSelector;
            }

            [MethodImpl(MethodImplOptions.NoInlining)]
            private static TAcc Generated<TAcc>(
                ROOT items, Func<int, int> select, TAcc seed, Func<TAcc, int, TAcc> fold) =>
                items.Select(select).Select(Thrown()).Aggregate(seed, fold);

            [MethodImpl(MethodImplOptions.NoInlining)]
            private static TAcc Classic<TAcc>(
                ROOT items, Func<int, int> select, TAcc seed, Func<TAcc, int, TAcc> fold) =>
                Enumerable.Aggregate(Enumerable.Select(Enumerable.Select(items, select), Thrown()), seed, fold);

            [MethodImpl(MethodImplOptions.NoInlining)]
            private static Func<int, int> Thrown()
            {
                s_atSelector = GC.GetAllocatedBytesForCurrentThread() - s_start;
                throw new InvalidOperationException();
            }
        }
        """;

    [Theory]
    [InlineData("int[]")]
    [InlineData("List<int>")]
    public void ALaterArgumentThatThrowsFindsNoMoreBytesTakenThanBySystemLinq(string root)
    {
        var result = AllocationConsumer.Run(
            Program.Replace("ROOT", root, StringComparison.Ordinal),
            "-p:Configuration=Release",
            "-p:TieredCompilation=false",
            "-p:TieredPGO=false");

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.Contains(result.GeneratedFiles, text => text.Contains(" class Stepped<", StringComparison.Ordinal));
        var bytes = result.Output.Trim().Split('|')
            .Select(text => long.Parse(text, CultureInfo.InvariantCulture))
            .ToArray();
        Assert.True(bytes[0] <= bytes[1], "generated/System.Linq bytes before the throw: " + result.Output);
    }
}
