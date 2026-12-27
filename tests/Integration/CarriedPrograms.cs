namespace LinqLite.Integration.Tests;

internal static class CarriedPrograms
{
    private const string Program = """
        @HEADER@
        using System;
        using System.Collections.Generic;
        using System.Linq;

        // The load context binds System.Linq once, in managed code that allocates, at the first method compiled that
        // names it: inside a measured row, and not the same row in the two programs. So both bind it before any row,
        // by a call that keeps the name: the compiler drops a discarded typeof.
        GC.KeepAlive(typeof(Enumerable));
        @PREPARE@

        foreach (var n in new[] { 0, 1, 5, 5 })
        {
        @CALLS@
        }

        static class H
        {
            private static int s_hits;

            public static bool Hit(bool value)
            {
                s_hits++;
                return value;
            }

            public static T Made<T>(T value)
            {
                s_hits += 100;
                return value;
            }

            public static List<T> Listed<T>(T[] items) => new(items);

            // An argument that is no array, so that an array's SequenceEqual stays Enumerable's.
            public static IEnumerable<T> Seen<T>(T[] items) => items;

        @RUN@

            private static string Shown(object? value)
            {
                if (value is string || value is not System.Collections.IEnumerable items)
                {
                    return value?.ToString() ?? "null";
                }

                var text = string.Empty;
                var count = 0;
                foreach (var item in items)
                {
                    text += "," + item;
                    count++;
                }

                return items.GetType().IsArray + " " + count + text;
            }
        }

        static partial class Rows
        {
            public static void Over@TYPES@(int n@PARAMETERS@)
            {
                var all = @ITEMS@;
                var one = all[2];
                var a = all[..n];
                var l = H.Listed(a);
        @ROWS@
                H.Run("one", () => one);
            }
        }

        @DECLARATIONS@

        sealed class SlotLeft<T>;

        sealed class SlotRight<T>;

        static class SlotTaken<T>
        {
            public static readonly object Held;

            static SlotTaken() => Held = new object();
        }
        """;

    private const string Answering = """
            public static void Run<T>(string label, Func<T> go)
            {
                s_hits = 0;
                string text;
                try
                {
                    text = Shown(go());
                }
                catch (Exception e)
                {
                    text = e.GetType().FullName + " " + (e as ArgumentException)?.ParamName;
                }

                Console.WriteLine(label + " = " + text + " #" + s_hits);
            }
        """;

    // The runtime keeps a slot for each static reference of every loaded type in tables of the process. They grow in
    // steps of tens of kilobytes, of a size the runtime chooses, billed to whichever call fills one: a row chosen by
    // what the process loaded before. So types of one static each are initialised until one pays a large step, and
    // then as many more as the caller asks: two runs that ask for different numbers bill a later step to different
    // rows, whatever its size, while what a row itself allocates on its first call is in both.
    private const string Measuring = """
            public static void Reserve(int more)
            {
                var types = new List<Type> { typeof(int) };
                var left = -1;
                for (var next = 1; next < 100000; next++)
                {
                    var link = next % 2 == 0 ? typeof(SlotLeft<>) : typeof(SlotRight<>);
                    types.Add(link.MakeGenericType(types[next / 2]));
                    var taken = typeof(SlotTaken<>).MakeGenericType(types[next]);
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(taken.TypeHandle);
                    if (left < 0 && GC.GetAllocatedBytesForCurrentThread() - before >= 60000)
                    {
                        left = more;
                    }

                    if (left == 0)
                    {
                        return;
                    }

                    left = Math.Max(left - 1, -1);
                }

                throw new InvalidOperationException("no new table of static slots was paid for");
            }

            public static void Run<T>(string label, Func<T> go)
            {
                try
                {
                    var first = Bytes(go);
                    for (var call = 0; call < 200; call++)
                    {
                        go();
                    }

                    Console.WriteLine(label + "|" + first + "|" + Math.Min(Bytes(go), Bytes(go)));
                }
                catch (InvalidOperationException)
                {
                }
                catch (ArgumentOutOfRangeException)
                {
                }
            }

            private static long Bytes<T>(Func<T> go)
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                go();
                return GC.GetAllocatedBytesForCurrentThread() - before;
            }
        """;

    public static string Of(CarriedKind kind, IEnumerable<CarriedRow> rows) =>
        Written(kind, rows, Answering, string.Empty);

    // Each row that answers prints the bytes of its first call and of a call after two hundred others. more is the
    // number of static slots taken between the step of the table and the first row.
    public static string Measured(CarriedKind kind, IEnumerable<CarriedRow> rows, int more = 0) => Written(
        kind, rows, Measuring, "H.Reserve(" + more.ToString(System.Globalization.CultureInfo.InvariantCulture) + ");");

    private static string Written(CarriedKind kind, IEnumerable<CarriedRow> rows, string run, string prepare) => Program
        .Replace("@RUN@", run, StringComparison.Ordinal)
        .Replace("@PREPARE@", prepare, StringComparison.Ordinal)
        .Replace("@HEADER@", kind.Header, StringComparison.Ordinal)
        .Replace("@CALLS@", string.Join("\n", kind.Calls), StringComparison.Ordinal)
        .Replace("@TYPES@", kind.TypeParameters, StringComparison.Ordinal)
        .Replace("@PARAMETERS@", kind.Parameters, StringComparison.Ordinal)
        .Replace("@ITEMS@", kind.Items, StringComparison.Ordinal)
        .Replace("@ROWS@", string.Join("\n", rows.Select(row => row.Statement)), StringComparison.Ordinal)
        .Replace("Contains(one)", kind.Found, StringComparison.Ordinal)
        .Replace("@DECLARATIONS@", kind.Declarations, StringComparison.Ordinal);
}
