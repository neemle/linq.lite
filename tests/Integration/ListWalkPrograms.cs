using System.Text;
using LinqLite.Emit;

namespace LinqLite.Integration.Tests;

internal static class ListWalkPrograms
{
    public const int LongestChain = 4;

    private const string Header = "using System;\nusing System.Collections;\nusing System.Collections.Generic;\n"
        + "using System.Linq;\nusing System.Text;\n\n";

    private const string Runtime = """
        static class H
        {
            private static IList list = new List<int>();
            private static int lambdaToChange;
            private static int callToChangeAt;
            private static int change;
            private static int stageLevel;
            private static int terminalLevel;
            private static readonly int[] calls = new int[8];
            private static readonly StringBuilder trace = new();

            public static void Site(string label, int lambdas, Func<List<int>, string> run)
            {
                foreach (var (stages, terminal) in new[] { (0, 0), (3, 4) })
                {
                    stageLevel = stages;
                    terminalLevel = terminal;
                    var unchanged = Once(label + " " + stages, run, -1, 0, 0);
                    for (var lambda = 0; lambda < lambdas; lambda++)
                        foreach (var at in Numbers(unchanged[lambda]))
                            for (var kind = 0; kind < 5; kind++)
                                Once(label + " " + stages, run, lambda, at, kind);
                }
            }

            public static string Show(object? value) => value switch
            {
                null => "null",
                IList items => "[" + Join(items) + "]#" + items.Count,
                _ => value.ToString()!,
            };

            public static bool W<T>(int lambda, T x)
            {
                var value = (int)(object)x!;
                Enter(lambda, value);
                return value % 10 >= stageLevel;
            }

            public static bool P<T>(int lambda, T x)
            {
                var value = (int)(object)x!;
                Enter(lambda, value);
                return value % 10 >= terminalLevel;
            }

            public static TOut S<TIn, TOut>(int lambda, TIn x)
            {
                var value = (int)(object)x!;
                Enter(lambda, value);
                return (TOut)(object)(value + 10);
            }

            public static List<int> O(int lambda)
            {
                Enter(lambda, 7);
                return (List<int>)list;
            }

            public static T F<T, TIn>(int lambda, T total, TIn x)
            {
                var value = (int)(object)x!;
                Enter(lambda, value);
                return (T)(object)(((int)(object)total! * 3 + value) % 1009);
            }

            public static int R(int lambda, int total)
            {
                Enter(lambda, total);
                return total + 1000;
            }

            private static IEnumerable<int> Numbers(int last) =>
                new[] { 1, 2, 3, last }.Where(at => at > 0 && at <= last).Distinct();

            private static int[] Once(string label, Func<List<int>, string> run, int lambda, int at, int kind)
            {
                var items = new List<int> { 1, 2, 3, 4, 5 };
                list = items;
                lambdaToChange = lambda;
                callToChangeAt = at;
                change = kind;
                Array.Clear(calls);
                trace.Clear();
                string outcome;
                try { outcome = "= " + run(items); }
                catch (Exception e)
                {
                    outcome = "! " + e.GetType().FullName + "|" + (e as ArgumentException)?.ParamName + "|" + e.Message;
                }

                Console.WriteLine(label + " " + lambda + "." + at + "." + kind + ":" + trace + " " + outcome
                    + " [" + Join(items) + "]");
                return (int[])calls.Clone();
            }

            private static string Join(IList items)
            {
                var text = new StringBuilder();
                foreach (var item in items) text.Append(item).Append(',');
                return text.ToString();
            }

            private static void Enter(int lambda, int value)
            {
                trace.Append(' ').Append(lambda).Append(':').Append(value);
                calls[lambda]++;
                if (lambda == lambdaToChange && calls[lambda] == callToChangeAt) Change();
            }

            private static void Change()
            {
                switch (change)
                {
                    case 0:
                        list.Add(100);
                        break;
                    case 1:
                        list.Insert(0, 101);
                        break;
                    case 2:
                        if (list.Count > 0) list.RemoveAt(0);
                        break;
                    case 3:
                        list.Clear();
                        break;
                    default:
                        if (list.Count > 0) list[list.Count - 1] = 107;
                        break;
                }
            }
        }
        """;

