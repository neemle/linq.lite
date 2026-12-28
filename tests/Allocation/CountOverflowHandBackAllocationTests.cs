// Bytes of the Count that an item pushes past int behind a Concat, handed back to System.Linq, a process per side.
using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class CountOverflowHandBackAllocationTests
{
    private const long Holder = 48;

    // The call handed back stands behind the interceptor, which unoptimised code never inlines: one frame more than
    // System.Linq's own call at the least. Here that is a fourth frame under the catch, and a stack trace of four
    // frames takes 296 bytes more than one of three (528 and 824 bytes for an OverflowException at those depths).
    private const long FourthFrame = 296;

    private const string Skipped = "skipped";

    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Diagnostics;
        using System.Linq;

        if (args.Length == 0)
        {
            if (GC.GetGCMemoryInfo().TotalAvailableMemoryBytes < 4L << 30)
            {
                Console.WriteLine("skipped");
                return;
            }

            foreach (var chain in new[] { "append", "prepend" })
            {
                foreach (var side in new[] { "generated", "linq" })
                {
                    for (var process = 0; process < @PROCESSES@; process++)
                    {
                        Driver.Start(chain, side);
                    }
                }
            }

            return;
        }

        var big = new byte[Array.MaxLength];
        var small = new byte[int.MaxValue - Array.MaxLength];
        Func<byte[], byte[], int> count = (args[0], args[1]) switch
        {
            ("append", "generated") => Chains.Appended,
            ("append", _) => Chains.AppendedLinq,
            (_, "generated") => Chains.Prepended,
            _ => Chains.PrependedLinq,
        };
        var (first, outcome) = Cost.Of(count, big, small);
        var (next, nextOutcome) = Cost.Of(count, big, small);
        Console.WriteLine(string.Join('|', args[0] + " " + args[1], first, next, outcome, nextOutcome));

        static class Chains
        {
            public static int Appended(byte[] big, byte[] small) => big.Concat(small).Append((byte)1).Count();

            public static int AppendedLinq(byte[] big, byte[] small) =>
                Enumerable.Count(Enumerable.Append(Enumerable.Concat(big, small), (byte)1));

            public static int Prepended(byte[] big, byte[] small) => big.Concat(small).Prepend((byte)1).Count();

            public static int PrependedLinq(byte[] big, byte[] small) =>
                Enumerable.Count(Enumerable.Prepend(Enumerable.Concat(big, small), (byte)1));
        }

        static class Cost
        {
            public static (long Bytes, string Outcome) Of(Func<byte[], byte[], int> count, byte[] big, byte[] small)
            {
                var answer = 0;
                Exception? raised = null;
                var before = GC.GetAllocatedBytesForCurrentThread();
                try { answer = count(big, small); }
                catch (Exception thrown) { raised = thrown; }
                var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                return (bytes, raised is null ? answer.ToString() : raised.GetType().Name);
            }
        }

        static class Driver
        {
            public static void Start(string chain, string side)
            {
                var start = new ProcessStartInfo(Environment.ProcessPath!) { RedirectStandardOutput = true };
                start.ArgumentList.Add(typeof(Driver).Assembly.Location);
                start.ArgumentList.Add(chain);
                start.ArgumentList.Add(side);
                using var child = Process.Start(start)!;
                var text = child.StandardOutput.ReadToEnd();
                child.WaitForExit();
                var failed = "FAILED|" + chain + " " + side + "|" + child.ExitCode + "\n";
                Console.Write(child.ExitCode == 0 ? text : failed);
            }
        }
        """;

    [Theory]
    [InlineData("-p:Configuration=Release")]
    [InlineData("-p:Configuration=Debug")]
    public void TheHandBackOfACountPastIntAllocatesOneHolderAboveSystemLinqOnceAndThenAsSystemLinq(
        string configuration)
    {
        var program = Program.Replace(
            "@PROCESSES@",
            FreshRuns.Processes.ToString(CultureInfo.InvariantCulture),
            StringComparison.Ordinal);

        var result = AllocationConsumer.Run(program, configuration, "-p:TieredCompilation=false");

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.Equal(6, result.GeneratedFiles.Sum(text => text.Split("[InterceptsLocation(").Length - 1));
        var lines = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToArray();
        Assert.SkipWhen(lines is [[Skipped]], "under 4 GB of memory");
        Assert.DoesNotContain(lines, parts => parts[0] == "FAILED");
        Assert.Equal(4 * FreshRuns.Processes, lines.Length);
        var report = string.Join(Environment.NewLine, lines.Select(parts => string.Join('|', parts)));
        TestContext.Current.TestOutputHelper?.WriteLine(report);
        var rows = lines.GroupBy(parts => parts[0]).ToDictionary(
            row => row.Key,
            row => (First: row.Min(parts => Bytes(parts[1])), Next: row.Min(parts => Bytes(parts[2])),
                Outcomes: string.Join(' ', row.Select(parts => parts[3] + " " + parts[4]).Distinct())));
        foreach (var chain in new[] { "append", "prepend" })
        {
            var generated = rows[chain + " generated"];
            var linq = rows[chain + " linq"];
            Assert.Equal(linq.Outcomes, generated.Outcomes);
            var raised = linq.Outcomes.Contains("Exception", StringComparison.Ordinal);
            var trace = raised && configuration.EndsWith("Debug", StringComparison.Ordinal) ? FourthFrame : 0;
            Assert.True(generated.First <= linq.First + Holder + trace, report);
            Assert.True(generated.Next == linq.Next + trace, report);
        }
    }

    private static long Bytes(string text) => long.Parse(text, CultureInfo.InvariantCulture);
}
