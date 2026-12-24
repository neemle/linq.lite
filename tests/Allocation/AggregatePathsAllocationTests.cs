using System.Globalization;
using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class AggregatePathsAllocationTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Diagnostics;
        using System.Linq;

        try { Enumerable.Aggregate(Enumerable.Where(new int[1], x => false), (a, b) => a); }
        catch (InvalidOperationException) { }

        @CALLS@

        static class Cost
        {
            public static void Compare(string name, Func<int> generated, Func<int> linq)
            {
                var ours = Of(generated);
                var theirs = Of(linq);
                var further = Of(() => linq());
                Console.WriteLine(name + "|" + ours.Bytes + "|" + theirs.Bytes + "|" + ours.Text + "|" + theirs.Text
                    + "|" + further.Bytes + "|" + ours.Frames + "|" + theirs.Kept);
            }

            // Kept is the frame count with the frame of Enumerable.Aggregate, counted also when it has jumped.
            private static (long Bytes, string Text, int Frames, int Kept) Of(Func<int> go)
            {
                var text = "answered";
                var least = long.MaxValue;
                var frames = 0;
                var kept = 0;
                for (var round = 0; round < 40; round++)
                {
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    Exception? caught = null;
                    var result = 0;
                    try { result = go(); }
                    catch (InvalidOperationException raised) { caught = raised; }
                    catch (ArgumentNullException raised) { caught = raised; }
                    var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                    if (round >= 20 && bytes < least) least = bytes;
                    if (caught is not null) text = caught.GetType().Name + " " + caught.Message;
                    else text = "answered " + result;
                    if (round >= 20 && caught is not null)
                    {
                        var trace = new StackTrace(caught);
                        var there = Array.Exists(trace.GetFrames(), frame =>
                            frame.GetMethod() is { Name: "Aggregate" } method
                            && method.DeclaringType == typeof(Enumerable));
                        frames = Math.Max(frames, trace.FrameCount);
                        kept = Math.Max(kept, trace.FrameCount + (there ? 0 : 1));
                    }
                }

                return (least, text, frames, kept);
            }
        }

        @CHAINS@
        """;

    private static readonly string[] Layouts = ["W", "S", "WS", "SW", "SS", "WW", "SWS", "WSWS"];

    [Theory]
    [InlineData(false, "-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData(true, "-p:Configuration=Debug", "-p:TieredCompilation=true")]
    [InlineData(false, "-p:Configuration=Release", "-p:TieredCompilation=false", "-p:UseSystemResourceKeys=true")]
    public void NoPathOfAnAggregateChainAllocatesMoreThanTheSameSystemLinqCallAndAnAnswerAllocatesNothing(
        bool unoptimised,
        params string[] properties)
    {
        var (source, sites) = Source();

        var result = AllocationConsumer.Run(source, properties);

        TestContext.Current.TestOutputHelper?.WriteLine(result.BuildLog + result.Output);
        Assert.Equal(0, result.ExitCode);
        Assert.NotEmpty(result.GeneratedFiles);
        var rows = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToArray();
        Assert.Equal(sites, rows.Length);
        Assert.Equal(0, rows.Count(row => row[4] != row[3]));
        var over = rows.Where(row => unoptimised && KeepsAFrame(row[0])
                ? Number(row[1]) > Number(row[5]) || Number(row[6]) > Number(row[7])
                : Number(row[1]) > Number(row[2]))
            .Select(row => string.Join(' ', row.Take(3).Concat(row.Skip(5))))
            .ToList();
        Assert.True(over.Count == 0, over.Count + " over:" + Environment.NewLine
            + string.Join(Environment.NewLine, over.Take(60)));
        var answered = rows.Where(row => row[3].StartsWith("answered", StringComparison.Ordinal)).ToList();
        Assert.NotEmpty(answered);
        var allocating = answered.Where(row => Number(row[1]) != 0).Select(row => row[0]).ToList();
        Assert.True(allocating.Count == 0, string.Join(Environment.NewLine, allocating.Take(60)));
    }

    // The known limitation the owner accepted on LINQ-302 (2026-12-24): in unoptimised code a throwing result selector
    // has one frame more than in System.Linq, which jumps into it, so bytes are read against System.Linq one method
    // further out. A trace of 5 frames costs what one of 6 costs, so the frames are bounded too: no more than
    // System.Linq with its Aggregate frame kept.
    private static bool KeepsAFrame(string name) => name.EndsWith("result selector throws", StringComparison.Ordinal);

    private static long Number(string text) => long.Parse(text, CultureInfo.InvariantCulture);

    private static IEnumerable<AggregateShape> Shapes() =>
        from form in AggregateShape.Forms
        from generic in new[] { false, true }
        from overList in new[] { false, true }
        from layout in Layouts
        from path in AggregatePath.All
        select new AggregateShape(form, layout, generic, overList, path) into shape
        where shape.Fits
        select shape;

    private static (string Source, int Sites) Source()
    {
        var calls = new StringBuilder();
        var chains = new StringBuilder();
        var index = 0;
        foreach (var shape in Shapes())
        {
            calls.Append("S" + index + ".Run(\"" + shape.Name + "\");\n");
            chains.Append(shape.Source(index++));
        }

        var source = Program
            .Replace("@CALLS@", calls.ToString(), StringComparison.Ordinal)
            .Replace("@CHAINS@", chains.ToString(), StringComparison.Ordinal);
        return (source, index);
    }
}
