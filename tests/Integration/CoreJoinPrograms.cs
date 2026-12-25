// The program of the joined core: every terminal with a sink, over every root and shape, against System.Linq.
namespace LinqLite.Integration;

internal static class CoreJoinPrograms
{
    private const string Head = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Globalization;
        using System.Linq;

        public sealed class Reverse : IComparer<int>, IComparer<string>
        {
            public int Compare(int a, int b) => Program.Logged("o" + a + ":" + b, b.CompareTo(a));
            public int Compare(string? a, string? b) => Program.Logged("o" + a + ":" + b, string.CompareOrdinal(b, a));
        }

        public sealed class Coarse : IEqualityComparer<int>
        {
            public bool Equals(int a, int b) => Program.Logged("e" + a + ":" + b, a % 5 == b % 5);
            public int GetHashCode(int value) => Program.Logged("h" + value, value % 5);
        }

        public sealed class Probed(params int[] items) : ICollection<int>
        {
            public int Count => Program.Logged("count", items.Length);
            public bool IsReadOnly => true;
            public IEnumerator<int> GetEnumerator() =>
                Program.Logged("walked", ((IEnumerable<int>)items).GetEnumerator());
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
            public bool Contains(int item) => Array.IndexOf(items, item) >= 0;
            public void CopyTo(int[] array, int at) => Program.Logged("copied", items).CopyTo(array, at);
            public void Add(int item) => throw new NotSupportedException();
            public void Clear() => throw new NotSupportedException();
            public bool Remove(int item) => throw new NotSupportedException();
        }

        public static class Program
        {
            private static readonly List<string> Log = new();
            // Eight elements: a dictionary made for them has less room than one grown to hold them.
            private static readonly int[][] Data =
                { new int[0], new[] { 3 }, new[] { 1, 2, 3, 4, 5, 6, 7, 8 }, new[] { 1, 13, 5 } };
            private static List<int> Live = new();
            private static int[] Held = new int[0];
            private static int From = 1;
            private static int Many;
            private static int Change;

            public static T Logged<T>(string seen, T answer)
            {
                Log.Add(seen);
                return answer;
            }

            // The second call of a lambda writes into the source, grows the list or throws.
            private static void Touch(string seen)
            {
                Log.Add(seen);
                if (Log.Count != 2)
                {
                    return;
                }

                if (Change == 1 && Held.Length > 0)
                {
                    Held[Held.Length - 1] = 73;
                    Live[Live.Count - 1] = 73;
                }
                else if (Change == 2)
                {
                    Live.Add(91);
                }
                else if (Change == 3)
                {
                    throw new NotSupportedException();
                }
            }

            private static bool Odd(int x) { Touch("p" + x); return x % 2 == 1; }

            private static int Map(int x) { Touch("s" + x); return x * 3 % 17; }

            private static bool Tested(int x) { Touch("t" + x); return x > 2; }

            private static int Key(int x) { Touch("k" + x); return x; }

            private static string Text(int x) { Touch("x" + x); return "v" + x; }

            private static string Joined(string a, int x) { Touch("a" + x); return a + x; }

            private static int Added(int a, int x) { Touch("f" + x); return a * 10 + x; }

            private static IEnumerable<int> Others(params int[] items)
            {
                Log.Add("others");
                foreach (var item in items)
                {
                    Log.Add("m" + item);
                    yield return item;
                }
            }

            private static string Shown(object? answer) => answer switch
            {
                null => "null",
                string text => text,
                Array array => array.GetType().Name + (array.Length == 0 && ReferenceEquals(array, Array.Empty<int>())
                    ? " shared " : " ") + string.Join(";", array.Cast<object>().Select(Shown)),
                List<int> list => "list " + list.Capacity + ":" + string.Join(";", list),
                List<string> list => "list " + list.Capacity + ":" + string.Join(";", list),
                HashSet<int> set => "set " + set.EnsureCapacity(0) + ":" + string.Join(";", set),
                Dictionary<int, int> map => "map " + map.EnsureCapacity(0) + ":" + string.Join(";", map),
                Dictionary<int, string> map => "map " + map.EnsureCapacity(0) + ":" + string.Join(";", map),
                IFormattable number =>
                    number.GetType().Name + " " + number.ToString(null, CultureInfo.InvariantCulture),
                _ => answer.GetType().Name + " " + answer,
            };

            private static void Once(string label, Func<object?> query)
            {
                Log.Clear();
                try
                {
                    Console.WriteLine(label + " " + Shown(query()));
                }
                catch (ArgumentException error)
                {
                    Console.WriteLine(label + " " + error.GetType().Name + " " + error.ParamName);
                }
                catch (Exception error)
                {
                    Console.WriteLine(label + " " + error.GetType().Name + " " + error.Message);
                }

                Console.WriteLine(label + " log " + string.Join(",", Log) + " | " + string.Join(",", Live));
            }

            private static void Run(string label, Func<object?> query)
            {
                for (var shape = 0; shape < Data.Length; shape++)
                {
                    for (Change = 0; Change <= 3; Change++)
                    {
                        Held = (int[])Data[shape].Clone();
                        Live = new List<int>(Data[shape]);
                        Many = Data[shape].Length;
                        Once(label + " " + shape + " " + Change, query);
                    }
                }

                Change = 0;
            }

