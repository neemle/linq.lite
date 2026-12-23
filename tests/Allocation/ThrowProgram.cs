using System.Globalization;
using System.Text;

namespace LinqLite.Integration.Tests;

// The consumer program of ThrowComparison. It is built once and, run with no argument, starts two processes of itself
// for every row. In one the generated chain throws first and then both throw at every catch depth, System.Linq being
// read before and after the chain; in the other System.Linq throws first, so both first throws are of a fresh process.
// Where the two System.Linq readings of a depth differ, the runtime has recompiled it, and the row runs again.
internal static class ThrowProgram
{
    public const int Depths = 17;

    private const string Template = """
        using System;
        using System.Collections.Generic;
        using System.Diagnostics;
        using System.Linq;
        using System.Runtime.CompilerServices;
        using System.Text;
        using System.Threading.Tasks;

        if (args.Length == 0)
        {
            Driver.Run(@ROWS@);
            return 0;
        }

        return Reader.Run(int.Parse(args[0]), args[1]);

        record struct Reading(long Bytes, int Frames, string Outcome)
        {
            public override string ToString() => Bytes + "|" + Frames + "|" + Outcome;
        }

        sealed record Probe(Action Generated, Action Linq);

        static class Calls
        {
            private static readonly int[] Hits = new int[16];

            public static long Log { get; private set; }

            public static void Reset()
            {
                Log = 0;
                Array.Clear(Hits);
            }

            public static int Hit(int lambda)
            {
                Log = unchecked(Log * 31 + lambda + 1);
                return ++Hits[lambda];
            }
        }

        static class Deep
        {
            private static int s_returned;

            [MethodImpl(MethodImplOptions.NoInlining)]
            public static void Run(Action go, int depth)
            {
                if (depth == 0) go();
                else Run(go, depth - 1);
                s_returned++;
            }
        }

        static class Reader
        {
            public const int Moved = 3;

            public static int Run(int row, string side)
            {
                var probe = Rows.Make(row);
                if (side == "linq")
                {
                    Console.WriteLine("F|" + row + "|linq|" + Read(probe.Linq, 0));
                    return 0;
                }

                var lines = new StringBuilder("F|" + row + "|generated|" + Read(probe.Generated, 0) + "\n");
                _ = Read(probe.Linq, 0);
                _ = Read(probe.Generated, 0);
                for (var depth = 0; depth < @DEPTHS@; depth++)
                {
                    var before = Read(probe.Linq, depth);
                    var generated = Read(probe.Generated, depth);
                    if (Read(probe.Linq, depth) != before) return Moved;
                    lines.Append("L|" + row + "|" + depth + "|" + generated + "|" + before + "\n");
                }

                Console.Write(lines);
                return 0;
            }

            private static Reading Read(Action go, int depth)
            {
                Calls.Reset();
                Exception? caught = null;
                var before = GC.GetAllocatedBytesForCurrentThread();
                try { Deep.Run(go, depth); }
                catch (Exception raised) { caught = raised; }
                var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                if (caught is null) return new Reading(bytes, 0, "answered");
                var outcome = caught.GetType().Name + " " + (caught as ArgumentException)?.ParamName + " " + Calls.Log;
                return new Reading(bytes, new StackTrace(caught).FrameCount, outcome);
            }
        }

        static class Driver
        {
            private const int Attempts = 5;

            public static void Run(int rows)
            {
                var lines = new string[rows * 2];
                var workers = new ParallelOptions { MaxDegreeOfParallelism = Math.Min(4, Environment.ProcessorCount) };
                Parallel.For(0, lines.Length, workers, item =>
                    lines[item] = Started(item / 2, item % 2 == 0 ? "generated" : "linq"));
                foreach (var line in lines) Console.Write(line);
            }

            private static string Started(int row, string side)
            {
                for (var attempt = 1; ; attempt++)
                {
                    var start = new ProcessStartInfo(Environment.ProcessPath!) { RedirectStandardOutput = true };
                    start.ArgumentList.Add(typeof(Driver).Assembly.Location);
                    start.ArgumentList.Add(row.ToString());
                    start.ArgumentList.Add(side);
                    using var child = Process.Start(start)!;
                    var text = child.StandardOutput.ReadToEnd();
                    child.WaitForExit();
                    if (child.ExitCode == 0) return text;
                    if (child.ExitCode != Reader.Moved || attempt == Attempts)
                    {
                        return "FAILED|" + row + "|" + side + "|" + child.ExitCode + "\n";
                    }
                }
            }
        }

        static class Rows
        {
            public static Probe Make(int row) => row switch
            {
        @CASES@
                _ => throw new ArgumentOutOfRangeException(nameof(row)),
            };
        }

        @ROWTYPES@
        """;

    public static string Source(IReadOnlyList<ThrowRow> rows)
    {
        var cases = new StringBuilder();
        var types = new StringBuilder();
        for (var index = 0; index < rows.Count; index++)
        {
            cases.Append("        " + index + " => Row" + index + ".Make(),\n");
            types.Append("static class Row" + index + "\n{\n" + rows[index].Members + "}\n\n");
        }

        return Template
            .Replace("@ROWS@", rows.Count.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("@DEPTHS@", Depths.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("@CASES@", cases.ToString(), StringComparison.Ordinal)
            .Replace("@ROWTYPES@", types.ToString(), StringComparison.Ordinal);
    }
}
