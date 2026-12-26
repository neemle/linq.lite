using Xunit;

namespace LinqLite.Integration.Tests;

// Over an empty array the size-optimised Where and Select are iterators, which raise their own messages (LINQ-568).
public sealed class EmptiedSizeOptMessageTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        foreach (var values in new[] { new int[0], new[] { 1, 2, 3 } })
        {
            var a = values;
            var list = new List<int>(values);
            T.Run("where", a, () => a.Where(x => x > 1).ElementAt(9));
            T.Run("where first", a, () => a.Where(x => x > 1).ElementAt(0));
            T.Run("where from end", a, () => a.Where(x => x > 1).ElementAt(^9));
            T.Run("select", a, () => a.Select(x => x + 1).ElementAt(9));
            T.Run("where skip", a, () => a.Where(x => x > 1).Skip(9).ElementAt(0));
            T.Run("take none select", a, () => a.Take(0).Select(x => x + 1).ElementAt(0));
            T.Run("take none where", a, () => a.Take(0).Where(x => x > 1).ElementAt(0));
            T.Run("skip take none select", a, () => a.Skip(1).Take(0).Select(x => x + 1).ElementAt(0));
            T.Run("range none select", a, () => a.Take(..0).Select(x => x + 1).ElementAt(0));
            T.Run("list take none where", a, () => list.Take(0).Where(x => x > 1).ElementAt(0));
            T.Run("select min", a, () => a.Select(x => x + 1).Where(x => x > 9).Min());
            T.Run("select max", a, () => a.Where(x => x > 9).Select(x => x + 1).Max());
            T.Run("take none max", a, () => a.Take(0).Select(x => x + 1).Max());
            T.Run("same take none", a, () => a.Take(0).ElementAt(0));
            T.Run("same where take none", a, () => a.Where(x => x > 1).Take(0).ElementAt(0));
        }

        static class T
        {
            public static void Run<R>(string label, int[] values, Func<R> go)
            {
                var shown = label + " [" + values.Length + "] = ";
                try { Console.WriteLine(shown + go()); }
                catch (Exception e)
                {
                    Console.WriteLine(shown + e.GetType().FullName + " | " + (e as ArgumentException)?.ParamName
                        + " | " + e.Message);
                }
            }
        }
        """;

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void ARaiseOverAnEmptiedArrayHasTheMessageOfSystemLinqUnderEitherLibrary(
        bool sizeOptimised,
        bool resourceKeys)
    {
        string[] modes = ["-p:UseSizeOptimizedLinq=" + sizeOptimised, "-p:UseSystemResourceKeys=" + resourceKeys];

        var classic = ConsumerBuild.Run(Program, [.. modes, "-p:LinqLiteEnabled=false"]);
        var generated = ConsumerBuild.Run(Program, [.. modes, "-p:LinqLiteEnabled=true"]);

        Assert.True(classic.ExitCode == 0, classic.BuildLog + classic.Output);
        Assert.True(generated.ExitCode == 0, generated.BuildLog + generated.Output);
        Assert.Empty(classic.GeneratedFiles);
        Assert.NotEmpty(generated.GeneratedFiles);
        Assert.Equal(
            Compared(classic.Output, sizeOptimised, resourceKeys),
            Compared(generated.Output, sizeOptimised, resourceKeys));
        Assert.Contains("System.ArgumentOutOfRangeException | index |", generated.Output, StringComparison.Ordinal);
    }

    // Under resource keys the indexer's own key is not copied: where the chain is the array, only its type counts.
    private static IEnumerable<string> Compared(string output, bool sizeOptimised, bool resourceKeys) => output
        .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
        .Select(line => resourceKeys && IndexedArray(line, sizeOptimised)
            ? line[..line.LastIndexOf(" | ", StringComparison.Ordinal)]
            : line);

    private static bool IndexedArray(string line, bool sizeOptimised) =>
        line.Contains("ArgumentOutOfRangeException", StringComparison.Ordinal)
        && (!sizeOptimised || line.StartsWith("same ", StringComparison.Ordinal));
}
