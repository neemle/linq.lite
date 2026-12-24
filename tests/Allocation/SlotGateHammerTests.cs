using System.Globalization;
using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

// Threads start on a site whose gate is closed: the answers and the bytes per chain are System.Linq's or less, and
// the gate is open when they end. Every form and thread count has a call site of its own.
public sealed class SlotGateHammerTests
{
    private static readonly int[] Threads = [2, 4, 8];

    private static readonly (string Name, string Fluent, string Nested, bool Generic)[] Forms =
    [
        ("closed", "a.Where(p).Select(f).Sum()",
            "Enumerable.Sum(Enumerable.Select(Enumerable.Where(a, p), f))", false),
        ("shared generic", "a.Where(p).Where(p).Count()",
            "Enumerable.Count(Enumerable.Where(Enumerable.Where(a, p), p))", true),
        ("per-site generic", "a.Select(f).Contains(a[^1])",
            "Enumerable.Contains(Enumerable.Select(a, f), a[^1])", true),
    ];

    private const string Program = """
        using System;
        using System.Globalization;
        using System.Linq;
        using System.Reflection;
        using System.Threading;

        int[] items = [1, 2, 3, 4, 5, 6, 7, 8];
        Func<int, bool> p = static x => Hammer.Slow(x) % 3 != 0;
        Func<int, int> f = static x => Hammer.Slow(x) + 1;
        @CALLS@

        static class Hammer
        {
            private const int Iterations = 20000;

            // The gate opens on an overlap of two threads, and one round may be scheduled without any.
            private const int Rounds = 100;

            public static int Slow(int x)
            {
                var value = x;
                for (var i = 0; i < 20; i++) value = (value * 31 + i) % 1009;
                return value < 0 ? -1 : x;
            }

            public static void Row(string name, int threads, Func<object> generated, Func<object> linq)
            {
                var expected = linq();
                var closed = Open();
                var same = Equals(expected, generated()) && Open() == closed;
                var ours = Run(generated, expected, threads, ref same);
                for (var round = 1; round < Rounds && Open() == closed; round++)
                    ours = Math.Max(ours, Run(generated, expected, threads, ref same));
                var opened = Open() > closed;
                var theirs = Run(linq, expected, threads, ref same);
                Console.WriteLine(string.Join('|', name + " " + threads, same, opened,
                    ours.ToString("F3", CultureInfo.InvariantCulture),
                    theirs.ToString("F3", CultureInfo.InvariantCulture)));
            }

            private static double Run(Func<object> body, object expected, int threads, ref bool same)
            {
                using var start = new Barrier(threads);
                var bytes = new long[threads];
                var wrong = 0;
                var workers = new Thread[threads];
                for (var t = 0; t < threads; t++)
                {
                    var index = t;
                    workers[t] = new Thread(() =>
                    {
                        start.SignalAndWait();
                        var before = GC.GetAllocatedBytesForCurrentThread();
                        for (var i = 0; i < Iterations; i++)
                            if (!Equals(expected, body())) Interlocked.Increment(ref wrong);
                        bytes[index] = GC.GetAllocatedBytesForCurrentThread() - before;
                    });
                    workers[t].Start();
                }

                foreach (var worker in workers) worker.Join();
                same &= wrong == 0;
                return bytes.Sum() / (double)(Iterations * threads);
            }

            private static int Open()
            {
                var flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                var open = 0;
                foreach (var type in typeof(Hammer).Assembly.GetTypes())
                {
                    var closed = type;
                    if (type.IsGenericTypeDefinition)
                    {
                        var arguments = new Type[type.GetGenericArguments().Length];
                        Array.Fill(arguments, typeof(int));
                        closed = type.MakeGenericType(arguments);
                    }

                    foreach (var field in closed.GetFields(flags))
                        if (field.Name.StartsWith("s_mark") && (int)field.GetValue(null)! == int.MinValue) open++;
                }

                return open;
            }
        }

        """;

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AHammerOnAClosedGateOpensItAndAllocatesNoMoreThanSystemLinq(bool dynamicCode)
    {
        var result = AllocationConsumer.Run(Source(), "-p:Configuration=Release", "-p:TieredCompilation=false",
            "-p:DynamicCodeSupport=" + (dynamicCode ? "true" : "false"));

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        TestContext.Current.TestOutputHelper?.WriteLine(result.Output);
        var rows = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|')).ToArray();
        Assert.Equal(Forms.Length * Threads.Length, rows.Length);
        var failed = rows.Where(row => row[1] != "True" || row[2] != "True" || Bytes(row[3]) > Bytes(row[4]))
            .Select(row => string.Join('|', row));
        Assert.True(!failed.Any(), string.Join(Environment.NewLine, failed));
    }

    private static string Source()
    {
        var calls = new StringBuilder();
        var sites = new StringBuilder();
        foreach (var (name, fluent, nested, generic) in Forms)
        {
            foreach (var threads in Threads)
            {
                var type = "Place" + sites.Length;
                calls.Append("Hammer.Row(\"" + name + "\", " + threads + ", () => " + type + ".Ours(items, p, f), "
                    + "() => " + type + ".Theirs(items, p, f));\n");
                sites.Append("static class " + type + "\n{\n" + Method("Ours", fluent, generic)
                    + Method("Theirs", nested, generic) + "}\n\n");
            }
        }

        return Program.Replace("@CALLS@", calls.ToString(), StringComparison.Ordinal) + sites;
    }

    private static string Method(string name, string body, bool generic)
    {
        var item = generic ? "T" : "int";
        return "    public static object " + name + (generic ? "<T>" : string.Empty) + "(" + item + "[] a, Func<" + item
            + ", bool> p, Func<" + item + ", " + item + "> f) => " + body + ";\n";
    }

    private static double Bytes(string text) => double.Parse(text, CultureInfo.InvariantCulture);
}
