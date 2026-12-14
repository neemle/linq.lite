// The source programs of the continued-terminal identity tests.
namespace LinqLite.Integration.Tests;

internal static class ContinuedTerminalIdentityPrograms
{
    private const string Usings =
        "#nullable disable\nusing System;\nusing System.Collections.Generic;\nusing System.Diagnostics.CodeAnalysis;\n"
        + "using System.Linq;\nusing System.Threading.Tasks;\n\n";

    private const string Log = """

        static class Log
        {
            public static bool P(int x) { Console.WriteLine("p" + x); return x % 2 == 1; }

            public static int Arg(int value) { Console.WriteLine("arg" + value); return value; }

            public static void Fail(Exception e) => Console.WriteLine(e.GetType().FullName + ": " + e.Message);

            public static void Try(Action action)
            {
                try { action(); } catch (Exception e) { Fail(e); }
            }
        }
        """;

    private static readonly string[] ListChangingChains =
    [
        "a.Where(x => Grow(a, x)).Count().ToString()",
        "a.Select(x => Grow(a, x) ? 1 : 0).Sum().ToString()",
        "a.Where(x => Grow(a, x)).ToList().Count",
        "a.Select(x => Grow(a, x)).ToList().Capacity",
        "a.Where(x => Grow(a, x)).Count(x => true).ToString()",
        "a.Where(x => Grow(a, x)).Any(x => false).ToString()",
        "a.Where(x => Grow(a, x)).All(x => true).ToString()",
        "a.Where(x => Grow(a, x)).Any().ToString()",
        "a.Where(x => Grow(a, x)).First().ToString()",
        "a.Where(x => Grow(a, x)).FirstOrDefault().ToString()",
        "a.Where(x => Grow(a, x)).Last().ToString()",
        "a.Where(x => Grow(a, x)).LastOrDefault().ToString()",
    ];

    public static readonly string RefReturns = Usings
        + """
        var a = new[] { new Box { Value = 1 }, new Box { Value = 2 } };
        a.Where(x => x.Value > 0).First().Slot++;
        a.Where(x => x.Value > 0).Last().Slot = 40;
        ref var slot = ref a.Where(x => x.Value > 2).ToList().Last().Slot;
        slot += 100;
        Console.WriteLine(a[0].Value + " " + a[1].Value);

        var cells = new[] { new Cell(5) };
        a.Where(x => x.Value > 0).First().Add(ref a.Where(x => x.Value > 2).Last().Slot);
        Console.WriteLine(a[0].Value + " " + a[1].Value);
        Console.WriteLine(cells.Where(c => true).First().Slot()++);
        cells.Where(c => true).First().Slot() = 9;
        Console.WriteLine(cells.Where(c => true).First().Slot());

        class Box
        {
            public int Value;

            public ref int Slot => ref Value;

            public void Add(ref int other) => Value += other++;
        }

        struct Cell(int value)
        {
            private int value = value;

            [UnscopedRef]
            public ref int Slot() => ref value;
        }
        """;

    public static readonly string Spans = Usings
        + """
        int[][] rows = { new[] { 1, 2, 3 }, new[] { 4, 5 } };
        rows.Where(r => r.Length > 0).First().AsSpan()[^1] = 30;
        Console.WriteLine(string.Join(",", rows.Where(r => r.Length > 2).First().AsSpan().Slice(1).ToArray()));
        Console.WriteLine(rows.Where(r => r.Length > 0).Last().Window().Total());
        Console.WriteLine(rows.Where(r => r.Length > 0).ToList().ToArray().AsSpan().Length);
        Console.WriteLine(new Holder("ab").Run(rows));

        static class Extensions
        {
            public static Window Window(this int[] row) => new(row);
        }

        ref struct Window(ReadOnlySpan<int> values)
        {
            private readonly ReadOnlySpan<int> values = values;

            public int Total()
            {
                var total = 0;
                foreach (var value in values)
                {
                    total += value;
                }

                return total;
            }
        }

        ref struct Holder(ReadOnlySpan<char> text)
        {
            private readonly ReadOnlySpan<char> text = text;

            public int Run(int[][] rows) =>
                rows.Where(r => r.Length > 0).Count().CompareTo(text.Length)
                + rows.Where(r => r.Length > 0).First().AsSpan().Length;
        }
        """;

