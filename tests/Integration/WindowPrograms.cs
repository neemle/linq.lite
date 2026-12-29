using System.Text;
using LinqLite.Emit;

namespace LinqLite.Integration.Tests;

// Chains of Skip (K), Take (T), Select (S) and Where (W) over an array and a list, run for every pair of counts of a
// corpus that holds the values at which the reference changes its answer: zero and below, the length, and the sums
// that overflow int. Every selector and predicate writes its call to the trace.
internal static class WindowPrograms
{
    public static readonly string[] Chains = ["K", "T", "KK", "KT", "TK", "TT", "KTK", "TKT", "KTKT", "TKTKT"];

    // The window over a select: entered by a count after a Select and by a Select after a window, then kept by every
    // further link, up to the lengths that take a second and a third carrier.
    public static readonly string[] Selected =
        ["SK", "ST", "KS", "TS", "SKK", "STK", "SSKT", "SKSK", "KSTS", "TSKSTK"];

    // Where after a window and after a window over a select: joined, followed by selects, and nested over a select.
    public static readonly string[] Filtered =
        ["KW", "TW", "KTW", "SKW", "KSW", "KWW", "KWSS", "SKWS", "TKWSW", "SKTWSWS", "KSSWWSWSW"];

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

            public static void Every(Action<string, int[], int, int> run)
            {
                foreach (var length in new[] { 0, 1, 2, 5 })
                {
                    var source = Made(length, 2, 3, 7);
                    var counts = Unique(
                        int.MinValue, -1, 0, 1, 2, length - 1, length, length + 1, int.MaxValue - 1, int.MaxValue);
                    foreach (var first in counts)
                        foreach (var second in counts)
                            run(length + " " + first + " " + second, source, first, second);
                }

                Long(run);
            }

            private static void Long(Action<string, int[], int, int> run)
            {
                foreach (var length in new[] { 9, 17, 40 })
                {
                    var source = Made(length, 7, 0, 41);
                    var counts = Unique(1, 3, 5, 8, length - 2);
                    foreach (var first in counts)
                        foreach (var second in counts)
                            run("long " + length + " " + first + " " + second, source, first, second);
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
                IEnumerable<int> items => "[" + string.Join(",", items) + "]",
                _ => value.ToString()!,
            };
        }
        """;

    private static readonly Dictionary<TerminalArgumentForm, string[]> Arguments = new()
    {
        { TerminalArgumentForm.None, [string.Empty] },
        { TerminalArgumentForm.Predicate, ["H.P"] },
        { TerminalArgumentForm.Index, ["int.MinValue", "-1", "0", "1", "4", "int.MaxValue"] },
        { TerminalArgumentForm.Value, ["3", "100"] },
        { TerminalArgumentForm.Fold, ["H.F"] },
        { TerminalArgumentForm.SeededFold, ["100, H.F"] },
        { TerminalArgumentForm.SelectedFold, ["100, H.F, H.R"] },
        { TerminalArgumentForm.KeySelector, ["x => x"] },
        { TerminalArgumentForm.ElementSelectors, ["x => x, x => x"] },
        { TerminalArgumentForm.Second, ["new[] { 3, 5 }", "a", "new System.Collections.Generic.HashSet<int>(a)"] },
    };

    public static int Calls(TerminalKind kind) => Arguments[TerminalForms.Argument(kind)].Length;

    public static (string Chain, bool OverList)[] Sites(string[] chains) =>
        [.. from overList in new[] { false, true } from chain in chains select (chain, overList)];

    public static string Source(TerminalKind kind, string[] chains)
    {
        var sites = Sites(chains);
        var text = new StringBuilder(Header);
        for (var index = 0; index < sites.Length; index++)
        {
            var copy = sites[index].OverList ? "new List<int>(source)" : "source";
            text.Append("H.Every((label, source, first, second) => S" + index + ".Run(label, " + copy
                + ", first, second));\n");
        }

        text.Append('\n').Append(Runtime).Append('\n');
        for (var index = 0; index < sites.Length; index++)
        {
            text.Append(Declaration(index, kind, sites[index].Chain, sites[index].OverList));
        }

        return text.ToString();
    }

    private static string Declaration(int index, TerminalKind kind, string chain, bool overList)
    {
        var links = string.Concat(chain.Select((letter, at) => Link(letter, at, chain[..at].Count(Counted) % 2)));
        var label = (overList ? "list." : "array.") + chain + " ";
        var text = new StringBuilder("static class S" + index + "\n{\n    public static void Run(string label, "
            + (overList ? "List<int>" : "int[]") + " a, int first, int second)\n    {\n");
        var call = "." + TerminalForms.Method(kind) + "(";
        foreach (var argument in Arguments[TerminalForms.Argument(kind)])
        {
            text.Append("        H.Write(\"" + label + "\" + label + \" " + argument.Replace("H.", string.Empty)
                + "\", () => a" + links + call + argument + "));\n");
        }

        return text.Append("    }\n}\n").ToString();
    }

    private static bool Counted(char letter) => letter is 'K' or 'T';

    private static string Link(char letter, int at, int count) => letter switch
    {
        'S' => ".Select(x => H.M(" + at + ", x))",
        'W' => ".Where(x => H.W(" + at + ", x))",
        _ => (letter == 'K' ? ".Skip(" : ".Take(") + (count == 0 ? "first" : "second") + ")",
    };
}