        """;

    public static readonly string[] Roots =
        ["Held", "Live", "Enumerable.Range(From, Many)", "Enumerable.Repeat(From, Many)"];

    public static readonly string[] Chains =
    [
        ".Where(x => Odd(x))", ".Select(x => Map(x))", ".Where(x => Odd(x)).Select(x => Map(x))",
        ".Select(x => Map(x)).Where(x => Odd(x))",
    ];

    // One call of every terminal the core has a sink for; a leading link gives the element type the sink reads.
    public static readonly string[] Terminals =
    [
        ".Count()", ".LongCount()", ".Count(x => Tested(x))", ".LongCount(x => Tested(x))",
        ".Sum()", ".Select(x => (long?)x).Sum()", ".Sum(x => (double)Key(x))",
        ".Average()", ".Select(x => (float)x).Average()", ".Average(x => (decimal)Key(x))",
        ".Aggregate((a, x) => Added(a, x))", ".Aggregate(\"s\", (a, x) => Joined(a, x))",
        ".Aggregate(\"s\", (a, x) => Joined(a, x), a => a.Length)",
        ".Any()", ".Any(x => Tested(x))", ".All(x => Tested(x))", ".Contains(3)", ".Contains(3, new Coarse())",
        ".First()", ".FirstOrDefault()", ".First(x => Tested(x))", ".FirstOrDefault(x => Tested(x))",
        ".FirstOrDefault(-7)", ".FirstOrDefault(x => Tested(x), -7)",
        ".Last(x => Tested(x))", ".LastOrDefault(x => Tested(x))", ".LastOrDefault(x => Tested(x), -7)",
        ".Last()", ".LastOrDefault()", ".LastOrDefault(-7)",
        ".ElementAt(0)", ".ElementAt(2)", ".ElementAt(-1)", ".ElementAtOrDefault(1)", ".ElementAtOrDefault(9)",
        ".Single()", ".SingleOrDefault()", ".Single(x => Tested(x))", ".SingleOrDefault(x => Tested(x))",
        ".SingleOrDefault(-7)",
        ".Min()", ".Max()", ".Select(x => (long)x).Min()", ".Select(x => (double?)x).Max()",
        ".Min(x => Key(x))", ".Max(x => Key(x))",
        ".Select(x => Text(x)).Min()", ".Select(x => Text(x)).Max()",
        ".Min(new Reverse())", ".Max(new Reverse())", ".Min(x => Text(x))", ".Max(x => Text(x))",
        ".MinBy(x => Key(x) % 3)", ".MaxBy(x => Key(x) % 3)",
        ".MinBy(x => Key(x) % 3, new Reverse())", ".MaxBy(x => Key(x) % 3, new Reverse())",
        ".ToArray()", ".ToList()", ".ToHashSet()", ".ToHashSet(new Coarse())",
        ".ToDictionary(x => Key(x))", ".ToDictionary(x => Key(x), new Coarse())",
        ".ToDictionary(x => Key(x), x => Text(x))", ".ToDictionary(x => Key(x), x => Text(x), new Coarse())",
        ".SequenceEqual(Others(1, 3, 5))", ".SequenceEqual(Held)", ".SequenceEqual(Live, new Coarse())",
        ".SequenceEqual(new Probed(1, 3, 5))", ".SequenceEqual(new Probed())",
    ];

    // Null arguments: the refusal and its order are System.Linq's.
    private static readonly string[] Refused =
    [
        "Held.Where(x => Odd(x)).Count(null!)", "Live.Select(x => Map(x)).Any(null!)",
        "Held.Where(x => Odd(x)).Sum((Func<int, int>)null!)", "Live.Where(x => Odd(x)).Aggregate(\"s\", null!, a => a)",
        "Live.Where(x => Odd(x))"
            + ".Aggregate(\"s\", (a, x) => a, (Func<string, int>)null!)",
        "Held.Select(x => Map(x)).ToDictionary((Func<int, int>)null!, x => x)",
        "Held.Select(x => Map(x)).ToDictionary(x => x, (Func<int, int>)null!)",
        "Enumerable.Range(From, Many).Where(x => Odd(x)).SequenceEqual(null!)",
        "Enumerable.Repeat(From, Many).Select(x => Map(x)).MinBy((Func<int, int>)null!)",
        "Live.Where((Func<int, bool>)null!).Aggregate((Func<int, int, int>)null!)",
    ];

    public static int Sites => (Roots.Length * Chains.Length * Terminals.Length) + Refused.Length;

    // One chain of one site each; the program prints first whether the size switch is on.
    public static string Every() => Of(
        Roots.SelectMany(root => Chains.SelectMany(chain => Terminals.Select(terminal => root + chain + terminal)))
            .Concat(Refused));

    private static string Of(IEnumerable<string> queries)
    {
        var sites = queries.Select((query, at) => (query, at)).ToList();
        var methods = sites.Chunk(50).Select((chunk, part) =>
            "private static void Part" + part + "()\n{\n"
            + string.Concat(chunk.Select(site => "Run(\"q" + site.at + "\", () => " + site.query + ");\n"))
            + "}\n").ToList();
        var calls = string.Concat(methods.Select((_, part) => "Part" + part + "();\n"));
        var on = "Console.WriteLine(AppContext.TryGetSwitch(\"System.Linq.Enumerable.IsSizeOptimized\", "
            + "out var compact) && compact);\n";
        return Head + string.Concat(methods) + "public static void Main()\n{\n" + on + calls + "}\n}\n";
    }
}
