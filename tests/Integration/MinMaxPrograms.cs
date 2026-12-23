using System.Text;

namespace LinqLite.Integration.Tests;

internal static class MinMaxPrograms
{
    public const int LongestChain = 4;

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

            private static void Enter(int link)
            {
                var call = ++calls[link];
                if (link != armLink || call != armCall) return;
                if (armKind == 1) throw new InvalidOperationException("armed");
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

            private static int Map(int link, int value) => (link & 1) == 0 ? value : ~value;

            public static bool W<T>(int link, T x)
            {
                var value = (int)(object)x!;
                Enter(link);
                trace.Append(" w").Append(link).Append(':').Append(value);
                return (value & 3) != 3;
            }

            public static TOut S<TIn, TOut>(int link, TIn x)
            {
                var value = (int)(object)x!;
                Enter(link);
                trace.Append(" s").Append(link).Append(':').Append(value);
                return (TOut)(object)Map(link, value);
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
    [
        [],
        [4],
        [5, 5, 5],
        [3, 1, 2],
        [int.MinValue, 1, int.MaxValue],
        [int.MaxValue, 2, int.MinValue],
        [int.MinValue, int.MinValue, 7, int.MinValue],
        [1, 2, int.MaxValue, int.MaxValue],
        [3, 7, 11, -1],
        [9, -4, 6, -4, 12, 0, -9],
    ];

    public static IEnumerable<string> Chains() =>
        from length in Enumerable.Range(1, LongestChain)
        from bits in Enumerable.Range(0, 1 << length)
        select string.Concat(Enumerable.Range(0, length).Select(link => (bits >> link & 1) == 0 ? 'W' : 'S'));

    public static (string Chain, bool Generic)[] Sites() =>
    [
        .. from generic in new[] { false, true }
           from chain in Chains()
           where !generic || chain.Contains('S')
           select (chain, generic),
    ];

    public static string Source(string method, bool overList)
    {
        var text = new StringBuilder(Header);
        var sites = Sites();
        var root = overList ? "list" : "array";
        var data = string.Join(", ", Data.Select(values => "new int[] { " + Literal(values) + " }"));
        for (var index = 0; index < sites.Length; index++)
        {
            var (chain, generic) = sites[index];
            var arms = string.Join(", ", Arms(chain.Length).Select(Tuple));
            var label = "\"" + root + "." + method + "." + chain + (generic ? ".generic" : string.Empty)
                + " \" + string.Join(\",\", values) + \" \" + arm";
            text.Append("foreach (var values in new int[][] { " + data + " })\n");
            text.Append("foreach (var arm in new (int, int, int)[] { " + arms + " })\n");
            text.Append("H.Print(" + label + ", () => H.Run(() => S" + index + ".Run"
                + (generic ? "<int>" : string.Empty) + "(values, arm)));\n");
        }

        text.Append('\n').Append(Runtime).Append('\n');
        for (var index = 0; index < sites.Length; index++)
        {
            text.Append(Declaration(index, method, sites[index].Chain, sites[index].Generic, overList));
        }

        return text.ToString();
    }

    private static string Tuple((int Link, int Call, int Kind) arm) =>
        "(" + arm.Link + ", " + arm.Call + ", " + arm.Kind + ")";

    private static string Literal(int[] values) => string.Join(", ", values.Select(Value));

    private static string Value(int value) => value switch
    {
        int.MinValue => "int.MinValue",
        int.MaxValue => "int.MaxValue",
        _ => value.ToString(System.Globalization.CultureInfo.InvariantCulture),
    };

    private static IEnumerable<(int Link, int Call, int Kind)> Arms(int links) =>
    [
        (-1, 0, 0),
        .. from link in Enumerable.Range(0, links)
           from call in Enumerable.Range(1, Calls)
           from kind in new[] { 1, 2, 3 }
           select (link, call, kind),
    ];

    private static string Declaration(int index, string method, string chain, bool generic, bool overList)
    {
        var element = generic ? "E" : "int";
        var lastSelect = chain.LastIndexOf('S');
        var expression = new StringBuilder("a");
        var current = element;
        for (var link = 0; link < chain.Length; link++)
        {
            if (chain[link] == 'W')
            {
                expression.Append(".Where(x => H.W(" + link + ", x))");
                continue;
            }

            var next = generic && link == lastSelect ? "int" : current;
            expression.Append(".Select(x => H.S<" + current + ", " + next + ">(" + link + ", x))");
            current = next;
        }

        expression.Append('.').Append(method).Append("()");
        var root = overList ? "H.ListOf(source)" : "H.ArrayOf(source)";
        return "static class S" + index + "\n{\n    public static object? Run" + (generic ? "<E>" : string.Empty)
            + "(int[] source, (int Link, int Call, int Kind) arm)\n    {\n"
            + "        var a = " + Cast(root, element, overList) + ";\n"
            + "        H.Arm(arm.Link, arm.Call, arm.Kind);\n"
            + "        return " + expression + ";\n    }\n}\n";
    }

    private static string Cast(string root, string element, bool overList) => element == "int"
        ? root
        : "(" + (overList ? "List<" : string.Empty) + element + (overList ? ">" : "[]") + ")(object)" + root;
}
