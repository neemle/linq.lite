using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

// Count after Append or Prepend over a List<T> subclass whose ICollection<T>.Count throws. Each operation, side and
// catch depth is read in a process of its own: the first throw of the process, then the least of the later ones. The
// consumer is built once per configuration.
public sealed class WrapperForeignFirstThrowAllocationTests
{
    private const int Depths = 33;

    private const string Generated = "generated";

    private const string Linq = "linq";

    private static readonly string[] Operations = ["Append", "Prepend"];

    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Diagnostics;
        using System.Linq;
        using System.Runtime.CompilerServices;

        if (args.Length == 0)
        {
            foreach (var operation in new[] { "Append", "Prepend" })
            {
                foreach (var side in new[] { "generated", "linq" })
                {
                    for (var depth = 0; depth < @DEPTHS@; depth++)
                    {
                        for (var process = 0; process < @PROCESSES@; process++)
                        {
                            Driver.Start(operation, side, depth.ToString());
                        }
                    }
                }
            }

            return;
        }

        List<int> values = new Foreign { 1, 2 };
        var append = args[0] == "Append";
        var fluent = args[1] == "generated";
        var at = int.Parse(args[2]);
        var first = Probe.Cost(values, at, append, fluent);
        for (var warm = 0; warm < 32; warm++) Probe.Cost(values, at, append, fluent);
        var later = long.MaxValue;
        for (var round = 0; round < 32; round++) later = Math.Min(later, Probe.Cost(values, at, append, fluent));
        Console.WriteLine(string.Join('|', args[0] + " " + args[1] + " " + args[2], first, later));

        sealed class Foreign : List<int>, ICollection<int>
        {
            int ICollection<int>.Count => throw new InvalidOperationException();
        }

        static class Driver
        {
            public static void Start(string operation, string side, string depth)
            {
                var start = new ProcessStartInfo(Environment.ProcessPath!) { RedirectStandardOutput = true };
                start.ArgumentList.Add(typeof(Driver).Assembly.Location);
                start.ArgumentList.Add(operation);
                start.ArgumentList.Add(side);
                start.ArgumentList.Add(depth);
                using var child = Process.Start(start)!;
                var text = child.StandardOutput.ReadToEnd();
                child.WaitForExit();
                var failed = "FAILED|" + operation + " " + side + " " + depth + "|" + child.ExitCode + "\n";
                Console.Write(child.ExitCode == 0 ? text : failed);
            }
        }

        static class Probe
        {
            public static long Cost(List<int> values, int depth, bool append, bool fluent)
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                Run(values, depth, append, fluent);
                return GC.GetAllocatedBytesForCurrentThread() - before;
            }

            [MethodImpl(MethodImplOptions.NoInlining)]
            private static void Run(List<int> values, int depth, bool append, bool fluent)
            {
                try
                {
                    if (append) Appended(values, depth, fluent);
                    else Prepended(values, depth, fluent);
                }
                catch (InvalidOperationException)
                {
                    return;
                }

                throw new Exception("Expected Count to throw");
            }

            [MethodImpl(MethodImplOptions.NoInlining)]
            private static int Appended(List<int> values, int depth, bool fluent)
            {
                if (depth != 0) return Appended(values, depth - 1, fluent) + 1;
                return fluent ? values.Append(3).Count() : Enumerable.Count(Enumerable.Append(values, 3));
            }

            [MethodImpl(MethodImplOptions.NoInlining)]
            private static int Prepended(List<int> values, int depth, bool fluent)
            {
                if (depth != 0) return Prepended(values, depth - 1, fluent) + 1;
                return fluent ? values.Prepend(3).Count() : Enumerable.Count(Enumerable.Prepend(values, 3));
            }
        }
        """;

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=true")]
    [InlineData("-p:Configuration=Debug", "-p:TieredCompilation=true")]
    public void AThrowingSubclassCountCostsNoMoreThanSystemLinqFromTheFirstThrowOn(
        string configuration,
        string tiering)
    {
        var source = Program
            .Replace("@DEPTHS@", Depths.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace(
                "@PROCESSES@",
                SegmentedRowProcesses.FreshProcesses.ToString(CultureInfo.InvariantCulture),
                StringComparison.Ordinal);

        var result = AllocationConsumer.Run(source, configuration, tiering);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.NotEmpty(result.GeneratedFiles);
        TestContext.Current.TestOutputHelper?.WriteLine(result.Output);
        var lines = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToArray();
        Assert.DoesNotContain(lines, parts => parts[0] == "FAILED");
        Assert.Equal(Operations.Length * 2 * Depths * SegmentedRowProcesses.FreshProcesses, lines.Length);
        var least = lines.GroupBy(parts => parts[0]).ToDictionary(
            row => row.Key,
            row => (First: row.Min(parts => Bytes(parts[1])), Later: row.Min(parts => Bytes(parts[2]))));
        var over = new List<string>();
        foreach (var operation in Operations)
        {
            for (var depth = 0; depth < Depths; depth++)
            {
                var generated = least[operation + " " + Generated + " " + depth];
                var linq = least[operation + " " + Linq + " " + depth];
                if (generated.First > linq.First || generated.Later > linq.Later)
                {
                    over.Add(operation + " depth " + depth + " first " + generated.First + "/" + linq.First
                        + ", later " + generated.Later + "/" + linq.Later);
                }
            }
        }

        Assert.True(over.Count == 0, over.Count + " over: " + string.Join(Environment.NewLine, over));
    }

    private static long Bytes(string text) => long.Parse(text, CultureInfo.InvariantCulture);
}
