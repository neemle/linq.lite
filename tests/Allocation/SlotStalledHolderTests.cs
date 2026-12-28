using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

// One thread stands between two links of a site while another thread completes three calls of that site: no single
// call of either thread may allocate more than the same call of System.Linq in the same pattern.
public sealed class SlotStalledHolderTests
{
    private const int Calls = 6;

    private const string Program = """
        using System;
        using System.Linq;
        using System.Threading;

        TYPE[] items = [ITEMS];
        Func<TYPE, bool> all = static x => true;
        Func<TYPE, TYPE> same = static x => x;
        Stall.Rows("least", (a, p, f, hold) => Sites.Least(a, p, hold), (a, p, f, hold) => Linq.Least(a, p, hold),
            items, all, same);
        Stall.Rows("longest", Sites.Longest, Linq.Longest, items, all, same);
        Stall.Rows("open least", (a, p, f, hold) => Sites.OpenLeast(a, p, hold),
            (a, p, f, hold) => Linq.Least(a, p, hold), items, all, same);
        Stall.Rows("open longest", Sites.OpenLongest, Linq.Longest, items, all, same);

        delegate object Site(TYPE[] items, Func<TYPE, bool> all, Func<TYPE, TYPE> same, Func<int> hold);

        static class Stall
        {
            private const int Rounds = 6;
            private static bool s_inside;
            private static bool s_go;

            public static void Rows(
                string name, Site generated, Site linq, TYPE[] items, Func<TYPE, bool> all, Func<TYPE, TYPE> same)
            {
                var ours = Most(generated, items, all, same);
                var theirs = Most(linq, items, all, same);
                for (var call = 0; call < ours.Bytes.Length; call++)
                    Console.WriteLine(string.Join('|', name + " call " + call,
                        ours.Bytes[call], theirs.Bytes[call], ours.Answers == theirs.Answers));
            }

            private static (long[] Bytes, string Answers) Most(
                Site site, TYPE[] items, Func<TYPE, bool> all, Func<TYPE, TYPE> same)
            {
                var most = new long[6];
                var answers = string.Empty;
                for (var round = 0; round < Rounds; round++)
                {
                    var bytes = new long[6];
                    var results = new object[6];
                    Volatile.Write(ref s_inside, false);
                    Volatile.Write(ref s_go, false);
                    var holder = new Thread(() => Call(0, Wait));
                    holder.Start();
                    while (!Volatile.Read(ref s_inside)) Thread.Sleep(1);
                    for (var call = 1; call <= 3; call++) Call(call, Pass);
                    Volatile.Write(ref s_go, true);
                    holder.Join();
                    for (var call = 4; call <= 5; call++) Call(call, Pass);
                    answers += string.Join(",", results) + ";";
                    for (var call = 0; call < most.Length && round > 0; call++)
                        most[call] = Math.Max(most[call], bytes[call]);

                    void Call(int at, Func<int> hold)
                    {
                        var before = GC.GetAllocatedBytesForCurrentThread();
                        var result = site(items, all, same, hold);
                        bytes[at] = GC.GetAllocatedBytesForCurrentThread() - before;
                        results[at] = result;
                    }
                }

                return (most, answers);
            }

            private static int Pass() => 1;

            private static int Wait()
            {
                Volatile.Write(ref s_inside, true);
                while (!Volatile.Read(ref s_go)) Thread.Sleep(1);
                return 1;
            }

            public static Func<T, bool> Held<T>(Func<T, bool> predicate, Func<int> hold)
            {
                hold();
                return predicate;
            }
        }

        static class Sites
        {
            public static object Least(TYPE[] a, Func<TYPE, bool> p, Func<int> hold) =>
                a.Where(p).ElementAt(hold());

            public static object Longest(TYPE[] a, Func<TYPE, bool> p, Func<TYPE, TYPE> f, Func<int> hold) =>
                a.Where(p).Where(Stall.Held(p, hold)).Where(p).Where(p).Select(f).Where(p).ElementAt(1);

            public static object OpenLeast<T>(T[] a, Func<T, bool> p, Func<int> hold) where T : notnull =>
                a.Where(p).ElementAt(hold());

            public static object OpenLongest<T>(T[] a, Func<T, bool> p, Func<T, T> f, Func<int> hold)
                where T : notnull =>
                a.Where(p).Where(Stall.Held(p, hold)).Where(p).Where(p).Select(f).Where(p).ElementAt(1);
        }

        static class Linq
        {
            public static object Least(TYPE[] a, Func<TYPE, bool> p, Func<int> hold) =>
                Enumerable.ElementAt(Enumerable.Where(a, p), hold());

            public static object Longest(TYPE[] a, Func<TYPE, bool> p, Func<TYPE, TYPE> f, Func<int> hold) =>
                Enumerable.ElementAt(Enumerable.Where(Enumerable.Select(Enumerable.Where(Enumerable.Where(
                    Enumerable.Where(Enumerable.Where(a, p), Stall.Held(p, hold)), p), p), f), p), 1);
        }
        """;

    [Theory]
    [InlineData("int", "1, 2, 3")]
    [InlineData("string", "\"a\", \"b\", \"c\"")]
    public void NoCallOfTheStalledHolderPatternAllocatesMoreThanTheSameCallOfSystemLinq(string type, string items)
    {
        var program = Program.Replace("ITEMS", items, StringComparison.Ordinal)
            .Replace("TYPE", type, StringComparison.Ordinal);

        var result = AllocationConsumer.Run(program, "-p:Configuration=Release", "-p:TieredCompilation=false");

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.NotEmpty(result.GeneratedFiles);
        TestContext.Current.TestOutputHelper?.WriteLine(result.Output);
        var rows = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|')).ToArray();
        Assert.Equal(4 * Calls, rows.Length);
        Assert.All(rows, row => Assert.Equal("True", row[3]));
        var over = rows.Where(row => Bytes(row[1]) > Bytes(row[2])).Select(row => string.Join(' ', row));
        Assert.True(!over.Any(), string.Join(Environment.NewLine, over));
    }

    private static long Bytes(string text) => long.Parse(text, CultureInfo.InvariantCulture);
}
