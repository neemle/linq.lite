using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

// A site whose gate is open, on threads that have not used it: without a JIT the first call of a thread may plant the
// 24 bytes of its stripe's cell on top of its own miss, once; every later call allocates nothing, also after a
// compacting collection has moved the cells and their carriers. With a JIT no cell is ever planted.
public sealed class FarStripeAllocationTests
{
    private const int Cell = 24;

    private const string Program = """
        using System;
        using System.Linq;
        using System.Reflection;
        using System.Threading;

        int[] items = [1, 2, 3, 4, 5, 6, 7, 8];
        Func<int, bool> p = static x => x % 3 != 0;
        Func<Func<int, bool>, Func<int, bool>> go = static q => q;
        var right = true;
        for (var n = 0; n < 200; n++) right &= Sites.Held(items, p, go) == 6;

        var before = GC.GetAllocatedBytesForCurrentThread();
        right &= Sites.Other(items, p) == 6;
        Console.WriteLine("miss|" + (GC.GetAllocatedBytesForCurrentThread() - before));

        using (var inside = new ManualResetEventSlim())
        using (var release = new ManualResetEventSlim())
        {
            var held = 0;
            var holder = new Thread(() => held = Sites.Held(items, p, q =>
            {
                inside.Set();
                release.Wait();
                return q;
            }));
            holder.Start();
            inside.Wait();
            right &= Sites.Held(items, p, go) == 6;
            release.Set();
            holder.Join();
            right &= held == 6 && Sites.Held(items, p, go) == 6;
        }

        for (var n = 0; n < 16; n++)
        {
            var bytes = new long[4];
            var thread = new Thread(() =>
            {
                for (var call = 0; call < bytes.Length; call++)
                {
                    if (call == 3) GC.Collect(2, GCCollectionMode.Forced, true, true);
                    var start = GC.GetAllocatedBytesForCurrentThread();
                    var got = Sites.Held(items, p, go);
                    bytes[call] = GC.GetAllocatedBytesForCurrentThread() - start;
                    right &= got == 6;
                }
            });
            thread.Start();
            thread.Join();
            Console.WriteLine("thread|" + string.Join('|', bytes));
        }

        var flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        var types = typeof(Sites).Assembly.GetTypes();
        var tags = types.Where(type => type.IsValueType && type.Name.Contains("__Tag")).ToArray();
        var planted = 0;
        var open = 0;
        foreach (var type in types)
        {
            if (type.Name.StartsWith("Far") && type.IsGenericTypeDefinition)
                foreach (var tag in tags.Where(tag => tag.Namespace == type.Namespace))
                    foreach (var field in type.MakeGenericType(tag).GetFields(flags))
                        if ((nint)field.GetValue(null)! != 0) planted++;

            if (type.IsGenericTypeDefinition) continue;
            foreach (var field in type.GetFields(flags))
                if (field.Name.StartsWith("s_mark") && (int)field.GetValue(null)! == int.MinValue) open++;
        }

        Console.WriteLine("open|" + open);
        Console.WriteLine("planted|" + planted);
        Console.WriteLine("right|" + right);

        static class Sites
        {
            // The carrier is out from the first link to the terminal, and its argument is read in between.
            public static int Held(int[] a, Func<int, bool> p, Func<Func<int, bool>, Func<int, bool>> hold) =>
                a.Where(p).Count(hold(p));

            public static int Other(int[] a, Func<int, bool> p) => a.Where(p).Any() ? 6 : 0;
        }
        """;

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheFirstCallOfAThreadOnAWideSiteAllocatesItsMissAndOneCellAndNothingAfterIt(bool dynamicCode)
    {
        var result = AllocationConsumer.Run(Program, "-p:Configuration=Release", "-p:TieredCompilation=false",
            "-p:DynamicCodeSupport=" + (dynamicCode ? "true" : "false"));

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        TestContext.Current.TestOutputHelper?.WriteLine(result.Output);
        var rows = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|')).ToArray();
        Assert.Equal("True", Single(rows, "right"));
        Assert.Equal("1", Single(rows, "open"));
        var planted = int.Parse(Single(rows, "planted"), CultureInfo.InvariantCulture);
        Assert.True(dynamicCode ? planted == 0 : planted is > 0 and <= 8, result.Output);
        var most = long.Parse(Single(rows, "miss"), CultureInfo.InvariantCulture) + (dynamicCode ? 0 : Cell);
        var threads = rows.Where(row => row[0] == "thread").ToArray();
        Assert.Equal(16, threads.Length);
        var firsts = threads.Select(row => long.Parse(row[1], CultureInfo.InvariantCulture));
        Assert.All(firsts, first => Assert.True(first <= most, result.Output));
        Assert.All(threads, row => Assert.Equal(["0", "0", "0"], row[2..]));
    }

    private static string Single(string[][] rows, string name) => Assert.Single(rows, row => row[0] == name)[1];
}
