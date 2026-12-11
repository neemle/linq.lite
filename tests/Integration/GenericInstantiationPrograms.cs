namespace LinqLite.Integration.Tests;

internal static class GenericInstantiationPrograms
{
    private const string Methods = """
        static class G
        {
            public static int Total<T>(T[] a, Func<T, int> f) => a.Select(f).Sum();

            public static int Kept<T>(T[] a, Func<T, bool> p, Func<T, int> f) => a.Where(p).Select(f).Sum();

            public static int Size<T, U>(List<T> a, Func<T, U> f) => a.Select(f).Count();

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
        + "}\n\n" + Methods;

    public static string AlternatingAllocation() =>
        Header + Calls + "\n"
        + "long Round() => G.Total(ints, ti) + G.Total(strings, ts) + G.Total<object>(objects, to)\n"
        + "    + G.Kept(ints, pi, ti) + G.Kept(strings, ps, ts) + G.Kept<object>(objects, po, to)\n"
        + "    + G.Size(words, ts) + G.Size(words, so) + G.Size(numbers, ti);\n"
        + "long sink = 0;\n"
        + "for (var n = 0; n < 500; n++) sink += Round();\n"
        + "long worst = 0;\nlong total = 0;\n"
        + "for (var n = 0; n < 2000; n++)\n{\n"
        + "    var before = GC.GetAllocatedBytesForCurrentThread();\n"
        + "    sink += Round();\n"
        + "    var bytes = GC.GetAllocatedBytesForCurrentThread() - before;\n"
        + "    total += bytes;\n"
        + "    if (bytes > worst) worst = bytes;\n"
        + "}\n"
        + "Console.WriteLine(worst + \" \" + total);\n\n" + Methods;

    public static string Nested() =>
        Header + Calls + "\n"
        + "Console.WriteLine(G.Total(ints, x => G.Total(strings, ts) + x));\n"
        + "Console.WriteLine(G.Total(ints, x => G.Total(objects, to) + G.Total(ints, ti) + x));\n"
        + "Console.WriteLine(G.Total(strings, s => G.Total(new[] { s.Length, 2 }, ti)\n"
        + "    + G.Total<object>(strings, to)));\n"
        + "Console.WriteLine(Deep<int>(new[] { 1, 2, 3 }, 3));\n"
        + "Console.WriteLine(Deep<string>(new[] { \"a\", \"b\" }, 2));\n"
        + "Console.WriteLine(G.Kept(ints, x => G.Kept(strings, ps, ts) > 3, x => G.Kept(ints, pi, ti) + x));\n\n"
        + "static int Deep<T>(T[] items, int depth) =>\n"
        + "    depth == 0 ? items.Length : items.Select(item => Deep(items, depth - 1) + 1).Sum();\n\n"
        + Methods;
}
