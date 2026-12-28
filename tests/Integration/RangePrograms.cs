using System.Text;
using LinqLite.Emit;

namespace LinqLite.Integration.Tests;

// Chains with a Take(Range) (R) over an array and a list, run for every pair of indexes from either end that a
// corpus of values gives; K and T are a Skip and a Take of a second count. Every lambda writes its call to the trace.
internal static class RangePrograms
{
    public static readonly string[] Alone = ["R", "SR", "KR", "TR", "KTR", "SKR", "KSR", "STR", "TKSR"];

    public static readonly string[] Followed =
    [
        "RW", "RS", "RWS", "RSW", "RSS", "SRS", "SRW", "KRW", "RWK", "RWT", "RSWK", "RWKS", "RWKWK", "KSRWSW", "RY",
        "RX", "SRY", "WRY",
    ];

    // More bodies than the bound: E, B and F are fixed ranges from the end, from the end alone and from the start.
    public static readonly string[] Staged =
    [
        "RRRRR", "WRRRRR", "SRSERBRFR", "WFWRWBWERS", "RTREKSBRWRS", "KRWFTEKSBRS", "WKRSTRSERWKBR", "SFSESBSRSF",
        "WRSKSRSTRRR", "WERSKSBSKSRR", "WWRKRRRR", "WSRRRRR", "WWRTRRRR", "SSRKRRRRRR",
        "RRRRRY", "WRRRRRX", "RFFFEKT", "WRFFFEKTS", "RFFFESKST",
    ];

    public static readonly string[] Uncounted =
    [
        "WR", "WSR", "WKR", "WSKR", "WKSR", "WRW", "WRS", "WRSK", "WKRT", "WRR", "WRWR", "RR", "RK", "RSK", "RKR",
        "RWR", "XR", "YR", "YSKR", "XKRT",
    ];

    private const string Header = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n"
        + "using System.Text;\n\n";

    private const string Runtime = """
        static class H
        {
            public static readonly StringBuilder Trace = new();

            public static int M(int at, int x)
            {
                Trace.Append(" s").Append(at).Append(':').Append(x);
                return x + 1;
            }

            public static bool P(int x)
            {
                Trace.Append(" p").Append(x);
                return x % 3 == 0;
            }

            public static bool W(int at, int x)
            {
                Trace.Append(" w").Append(at).Append(':').Append(x);
                return (x + at) % 3 != 0;
            }

            public static int F(int total, int x)
            {
                Trace.Append(" f").Append(total).Append(',').Append(x);
                return unchecked(total * 3 + x) % 1009;
            }

            public static int R(int total)
            {
                Trace.Append(" r").Append(total);
                return total + 1000;
            }

            public static void Every(int[] counts, Action<string, int[], Range, int> run)
            {
                foreach (var length in new[] { 0, 1, 4 })
                {
                    var source = Made(length, 2, 3, 7);
                    var ends = Ends(Unique(0, 1, 2, length, length + 1, int.MaxValue));
                    foreach (var start in ends)
                        foreach (var end in ends)
                            foreach (var count in counts)
                                run(length + " " + start + ".." + end + " " + count, source, start..end, count);
                }

                Long(counts, run);
            }

            private static void Long(int[] counts, Action<string, int[], Range, int> run)
            {
                Range[] ranges = [1..4, 2..^1, 3..^5, ^6.., ^8..^2, (..7), (..^3), 5.., ^12..9, 6..6, ^3..^7, 1..30];
                var inside = counts.Length == 1 ? counts : new[] { 1, 3, 7 };
                foreach (var length in new[] { 2, 5, 9, 17, 40 })
                {
                    var source = Made(length, 7, 0, 41);
                    foreach (var range in ranges)
                        foreach (var count in inside)
                            run("long " + length + " " + range + " " + count, source, range, count);
                }
            }

            // No LINQ: only the chains of the sites are intercepted.
            private static int[] Made(int length, int step, int add, int modulus)
            {
                var made = new int[length];
                for (var x = 0; x < length; x++) made[x] = (x * step + add) % modulus;
                return made;
            }

            private static int[] Unique(params int[] values)
            {
                var kept = new List<int>();
                foreach (var value in values)
                    if (!kept.Contains(value)) kept.Add(value);
                return kept.ToArray();
            }

            private static Index[] Ends(int[] values)
            {
                var ends = new Index[2 * values.Length];
                for (var at = 0; at < values.Length; at++)
                    (ends[2 * at], ends[(2 * at) + 1]) = (new Index(values[at]), new Index(values[at], true));
                return ends;
            }

            public static void Write(string label, Func<object?> go)
            {
                Trace.Clear();
                string outcome;
                try { outcome = "= " + Show(go()); }
                catch (Exception e)
                {
                    outcome = "! " + e.GetType().Name + " " + (e as ArgumentException)?.ParamName;
                }

                Console.WriteLine(label + " " + outcome + Trace);
            }

            private static string Show(object? value) => value switch
            {
                null => "null",
                List<int> items => "[" + string.Join(",", items) + "] of " + items.Capacity,
                IEnumerable<int> items => "[" + string.Join(",", items) + "]",
                _ => value.ToString()!,
            };
        }
        """;

