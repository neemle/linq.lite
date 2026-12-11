namespace LinqLite.Integration.Tests;

internal static class GenericInstantiationPrograms
{
    private const string Methods = """
        static class G
        {
            public static int Total<T>(T[] a, Func<T, int> f) => a.Select(f).Sum();

            public static int Kept<T>(T[] a, Func<T, bool> p, Func<T, int> f) => a.Where(p).Select(f).Sum();

            public static int Size<T, U>(List<T> a, Func<T, U> f) => a.Select(f).Count();

            public static int Both<T>(T[] a, Func<T, int> f, Func<int, int> g) => a.Select(f).Select(g).Sum();

            public static List<string> Texts<T>(List<T> a, Func<T, bool> p, Func<T, int> f, Func<int, string> g)
                => a.Where(p).Select(f).Select(g).ToList();

            public static int Pairs<T, U>(T[] a, Func<T, U> f, Func<U, int> g) => a.Select(f).Select(g).Count();

            public static string Names<T>(List<T> a, Func<T, bool> p) => string.Join(",", a.Where(p).ToList());
        }
        """;

    private const string Header = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n";

    private const string Calls = """
        var ints = new[] { 1, 2, 3, 4 };
        var strings = new[] { "a", "bb", "ccc" };
        var objects = new string[] { "dddd", "ee" };
        var boxes = new List<object> { "x", 5, "zzz" };
        var words = new List<string> { "p", "qq" };
        var numbers = new List<int> { 7, 8 };
        Func<int, int> ti = x => x * 2;
        Func<string, int> ts = x => x.Length;
        Func<object, int> to = x => x.ToString()!.Length;
        Func<string, object> so = x => x;
        Func<int, bool> pi = x => x > 1;
        Func<string, bool> ps = x => x.Length > 1;
        Func<object, bool> po = x => x is string;
        Func<int, int> inc = x => x + 1;
        Func<int, string> txt = x => x + "!";
        """;

    public static string Alternating(int rounds) =>
        Header + Calls + "\n"
        + "for (var n = 0; n < " + rounds + "; n++)\n{\n"
        + "    Console.WriteLine(G.Total(ints, ti) + \" \" + G.Total(strings, ts)\n"
        + "        + \" \" + G.Total<object>(objects, to));\n"
        + "    Console.WriteLine(G.Kept(ints, pi, ti) + \" \" + G.Kept(strings, ps, ts)\n"
        + "        + \" \" + G.Kept<object>(objects, po, to));\n"
        + "    Console.WriteLine(G.Size(words, ts) + \" \" + G.Size(words, so) + \" \" + G.Size(numbers, ti));\n"
        + "    Console.WriteLine(G.Names(words, ps) + \" \" + G.Names(boxes, po) + \" \" + G.Names(numbers, pi));\n"
        + "    Console.WriteLine(G.Both(ints, ti, inc) + \" \" + G.Both(strings, ts, inc)\n"
        + "        + \" \" + G.Both<object>(objects, to, inc));\n"
        + "    Console.WriteLine(string.Join(\",\", G.Texts(words, ps, ts, txt))\n"
        + "        + \" \" + string.Join(\",\", G.Texts(numbers, pi, ti, txt)));\n"
        + "    Console.WriteLine(G.Pairs(ints, txt, ts) + \" \" + G.Pairs(strings, so, to));\n"
        + "}\n\n" + Methods;

    public static string AlternatingAllocation() =>
        Header + Calls + "\n"
        + "long Round() => G.Total(ints, ti) + G.Total(strings, ts) + G.Total<object>(objects, to)\n"
        + "    + G.Kept(ints, pi, ti) + G.Kept(strings, ps, ts) + G.Kept<object>(objects, po, to)\n"
        + "    + G.Size(words, ts) + G.Size(words, so) + G.Size(numbers, ti)\n"
        + "    + G.Both(ints, ti, inc) + G.Both(strings, ts, inc) + G.Both<object>(objects, to, inc)\n"
        + "    + G.Pairs(strings, so, to);\n"
        + "long sink = 0;\n"
        + "for (var n = 0; n < 500; n++) sink += Round();\n"
        + "var worsts = new long[3];\nvar totals = new long[3];\n"
        + "for (var pass = 0; pass < 3; pass++)\n{\n"
        + "    for (var n = 0; n < 1000; n++)\n    {\n"
        + "        var before = GC.GetAllocatedBytesForCurrentThread();\n"
        + "        sink += Round();\n"
        + "        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;\n"
        + "        totals[pass] += bytes;\n"
        + "        if (bytes > worsts[pass]) worsts[pass] = bytes;\n"
        + "    }\n"
        + "}\n"
        + "Array.Sort(worsts);\nArray.Sort(totals);\n"
        + "Console.WriteLine(worsts[1] + \" \" + totals[1]);\n\n" + Methods;

    public static string Nested() =>
        Header + Calls + "\n"
        + "Console.WriteLine(G.Total(ints, x => G.Total(strings, ts) + x));\n"
        + "Console.WriteLine(G.Total(ints, x => G.Total(objects, to) + G.Total(ints, ti) + x));\n"
        + "Console.WriteLine(G.Total(strings, s => G.Total(new[] { s.Length, 2 }, ti)\n"
        + "    + G.Total<object>(strings, to)));\n"
        + "Console.WriteLine(G.Both(ints, x => G.Both(strings, ts, inc) + x, inc));\n"
        + "Console.WriteLine(G.Both(ints, x => G.Both(ints, ti, inc) + x, x => G.Both(objects, to, inc) + x));\n"
        + "Console.WriteLine(G.Texts(words, ps, x => G.Texts(numbers, pi, ti, txt).Count + x.Length, txt).Count);\n"
        + "Console.WriteLine(Deep<int>(new[] { 1, 2, 3 }, 3));\n"
        + "Console.WriteLine(Deep<string>(new[] { \"a\", \"b\" }, 2));\n"
        + "Console.WriteLine(G.Kept(ints, x => G.Kept(strings, ps, ts) > 3, x => G.Kept(ints, pi, ti) + x));\n\n"
        + "static int Deep<T>(T[] items, int depth) =>\n"
        + "    depth == 0 ? items.Length : items.Select(item => Deep(items, depth - 1) + 1).Sum();\n\n"
        + Methods;
}