    // Windows of Skip (K) and Take (T): their terminal lambdas change the list under the window's own walk.
    // The same around a Select (S), where the selector changes it too; Z is Skip(0) and N is Skip(-1), which over a
    // list select leave that select and its enumerator with the version check.
    private static readonly string[] Windows =
    [
        "K", "T", "KK", "KT", "TK", "TT",
        "SK", "ST", "KS", "TS", "SKK", "STK", "SSKT", "SKSK",
        "SZ", "SN", "SZZ", "SZS", "SSNZ", "SZK", "ZS",

        // Where (W) over a window walks the window; after a dead Skip over a list select it is the list where.
        "KW", "TW", "KTW", "KWS", "KWW", "KSW", "KWSW", "KWSWS", "SKW", "STWS", "SKWSW", "SZW", "SNW", "SZWS",
        "SNWSW",

        // Skip and Take over a where and a where-select walk the list through the source class of their answer.
        "WK", "WT", "WKK", "WKT", "WTK", "WSK", "WST", "WZ", "WN", "WZZ", "WSZ", "WZW", "WSNW",
        "WKW", "WTW", "WKWS", "WSKWS",
        "SWK", "SWT", "SWSK", "SWST", "KWK", "KWT", "KWSK", "KWST", "SKWK", "SKWT", "WKWK", "WKWT",
        "SZWK", "SZWT", "SNWSK", "WZWK", "WKWZ", "WTWKW",

        "WKS", "WTS", "WSKS", "WKSK", "WKST", "WKSZ", "WZSK", "WKSW", "WKSWK", "WKSWS", "SWKS", "KWKS", "SZWKS",
    ];

    // Append (A), Prepend (P) and Concat: C of the walked list itself, V of a one-item array. An item or operand is
    // taken at its link, after the source is read, and changes the list there as a lambda does. Only the terminals
    // with a unit are intercepted, never at a generic call site. One chain for every class of source a wrapper stands
    // over, then one wrapper over another, Where and Select over each wrapper class, Skip and Take over a wrapper, and
    // the wrappers behind an index link (X).
    private static readonly string[] Sources =
        ["", "W", "S", "WS", "SW", "SWS", "X", "XS", "K", "SK", "WK", "KW", "KWS", "WKS"];

    private static readonly string[] Ends = ["A", "P", "AA", "C", "CC"];

    private static readonly string[] Stacked =
    [
        "CA", "CP", "CCA", "CCP", "CAA", "CCAA", "AC", "AAC", "ACC", "AACC",
        "AW", "AAW", "CW", "CCW", "AS", "AAS", "CS", "CCS", "AWS", "AAWS", "CWS", "CCWS",
    ];

    private static readonly string[] Wrappers =
    [
        .. Sources.SelectMany(source => Ends, (source, end) => source + end), .. Stacked,
        "V", "XV", "KXA", "KXP", "KXV",
        "AK", "AT", "PK", "PT", "CK", "CT", "AAK", "AAT", "CCK", "CCT",
    ];

    private static readonly string[] Indexes =
        [
            "X", "XS", "KX", "KXS", "KXW", "KXWS", "SKX", "WKX", "WKSX", "AX", "VX", "XK", "XT", "XZ", "XKT", "XSK",
            "XST", "XSZ", "XZSK", "XSZSK", "XKW", "XWK", "KXK", "KXT", "AAX", "CCX",
        ];

    private static readonly Dictionary<char, string> Counts = new()
    {
        { 'K', ".Skip(1)" }, { 'T', ".Take(3)" }, { 'Z', ".Skip(0)" }, { 'N', ".Skip(-1)" },
    };

    public static IEnumerable<string> Chains() =>
        (from length in Enumerable.Range(1, LongestChain)
         from bits in Enumerable.Range(0, 1 << length)
         select string.Concat(Enumerable.Range(0, length).Select(link => (bits >> link & 1) == 0 ? 'W' : 'S')))
        .Concat(Windows)
        .Concat(Wrappers)
        .Concat(Indexes);

    public static OperatorKind[] Operators(string chain) => [.. chain.Select(Operator)];

    private static OperatorKind Operator(char link) => link switch
    {
        'W' => OperatorKind.Where,
        'S' => OperatorKind.Select,
        'X' => OperatorKind.WhereIndexed,
        'A' => OperatorKind.Append,
        'P' => OperatorKind.Prepend,
        'C' or 'V' => OperatorKind.Concat,
        'T' => OperatorKind.Take,
        _ => OperatorKind.Skip,
    };

