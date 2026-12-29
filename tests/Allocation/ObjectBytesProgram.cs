namespace LinqLite.Integration.Tests;

// The consumer program of ObjectBytesInvariantTests: one site per chain shape (SiteText). Every argument of a
// link is read through Rec.Link, which notes the bytes the call has allocated so far at the moment the argument
// is evaluated, that is after the links before it have run and before the interceptor of its own link runs.
internal static class ObjectBytesProgram
{
    public const int PerLink = 48;

    private const string Support = """
        static class Rec
        {
            public static long Start;

            public static int Fail = -1;

            public static readonly long[] At = new long[64];

            public static void Begin(int fail)
            {
                Fail = fail;
                Array.Fill(At, -1L);
                Start = GC.GetAllocatedBytesForCurrentThread();
            }

            public static D Link<D>(int link, D value)
            {
                At[link] = GC.GetAllocatedBytesForCurrentThread() - Start;
                if (Fail == link) throw new InvalidOperationException("argument");
                return value;
            }
        }

        static class Probe
        {
            public static void Check(string name, int links, Func<int[], int> fused, Func<int[], int> linq)
            {
                var some = new[] { 1, 2, 3, 4, 5, 6, 7, 8 };
                var none = new int[0];
                if (fused(some) != linq(some) || fused(none) != linq(none)) Console.WriteLine("~DIFFERS " + name);
                Steady(name, fused, some);
                for (var fail = 0; fail <= links; fail++)
                {
                    var label = name + " throw@" + fail;
                    Steady(name, fused, some);
                    Rec.Begin(fail);
                    Raise(fused, some);
                    Verify(label + " steady", links);
                    Rec.Begin(fail);
                    Raise(fused, some);
                    Verify(label + " abandoned", links);
                    Rec.Begin(-1);
                    fused(some);
                    Verify(label + " then success", links);
                    foreach (var second in new[] { some, none })
                    {
                        var pair = Pair(fused, fail, second);
                        var reference = Pair(linq, fail, second);
                        if (pair > reference)
                            Console.WriteLine("~PAIR " + label + " " + second.Length + " " + pair + " " + reference);
                    }

                    var single = Single(fused, fail, some);
                    var expected = Single(linq, fail, some);
                    if (single > expected) Console.WriteLine("~SINGLE " + label + " " + single + " " + expected);
                }

                Steady(name, fused, some);
                Rec.Begin(-1);
                var before = GC.GetAllocatedBytesForCurrentThread();
                fused(some);
                var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                if (bytes != 0) Console.WriteLine("~STEADY " + name + " " + bytes);
                Console.WriteLine("ok " + name);
            }

            static void Steady(string name, Func<int[], int> call, int[] some)
            {
                Rec.Begin(-1);
                for (var round = 0; round < 4; round++) call(some);
            }

            static void Raise(Func<int[], int> call, int[] source)
            {
                try { call(source); }
                catch (InvalidOperationException) { }
            }

            static void Verify(string label, int links)
            {
                for (var link = 0; link <= links; link++)
                    if (Rec.At[link] > 48L * link)
                        Console.WriteLine("~OVER " + label + " link " + link + " bytes " + Rec.At[link]);
            }

            static long Pair(Func<int[], int> call, int fail, int[] second)
            {
                var least = long.MaxValue;
                for (var round = 0; round < 24; round++)
                {
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    Rec.Begin(fail);
                    Raise(call, new[] { 1, 2, 3 });
                    Rec.Begin(-1);
                    call(second);
                    var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                    if (round >= 12 && bytes < least) least = bytes;
                }

                return least;
            }

            static long Single(Func<int[], int> call, int fail, int[] some)
            {
                var least = long.MaxValue;
                for (var round = 0; round < 24; round++)
                {
                    Rec.Begin(-1);
                    call(some);
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    Rec.Begin(fail);
                    Raise(call, some);
                    var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                    if (round >= 12 && bytes < least) least = bytes;
                }

                return least;
            }
        }
        """;

    public static readonly string[] Partitioned = ["WKT", "WSKT", "WKTW"];

    public static IReadOnlyList<string> ClosedShapes() => SiteText.Shapes(20).ToList();

    public static IReadOnlyList<string> GenericShapes()
    {
        var shapes = new List<string>();
        shapes.AddRange(SiteText.Shapes(12));
        shapes.AddRange(Enumerable.Range(0, 21).Select(wheres => "S" + new string('W', wheres)));
        shapes.AddRange(Enumerable.Range(0, 18).Select(prefix => new string('W', prefix) + "SWW"));
        return shapes.Distinct().ToList();
    }

    public static string Source(IReadOnlyList<string> shapes, bool generic) =>
        SiteText.Program(shapes, generic, Support, Argument, Run, Count);

    private static string Count(int link, string literal) => "Rec.Link(" + link + ", " + literal + ")";

    private static string Argument(int link, bool select) => "Rec.Link(" + link + ", " + (select ? "f" : "p") + ")";

    private static string Run(string label, string ops, string fused, string linq) =>
        "        Func<int, int> f = x => x;\n        Func<int, bool> p = x => true;\n"
        + "        Probe.Check(\"" + label + "\", " + ops.Length + ", x => " + fused + ", x => " + linq + ");\n";
}