    private static readonly Dictionary<TerminalArgumentForm, string[]> Arguments = new()
    {
        { TerminalArgumentForm.None, [string.Empty] },
        { TerminalArgumentForm.Predicate, ["H.P"] },
        { TerminalArgumentForm.Index, ["-1", "0", "2"] },
        { TerminalArgumentForm.Value, ["3"] },
        { TerminalArgumentForm.Fold, ["H.F"] },
        { TerminalArgumentForm.SeededFold, ["100, H.F"] },
        { TerminalArgumentForm.SelectedFold, ["100, H.F, H.R"] },
        { TerminalArgumentForm.KeySelector, ["x => x"] },
        { TerminalArgumentForm.ElementSelectors, ["x => x, x => x"] },
        { TerminalArgumentForm.Second, ["new[] { 3, 5 }", "a"] },
    };

    public static int Interceptors(TerminalKind kind, string[] chains) =>
        2 * Arguments[TerminalForms.Argument(kind)].Length * chains.Sum(chain => chain.Length + 1);

    public static string Source(TerminalKind kind, string[] chains)
    {
        var sites = (from overList in new[] { false, true } from chain in chains select (chain, overList)).ToList();
        var calls = new StringBuilder(Header);
        var classes = new StringBuilder();
        for (var index = 0; index < sites.Count; index++)
        {
            var (chain, overList) = sites[index];
            var copy = overList ? "new List<int>(source)" : "source";
            var counts = chain.Any(Counted) ? "0, 1, 3" : "0";
            calls.Append("H.Every([" + counts + "], (label, source, range, count) => S" + index + ".Run(label, " + copy
                + ", range, count));\n");
            classes.Append(Declaration(index, kind, chain, overList));
        }

        return calls.Append('\n').Append(Runtime).Append('\n').Append(classes).ToString();
    }

    private static bool Counted(char letter) => letter is 'K' or 'T';

    private static string Declaration(int index, TerminalKind kind, string chain, bool overList)
    {
        var links = string.Concat(chain.Select((letter, at) => Link(letter, at)));
        var text = new StringBuilder("static class S" + index + "\n{\n    public static void Run(string label, "
            + (overList ? "List<int>" : "int[]") + " a, Range range, int count)\n    {\n");
        foreach (var argument in Arguments[TerminalForms.Argument(kind)])
        {
            text.Append("        H.Write(\"" + (overList ? "list." : "array.") + chain + " \" + label + \" "
                + argument.Replace("H.", string.Empty) + "\", () => a" + links + "." + TerminalForms.Method(kind) + "("
                + argument + "));\n");
        }

        return text.Append("    }\n}\n").ToString();
    }

    private static string Link(char letter, int at) => letter switch
    {
        'S' => ".Select(x => H.M(" + at + ", x))",
        'W' => ".Where(x => H.W(" + at + ", x))",
        'R' => ".Take(range)",
        'X' => ".Where((x, i) => H.W(" + at + ", x + i))",
        'Y' => ".Select((x, i) => H.M(" + at + ", x * 10 + i))",
        'E' => ".Take(^6..)",
        'B' => ".Take(..^1)",
        'F' => ".Take(0..8)",
        _ => (letter == 'K' ? ".Skip" : ".Take") + "(count)",
    };
}