    public static readonly string Nested = Usings
        + "int[] a = { 1, 2, 3, 4 };\n"
        + "Console.WriteLine(a.Where(x => a.Where(y => Log.P(y) && y < x).Count().CompareTo(0) > 0)\n"
        + "    .Select(x => a.Where(y => y <= x).ToList().Count).Sum().ToString());\n"
        + Log;

    public static readonly string Awaits = Usings
        + """
        int[] a = { 1, 2, 3 };
        Task<int>[] tasks = { Task.FromResult(1), Task.FromResult(2) };
        Console.WriteLine(a.Where(x => Log.P(x)).Sum().CompareTo(await Later(3)));
        Console.WriteLine(a.Where(x => Log.P(x)).First().CompareTo(await Later(4)));
        Console.WriteLine(a.Where(x => Log.P(x)).ToList().IndexOf(await Later(3)));
        Console.WriteLine(await tasks.Where(t => t is not null).Last().ConfigureAwait(false));

        static async Task<int> Later(int x)
        {
            await Task.Yield();
            Console.WriteLine("later" + x);
            return x;
        }
        """
        + Log;

    public static readonly string Dynamics = Usings
        + "int[] a = { 1, 2, 3 };\ndynamic two = 2;\n"
        + "Console.WriteLine(a.Where(x => Log.P(x)).Count().CompareTo(two));\n"
        + "Console.WriteLine(a.Where(x => Log.P(x)).First().Equals(two));\n"
        + "Console.WriteLine(a.Where(x => Log.P(x)).ToList().IndexOf(two));\n"
        + Log;

    public static readonly string Forgiving = Usings
        + "G.Run(new Holder { Items = new[] { 1, 2, 3 } });\nG.Run(null);\n\n"
        + "class Holder\n{\n    public int[] Items;\n}\n\n"
        + "static class G\n{\n    public static void Run(Holder h)\n    {\n"
        + "        Console.WriteLine(h?.Items!.Where(x => Log.P(x)).Count().ToString());\n"
        + "        var a = h is null ? new int[0] : h.Items;\n"
        + "        Console.WriteLine(a.Where(x => x > 1).FirstOrDefault()!.ToString());\n"
        + "        Console.WriteLine(a.Where(x => x > 1).ToList()?.Count);\n"
        + "    }\n}\n" + Log;

    public static string ThrowingContinuation(string type, string broken, string good)
    {
        return Usings
            + "G.Run(" + broken + ");\nG.Run(" + good + ");\nG.Run(" + broken + ");\n\n"
            + "class Item\n{\n    public int Value => 7;\n\n    public int Plus(int other) => other + 7;\n}\n\n"
            + "static class G\n{\n    public static void Run(" + type + " a)\n    {\n"
            + "        Log.Try(() => Console.WriteLine(a.Where(x => true).First().Value));\n"
            + "        Log.Try(() => Console.WriteLine(a.Where(x => true).Last().Plus(Log.Arg(1))));\n"
            + "        Log.Try(() => Console.WriteLine(a.Where(x => true).ToList()[0].Value));\n"
            + "        Log.Try(() => Console.WriteLine(a.Where(x => true).ToList().First().Value));\n"
            + "    }\n}\n" + Log;
    }

