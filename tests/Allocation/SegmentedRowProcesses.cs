using System.Globalization;
using System.Text;

namespace LinqLite.Integration.Tests;

// A row of SegmentedToListTests is measured in a process of its own. The consumer is built once; run with no
// argument, its program starts itself FreshProcesses times for every row with the row index as the argument, and a
// started process first runs one unmeasured primer row of the same shape on types of its own (the next row, the
// previous one for the last row of a block of rows of one shape) and then the measured row, and prints only the line of the measured row. A growth
// event of the runtime that lands on a row therefore lands on the primer, and a row is never measured after
// another measured row of the same process. A row that reads ArrayPool is measured with no collection: a
// generation 2 collection trims the pool on a loaded machine, so one side's allocations would empty the pool the
// other side is measured against.
internal static class SegmentedRowProcesses
{
    public const int FreshProcesses = 3;

    private const string Main = """
        using System;
        using System.Collections.Generic;
        using System.Diagnostics;
        using System.Linq;

        if (args.Length == 0)
        {
            Driver.Run(@ROWS@, @PROCESSES@);
            return;
        }

        var index = int.Parse(args[0]);
        Rows.Run((index + 1) % @BLOCK@ != 0 && index + 1 < @ROWS@ ? index + 1 : index - 1, false);
        var pooled = @POOLED@ && GC.TryStartNoGCRegion(160_000_000L);
        GC.WaitForPendingFinalizers();
        Rows.Run(index, true);
        if (pooled && System.Runtime.GCSettings.LatencyMode == System.Runtime.GCLatencyMode.NoGCRegion)
        {
            GC.EndNoGCRegion();
        }

        static class Driver
        {
            public static void Run(int rows, int processes)
            {
                var program = typeof(Driver).Assembly.Location;
                for (var row = 0; row < rows; row++)
                {
                    for (var process = 0; process < processes; process++)
                    {
                        var start = new ProcessStartInfo(Environment.ProcessPath!) { RedirectStandardOutput = true };
                        start.ArgumentList.Add(program);
                        start.ArgumentList.Add(row.ToString());
                        using var child = Process.Start(start)!;
                        var text = child.StandardOutput.ReadToEnd();
                        child.WaitForExit();
                        Console.Write(child.ExitCode == 0 ? text : "FAILED|" + row + "|" + child.ExitCode + "\n");
                    }
                }
            }
        }

        static class Cost
        {
            public static long Of(Action go)
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                go();
                return GC.GetAllocatedBytesForCurrentThread() - before;
            }
        }

        static class Rows
        {
            static readonly string[] Names = { @NAMES@ };

            public static void Run(int index, bool print)
            {
                switch (index)
                {
        @CASES@
                }
            }
        }

        @ROWTYPES@
        """;

    public static string Program(
        IReadOnlyList<string> names,
        IReadOnlyList<string> rowTypes,
        bool pooled = false,
        int block = int.MaxValue)
    {
        var cases = new StringBuilder();
        for (var index = 0; index < names.Count; index++)
        {
            cases.Append("            case " + index + ": Row" + index + ".Run(Names[" + index + "], print); break;\n");
        }

        return Main
            .Replace("@BLOCK@", block.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("@POOLED@", pooled ? "true" : "false", StringComparison.Ordinal)
            .Replace("@ROWS@", names.Count.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("@PROCESSES@", FreshProcesses.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("@NAMES@", string.Join(", ", names.Select(name => "\"" + name + "\"")), StringComparison.Ordinal)
            .Replace("@CASES@", cases.ToString(), StringComparison.Ordinal)
            .Replace("@ROWTYPES@", string.Concat(rowTypes), StringComparison.Ordinal);
    }
}
