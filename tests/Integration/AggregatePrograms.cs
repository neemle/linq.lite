using System.Text;

namespace LinqLite.Integration.Tests;

internal static class AggregatePrograms
{
    public const int LongestChain = 4;

    public const string Func = "func";

    public const string Seed = "seed";

    public const string Selector = "selector";

    public const string Open = "open";

    private const int Calls = 3;

    private const string Header = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n"
        + "using System.Text;\n\n";

    private const string Runtime = """
        static class H
        {
            private static readonly StringBuilder trace = new();
            private static readonly int[] calls = new int[8];
            private static int armLink = -1;
            private static int armCall;
            private static int armKind;
            private static int[]? array;
            private static List<int>? list;

            public static void Arm(int link, int call, int kind)
            {
                Array.Clear(calls);
                (armLink, armCall, armKind) = (link, call, kind);
            }

            public static int[] ArrayOf(int[] data) => array = (int[])data.Clone();

            public static List<int> ListOf(int[] data) => list = new List<int>(data);

            private static void Enter(int link, string got)
            {
                trace.Append(' ').Append(link).Append(':').Append(got);
                var call = ++calls[link];
                if (link != armLink || call != armCall) return;
                if (armKind == 1) throw new InvalidOperationException("armed " + link);
                if (list != null)
                {
                    if (armKind == 2) list.Add(77);
                    else if (list.Count > 0) list.RemoveAt(list.Count - 1);
                }
                else if (array != null && array.Length > 0)
                {
                    array[armKind == 2 ? array.Length - 1 : 0] = 77;
                }
            }

            public static bool W<T>(int link, T x)
            {
                var value = (int)(object)x!;
                Enter(link, value.ToString());
                return (value & 3) != 3;
            }

            public static TOut S<TIn, TOut>(int link, TIn x)
            {
                var value = (int)(object)x!;
                Enter(link, value.ToString());
                return (TOut)(object)(value + 2);
            }

            public static T F<T>(int link, T total, T x)
            {
                Enter(link, total + "," + x);
                return (T)(object)unchecked((int)(object)total! * 31 + (int)(object)x!);
            }

            public static string? G<T>(int link, string? total, T x)
            {
                Enter(link, (total ?? "null") + "," + x);
                return total + ";" + x;
            }

            public static int R(int link, string? total)
            {
                Enter(link, total ?? "null");
                return total is null ? -1 : total.Length;
            }

            public static string Run(Func<object?> call)
            {
                trace.Clear();
                string outcome;
                try { outcome = "= " + (call() ?? "null"); }
                catch (Exception e)
                {
                    outcome = "! " + e.GetType().FullName + "|" + (e as ArgumentException)?.ParamName
                        + "|" + e.Message;
                }

                return trace + " " + outcome;
            }

            public static void Print(string label, Func<string> run) => Console.WriteLine(label + ":" + run());
        }
        """;

    private static readonly int[][] Data =
        [[], [4], [5, 5, 5], [3, 1, 2], [3, 7, 11, -1], [9, -4, 6, -4, 12, 0, -9]];

    public static IEnumerable<string> Chains() =>
        from length in Enumerable.Range(1, LongestChain)
        from bits in Enumerable.Range(0, 1 << length)
        select string.Concat(Enumerable.Range(0, length).Select(link => (bits >> link & 1) == 0 ? 'W' : 'S'));

    public static (string Chain, bool Generic)[] Sites(string form) =>
    [
        .. from generic in new[] { false, true }
           from chain in Chains()
           where form != Open || (generic && !chain.Contains('S'))
           select (chain, generic),
    ];

    public static string Source(string form, bool overList)
    {
        var text = new StringBuilder(Header);
        var sites = Sites(form);
        var root = overList ? "list" : "array";
        var data = string.Join(", ", Data.Select(values => "new int[] { " + string.Join(", ", values) + " }"));
        var seeds = form is Seed or Selector ? "null, \"seed\"" : "null";
        for (var index = 0; index < sites.Length; index++)
        {
            var (chain, generic) = sites[index];
            var arms = string.Join(", ", Arms(chain.Length).Select(Tuple));
            var label = "\"" + root + "." + form + "." + chain + (generic ? ".generic" : string.Empty)
                + " \" + string.Join(\",\", values) + \" \" + arm + \" \" + seed";
            text.Append("foreach (var values in new int[][] { " + data + " })\n");
            text.Append("foreach (var arm in new (int, int, int)[] { " + arms + " })\n");
            text.Append("foreach (var seed in new string?[] { " + seeds + " })\n");
            text.Append("H.Print(" + label + ", () => H.Run(() => S" + index + ".Run"
                + (generic ? "<int>" : string.Empty) + "(values, arm, seed)));\n");
        }

        text.Append('\n').Append(Runtime).Append('\n');
        for (var index = 0; index < sites.Length; index++)
        {
            text.Append(Declaration(index, form, sites[index].Chain, sites[index].Generic, overList));
        }

        return text.ToString();
    }

    private static string Tuple((int Link, int Call, int Kind) arm) =>
        "(" + arm.Link + ", " + arm.Call + ", " + arm.Kind + ")";

    private static IEnumerable<(int Link, int Call, int Kind)> Arms(int links) =>
    [
        (-1, 0, 0),
        .. from link in Enumerable.Range(0, links + 2)
           from call in Enumerable.Range(1, Calls)
           from kind in new[] { 1, 2, 3 }
           select (link, call, kind),
    ];

    private static string Declaration(int index, string form, string chain, bool generic, bool overList)
    {
        var element = generic ? "E" : "int";
        var expression = new StringBuilder("a");
        for (var link = 0; link < chain.Length; link++)
        {
            expression.Append(chain[link] == 'W'
                ? ".Where(x => H.W(" + link + ", x))"
                : ".Select(x => H.S<" + element + ", " + element + ">(" + link + ", x))");
        }

        expression.Append(".Aggregate(").Append(Arguments(form, chain.Length, element)).Append(')');
        var root = overList ? "H.ListOf(source)" : "H.ArrayOf(source)";
        var cast = generic
            ? "(" + (overList ? "List<E>" : "E[]") + ")(object)" + root
            : root;
        return "static class S" + index + "\n{\n    public static object? Run" + (generic ? "<E>" : string.Empty)
            + "(int[] source, (int Link, int Call, int Kind) arm, string? seed)\n    {\n"
            + "        var a = " + cast + ";\n"
            + "        H.Arm(arm.Link, arm.Call, arm.Kind);\n"
            + "        return " + expression + ";\n    }\n}\n";
    }

    private static string Arguments(string form, int links, string element)
    {
        var fold = "(t, x) => H.F(" + links + ", t, x)";
        var seeded = "seed, (t, x) => H.G(" + links + ", t, x)";
        return form switch
        {
            Func => fold,
            Seed => seeded,
            Selector => seeded + ", t => H.R(" + (links + 1) + ", t)",
            _ => "(" + element + ")(object)100, " + fold,
        };
    }
}