    public static string Structs(string type, string values, bool generic)
    {
        var method = generic ? "Run<T>(" + type + " a) where T : struct, ICounter" : "Run(" + type + " a)";

        return Usings
            + "G.Run(" + values + ");\nG.Run(" + values.Replace("new() { N = 5 }, new() { N = 8 }", string.Empty)
            + ");\n\ninterface ICounter\n{\n    int Bump();\n}\n\n"
            + "struct Counter : ICounter\n{\n    public int N;\n\n    public int Bump() => ++N;\n}\n\n"
            + "static class G\n{\n    public static void " + method + "\n    {\n"
            + "        for (var i = 0; i < 2; i++)\n        {\n"
            + "            Log.Try(() => Console.WriteLine(a.Where(x => true).First().Bump()));\n"
            + "            Log.Try(() => Console.WriteLine(a.Where(x => true).Last().Bump()));\n"
            + "            Console.WriteLine(a.Where(x => true).FirstOrDefault().Bump());\n"
            + "            Console.WriteLine(a.Where(x => true).LastOrDefault().Bump());\n"
            + "        }\n\n"
            + "        Log.Try(() => Console.WriteLine(a.Where(x => true).ToList()[0].Bump()));\n"
            + "    }\n}\n" + Log;
    }

    public static string Recursion(string type, string values, bool generic)
    {
        var method = generic ? "Run<T>(" + type + " a, T t, int depth)" : "Run(" + type + " a, int t, int depth)";
        var kept = "a.Where(x => Keep(x, depth))";
        var again = "Run(a, t, depth - 1)";

        return Usings
            + "Console.WriteLine(G.Run(" + values + ", 3, 3));\nConsole.WriteLine(G.Run(" + values + ", 3, 3));\n\n"
            + "static class G\n{\n    public static int " + method + "\n    {\n"
            + "        if (depth == 0)\n        {\n            return 2;\n        }\n\n"
            + "        var n = " + kept + ".Count().CompareTo(" + again + ");\n"
            + "        var first = " + kept + ".First().Equals(" + again + " > 0 ? t : default);\n"
            + "        var at = " + kept + ".ToList().IndexOf(" + again + " > 0 ? t : default);\n"
            + "        Console.WriteLine(depth + \":\" + n + \" \" + first + \" \" + at);\n"
            + "        return n + at + 3;\n    }\n\n"
            + "    static bool Keep<TItem>(TItem x, int depth)\n"
            + "    {\n        Console.WriteLine(depth + \"p\" + x);\n        return x.ToString() != \"2\";\n"
            + "    }\n}\n" + Log;
    }

    public static string ChangedList(string type, bool generic)
    {
        var method = generic ? "Run<T>(" + type + " a)" : "Run(" + type + " a)";
        var statements = ListChangingChains.Select(chain =>
            "        a.Clear(); a.AddRange(seed); Log.Try(() => Console.WriteLine(" + chain + "));\n"
            + "        Console.WriteLine(string.Join(\",\", a));\n");

        return Usings
            + "G.Run(new List<int> { 1, 2, 3 });\n\n"
            + "static class G\n{\n    public static void " + method + "\n    {\n"
            + "        var seed = a.ToArray();\n" + string.Concat(statements) + "    }\n\n"
            + "    static bool Grow<TItem>(List<TItem> list, TItem x)\n    {\n"
            + "        if (list.Count < 6)\n        {\n            list.Add(x);\n        }\n\n"
            + "        return true;\n    }\n}\n" + Log;
    }

    public static string ThrowingTerminal(string type, string empty, string full) => Usings
        + "G.Run(" + empty + ");\nConsole.WriteLine(\"again\");\nG.Run(" + full + ");\n\n"
        + "static class G\n{\n    public static void Run(" + type + " a)\n    {\n"
        + "        Log.Try(() => Console.WriteLine(a.Where(x => Log.P(x)).First().CompareTo(Log.Arg(2))));\n"
        + "        Log.Try(() => Console.WriteLine(a.Where(x => Log.P(x)).Last().CompareTo(Log.Arg(2))));\n"
        + "    }\n}\n" + Log;

    public static string ArgumentOrder(string type, string full) => Usings
        + type + " a = " + full + ";\n"
        + "Console.WriteLine(a.Where(x => Log.P(x)).Sum().CompareTo(Log.Arg(9)));\n" + Log;
}