    public static (string Chain, bool Generic)[] Sites(TerminalKind kind) =>
    [
        .. from generic in new[] { false, true }
           from chain in Chains()
           where Wrappers.Contains(chain) || Indexes.Contains(chain)
               ? !generic && UnitTable.Fold(RootKind.List, Operators(chain), kind).Accepted
               : (!generic || !TerminalForms.OverInt(kind) || chain.Contains('S'))
                   && (!generic || !TerminalForms.Keys(kind) || !chain.Contains('S') || chain.All(Delegated))
           select (chain, generic),
    ];

    public static string Source(TerminalKind kind)
    {
        var sites = Sites(kind);
        var text = new StringBuilder(Header);
        for (var index = 0; index < sites.Length; index++)
        {
            var (chain, generic) = sites[index];
            var label = (generic ? "generic." : "closed.") + kind + "." + chain;
            var lambdas = chain.Length
                + FormSignatures.Of(TerminalForms.Argument(kind)).Arguments.Count(argument => argument.Checked);
            text.Append("H.Site(\"" + label + "\", " + lambdas + ", S" + index + ".Run" + (generic ? "<int>" : "")
                + ");\n");
        }

        text.Append('\n').Append(Runtime).Append('\n');
        for (var index = 0; index < sites.Length; index++)
        {
            text.Append(Declaration(index, kind, sites[index].Chain, sites[index].Generic));
        }

        return text.ToString();
    }

    private static bool Delegated(char link) => link is 'W' or 'S';

    private static string Keying(int lambda, string element) =>
        "x => H.S<" + element + ", " + element + ">(" + lambda + ", x)";

    private static string Argument(TerminalKind kind, string chain, string element) =>
        TerminalForms.Argument(kind) switch
        {
            TerminalArgumentForm.Predicate => "x => H.P(" + chain.Length + ", x)",
            TerminalArgumentForm.Index => "1",
            TerminalArgumentForm.Value => "(" + element + ")(object)" + (3 + 10 * chain.Count(link => link == 'S')),
            TerminalArgumentForm.Fold => Folding(chain.Length),
            TerminalArgumentForm.SeededFold => "100, " + Folding(chain.Length),
            TerminalArgumentForm.SelectedFold =>
                "100, " + Folding(chain.Length) + ", x => H.R(" + (chain.Length + 1) + ", x)",
            TerminalArgumentForm.KeySelector => Keying(chain.Length, element),
            TerminalArgumentForm.ElementSelectors => Keying(chain.Length, element) + ", "
                + Keying(chain.Length + 1, element),
            TerminalArgumentForm.Second => "new[] { default(" + element + ")! }",
            _ => string.Empty,
        };

    private static string Folding(int lambda) => "(x, y) => H.F(" + lambda + ", x, y)";

    private static string? Kept(char link, int at)
    {
        var item = "H.S<int, int>(" + at + ", 7)";
        return link switch
        {
            'A' or 'P' => "." + Operator(link) + "(" + item + ")",
            'C' => ".Concat(H.O(" + at + "))",
            'V' => ".Concat(new[] { " + item + " })",
            'W' => ".Where(x => H.W(" + at + ", x))",
            'X' => ".Where((x, i) => H.W(" + at + ", x))",
            _ => Counts.GetValueOrDefault(link),
        };
    }

    private static string Declaration(int index, TerminalKind kind, string chain, bool generic)
    {
        var element = generic ? "E" : "int";
        var lastSelect = chain.LastIndexOf('S');
        var expression = new StringBuilder("a");
        var current = element;
        for (var link = 0; link < chain.Length; link++)
        {
            if (Kept(chain[link], link) is { } kept)
            {
                expression.Append(kept);
                continue;
            }

            var next = TerminalForms.OverInt(kind) && link == lastSelect ? "int" : current;
            expression.Append(".Select(x => H.S<" + current + ", " + next + ">(" + link + ", x))");
            current = next;
        }

        var argument = Argument(kind, chain, current);
        expression.Append("." + TerminalForms.Method(kind) + "(" + argument + ")");
        // A dictionary's key takes no null, so a generic site that keys by its element says so.
        var constraint = generic && TerminalForms.Keys(kind) ? " where E : notnull" : "";
        return "static class S" + index + "\n{\n    public static string Run" + (generic ? "<E>" : "") + "(List<"
            + element + "> a)" + constraint + " =>\n        H.Show(" + expression + ");\n}\n";
    }
}
