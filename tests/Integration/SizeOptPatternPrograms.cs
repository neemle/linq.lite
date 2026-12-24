namespace LinqLite.Integration.Tests;

// Runs of six to eight Selects between open types, instantiated for the patterns of value and reference results.
internal static class SizeOptPatternPrograms
{
    private static readonly string[] Ends = ["Last()", "LastOrDefault()", "ElementAt(n)", "ElementAtOrDefault(n)"];

    private const string Support = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Numerics;

        Console.WriteLine("size-optimised " + (AppContext.TryGetSwitch(
            "System.Linq.Enumerable.IsSizeOptimized", out var on) && on));
        foreach (var definition in new[] { typeof(Run6<,,,,,>), typeof(Run7<,,,,,,>), typeof(Run8<,,,,,,,>) })
        {
            var selects = definition.GetGenericArguments().Length;
            for (var pattern = 0; pattern < 1 << selects; pattern++)
            {
                if (selects == 8 && BitOperations.PopCount((uint)pattern) > 1) continue;
                var types = Enumerable.Range(0, selects)
                    .Select(at => (pattern >> at & 1) == 1 ? typeof(int) : typeof(string)).ToArray();
                Note.Pattern = string.Concat(types.Select(type => type == typeof(int) ? "v" : "r"));
                definition.MakeGenericType(types).GetMethod("Go")!.Invoke(null, null);
            }
        }

        Console.WriteLine("runs " + (Note.Runs > 0) + ", differences " + Note.Differences);

        static class Note
        {
            private static readonly List<string> Trace = [];
            private static int calls;
            private static int raiseAt;

            public static string Pattern = "";
            public static int Runs;
            public static int Differences;

            public static bool Kept(int x)
            {
                Seen("w" + x);
                return x != 2;
            }

            public static Func<A, B> Map<A, B>(int select) => x =>
            {
                Seen(select + ":" + x);
                var next = (x is int number ? number : int.Parse((string)(object)x!)) + 1;
                return typeof(B) == typeof(int) ? (B)(object)next : (B)(object)next.ToString();
            };

            public static void Compare(string id, Func<int[], int, object?> fluent, Func<int[], int, object?> written)
            {
                foreach (var length in new[] { 0, 1, 4 })
                    foreach (var n in new[] { -1, 0, 2, 9 })
                        foreach (var raise in new[] { 0, 3, 9 })
                        {
                            int[] items = [.. Enumerable.Range(1, length)];
                            var one = Once(raise, () => fluent(items, n));
                            var other = Once(raise, () => written(items, n));
                            Runs++;
                            if (one != other && ++Differences <= 40)
                            {
                                Console.WriteLine(id + " " + Pattern + " length " + length + " n " + n + " raise "
                                    + raise + "\n  generated " + one + "\n  library   " + other);
                            }
                        }
            }

            private static void Seen(string call)
            {
                Trace.Add(call);
                if (++calls == raiseAt) throw new FormatException();
            }

            private static string Once(int raise, Func<object?> chain)
            {
                (calls, raiseAt) = (0, raise);
                Trace.Clear();
                string result;
                try { result = chain()?.ToString() ?? "null"; }
                catch (Exception raised)
                {
                    result = raised.GetType().Name + " " + (raised as ArgumentException)?.ParamName;
                }

                return result + " after " + string.Join(" ", Trace);
            }
        }
        """;

    // Every pattern of six and of seven results; of eight, those with at most one value type.
    public static string Source() =>
        Support + "\n\n" + string.Join("\n\n", new[] { 6, 7, 8 }.Select(Runs)) + "\n";

    private static string Runs(int selects)
    {
        var types = Enumerable.Range(1, selects).Select(at => "T" + at).ToList();
        var maps = types.Select((type, at) => "        var f" + at + " = Note.Map<" + (at == 0 ? "int" : types[at - 1])
            + ", " + type + ">(" + at + ");");
        var calls =
            from root in new[] { "a", "new List<int>(a)" }
            from filtered in new[] { false, true }
            from end in Ends
            select "        Note.Compare(\"" + (root == "a" ? "array" : "list") + (filtered ? " W " : " ") + end
                + "\", (a, n) => " + Fluent(root, filtered, selects) + "." + end
                + ",\n            (a, n) => " + Static(root, filtered, selects, end) + ");";
        return "static class Run" + selects + "<" + string.Join(", ", types) + ">\n{\n    public static void Go()\n"
            + "    {\n" + string.Join("\n", maps.Concat(calls)) + "\n    }\n}";
    }

    private static string Fluent(string root, bool filtered, int selects) =>
        root + (filtered ? ".Where(Note.Kept)" : string.Empty)
            + string.Concat(Enumerable.Range(0, selects).Select(at => ".Select(f" + at + ")"));

    private static string Static(string root, bool filtered, int selects, string end)
    {
        var made = filtered ? "Enumerable.Where(" + root + ", Note.Kept)" : root;
        for (var at = 0; at < selects; at++)
        {
            made = "Enumerable.Select(" + made + ", f" + at + ")";
        }

        return SizeOptPrograms.Called(made, end);
    }
}
