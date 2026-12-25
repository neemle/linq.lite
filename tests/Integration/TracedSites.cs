using System.Text;

namespace LinqLite.Integration.Tests;

// One program that runs every call site over every data set and prints what its lambdas saw and what it answered.
internal static class TracedSites
{
    private const string Header = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n";

    private const string Runtime = """

        static class T
        {
            private static readonly System.Text.StringBuilder trace = new();

            public static bool W(int x)
            {
                trace.Append('w').Append(x);
                return (x & 3) != 3;
            }

            public static int S(int x)
            {
                trace.Append('s').Append(x);
                return x + 2;
            }

            public static bool P(int x)
            {
                trace.Append('p').Append(x);
                return x > 3;
            }

            public static readonly IEqualityComparer<int> C = new Traced();

            public static IEnumerable<int> Y(int[] values)
            {
                try
                {
                    foreach (var value in values)
                    {
                        trace.Append('y').Append(value);
                        yield return value;
                    }
                }
                finally
                {
                    trace.Append('z');
                }
            }

            public static int K(int x)
            {
                trace.Append('k').Append(x);
                return x % 7;
            }

            public static string Text(object? value) => value is Dictionary<int, int> map
                ? "{" + string.Join(",", map) + "} of " + map.EnsureCapacity(0)
                : value is IEnumerable<int> items
                ? "[" + string.Join(",", items) + "]"
                    + (value is HashSet<int> set ? " of " + set.EnsureCapacity(0) : "")
                : value?.ToString() ?? "null";

            private static string Room(object value) =>
                value is HashSet<int> set ? " of " + set.EnsureCapacity(0) : "";

            private sealed class Traced : IEqualityComparer<int>
            {
                public bool Equals(int x, int y)
                {
                    trace.Append('e').Append(x).Append('=').Append(y);
                    return x % 5 == y % 5;
                }

                public int GetHashCode(int x)
                {
                    trace.Append('h').Append(x);
                    return x % 5;
                }
            }

            public static int D()
            {
                trace.Append('d');
                return -7;
            }

            public static void Show(string label, Func<object?> call)
            {
                trace.Clear();
                string outcome;
                try { outcome = "= " + Text(call()); }
                catch (Exception e)
                {
                    outcome = "! " + e.GetType().FullName + "|" + (e as ArgumentException)?.ParamName;
                }

                Console.WriteLine(label + " " + trace + " " + outcome);
            }
        }
        """;

    private static readonly string[] Data =
        ["", "4", "3, 7", "5, 5, 5", "3, 1, 2, 9, 4", "1, 3, 7, 11, 0", "5, 5, 5, 5, 5, 5, 5, 5"];

    public static readonly string[] Chains =
    [
        ".Where(x => T.W(x))",
        ".Select(x => T.S(x))",
        ".Where(x => T.W(x)).Select(x => T.S(x))",
        ".Select(x => T.S(x)).Where(x => T.W(x))",
        ".Skip(1)",
        ".Take(2)",
        ".Skip(1).Select(x => T.S(x))",
        ".Where(x => T.W(x)).Skip(1)",
        ".Select(x => T.S(x)).Where(x => T.W(x)).Take(3)",
        ".Where((x, i) => T.W(x + i))",
        ".Select((x, i) => T.S(x) + i)",
        ".Append(9)",
        ".Prepend(3).Append(8)",
        ".Where(x => T.W(x)).Concat(new[] { 6, 3 })",
        ".Take(1..^1)",
    ];

    public static string Source(bool overList, string[] sites)
    {
        var text = new StringBuilder(Header);
        var root = overList ? "new List<int>(values)" : "(int[])values.Clone()";
        var data = string.Join(", ", Data.Select(values => "new int[] { " + values + " }"));
        for (var index = 0; index < sites.Length; index++)
        {
            text.Append("foreach (var values in new int[][] { " + data + " })\n{\n");
            text.Append("    var a = " + root + ";\n");
            text.Append("    T.Show(\"" + index + ":\" + string.Join(\",\", values), () => a");
            text.Append(sites[index] + ");\n}\n");
        }

        return text.Append(Runtime).ToString();
    }

    // Sites that are whole expressions, a root call among them: each runs once.
    public static string Calls(string[] sites) => Header
        + string.Concat(sites.Select((site, at) => "T.Show(\"" + at + "\", () => " + site + ");\n"))
        + Runtime;
}
