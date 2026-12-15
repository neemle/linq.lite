using System.Text;

namespace LinqLite.Integration.Tests;

internal static class ElementTerminalPrograms
{
    public const int LongestChain = 4;

    private const string Header = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n"
        + "using System.Text;\n\n";

    private const string Runtime = """
        static class H
        {
            private static readonly StringBuilder trace = new();

            public static bool W<T>(int link, T x)
            {
                var value = (int)(object)x!;
                trace.Append(" w").Append(link).Append(':').Append(value);
                return value % 4 != 3;
            }

            public static TOut S<TIn, TOut>(int link, TIn x)
            {
                var value = (int)(object)x!;
                trace.Append(" s").Append(link).Append(':').Append(value);
                return (TOut)(object)(value + 10);
            }

            public static T V<T>(int value) => (T)(object)value;

            public static T[] Array<T>(int[] data)
            {
                var items = new T[data.Length];
                for (var index = 0; index < items.Length; index++) items[index] = V<T>(data[index]);
                return items;
            }

            public static List<T> List<T>(int[] data) => new(Array<T>(data));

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

    private static readonly int[][] Data = [[], [4], [1, 2], [1, 3, 5, 7, 2], [2, 6, 3, 1, 4, 8, 10, 12]];

    public static IEnumerable<string> Chains() =>
        from length in Enumerable.Range(1, LongestChain)
        from bits in Enumerable.Range(0, 1 << length)
        select string.Concat(Enumerable.Range(0, length).Select(link => (bits >> link & 1) == 0 ? 'W' : 'S'));

    public static int[] Arguments(string method) => method == "Contains"
        ? [.. Enumerable.Range(-2, 70)]
        : [int.MinValue, -3, -1, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, int.MaxValue];

    public static (string Chain, bool Generic)[] Sites() =>
        [.. Chains().SelectMany(chain => new[] { false, true }.Select(generic => (chain, generic)))];

    public static string Source(string method, bool overList)
    {
        var text = new StringBuilder(Header);
        var sites = Sites();
        var root = overList ? "list" : "array";
        var data = string.Join(", ", Data.Select(values => "new int[] { " + string.Join(", ", values) + " }"));
        var arguments = string.Join(", ", Arguments(method));
        for (var index = 0; index < sites.Length; index++)
        {
            var generic = sites[index].Generic ? ".generic" : string.Empty;
            var label = "\"" + root + "." + method + "." + sites[index].Chain + generic
                + " \" + string.Join(\",\", values) + \" \" + argument";
            text.Append("foreach (var values in new int[][] { " + data + " })\n");
            text.Append("foreach (var argument in new int[] { " + arguments + " })\n");
            text.Append("H.Print(" + label + ", () => H.Run(() => S" + index + ".Run"
                + (sites[index].Generic ? "<int>" : string.Empty) + "(values, argument)));\n");
        }

        text.Append('\n').Append(Runtime).Append('\n');
        for (var index = 0; index < sites.Length; index++)
        {
            text.Append(Declaration(index, method, sites[index].Chain, sites[index].Generic, overList));
        }

        return text.ToString();
    }

    private static string Declaration(int index, string method, string chain, bool generic, bool overList)
    {
        var element = generic ? "E" : "int";
        var expression = new StringBuilder("a");
        for (var link = 0; link < chain.Length; link++)
        {
            expression.Append(chain[link] == 'W'
                ? ".Where(x => H.W(" + link + ", x))"
                : ".Select(x => H.S<" + element + ", " + element + ">(" + link + ", x))");
        }

        var argument = method == "Contains" ? "H.V<" + element + ">(argument)" : "argument";
        expression.Append('.').Append(method).Append('(').Append(argument).Append(')');
        var root = (overList ? "H.List<" : "H.Array<") + element + ">(source)";
        return "static class S" + index + "\n{\n    public static object? Run" + (generic ? "<E>" : string.Empty)
            + "(int[] source, int argument)\n    {\n        var a = " + root + ";\n"
            + "        return " + expression + ";\n    }\n}\n";
    }
}
