using System.Text;

namespace LinqLite.Integration.Tests;

// Chains of several links around a wrapper, a range or an index link, whose lambdas change the root or the operand.
internal static class StateChangePrograms
{
    public static readonly string[] Terminals =
    [
        "Count()", "Sum()", "ToList()", "ToArray()", "Any()", "First()", "FirstOrDefault()", "Last()",
        "LastOrDefault()", "ElementAt(2)", "ElementAtOrDefault(9)", "Contains(13)", "Single()", "Min()", "Max()",
        "Count(x => Q.P(7, x))", "Last(x => Q.P(7, x))", "Aggregate(0, (t, x) => Q.F(7, t, x))",
    ];

    public static readonly string[] Chains =
    [
        "a.Where(x => Q.W(0, x)).Append(7)",
        "a.Append(7).Where(x => Q.W(0, x))",
        "a.Prepend(7).Where(x => Q.W(0, x))",
        "a.Prepend(7).Select(x => Q.S(0, x))",
        "a.Select(x => Q.S(0, x)).Prepend(7).Append(8)",
        "a.Where(x => Q.W(0, x)).Concat(b)",
        "a.Concat(b).Where(x => Q.W(0, x))",
        "a.Concat(b).Select(x => Q.S(0, x))",
        "a.Select(x => Q.S(0, x)).Concat(b)",
        "a.Where(x => Q.W(0, x)).Concat(b).Select(x => Q.S(1, x))",
        "a.Where(x => Q.W(0, x)).Concat(b).Concat(a)",
        "a.Concat(a).Where(x => Q.W(0, x))",
        "a.Where(x => Q.W(0, x)).Append(7).Select(x => Q.S(1, x))",
        "a.Select(x => Q.S(0, x)).Append(7).Where(x => Q.W(1, x))",
        "a.Take(1..4).Where(x => Q.W(0, x))",
        "a.Where(x => Q.W(0, x)).Take(1..3)",
        "a.Where(x => Q.W(0, x)).Take(^3..)",
        "a.Where(x => Q.W(0, x)).Take(1..^1)",
        "a.Where(x => Q.W(0, x)).Take(^3..^1).Select(x => Q.S(1, x))",
        "a.Take(^3..).Select(x => Q.S(0, x))",
        "a.Select(x => Q.S(0, x)).Take(^3..^1)",
        "a.Take(1..^1).Where(x => Q.W(0, x))",
        "a.Select((x, i) => Q.S(0, x + i))",
        "a.Select((x, i) => Q.S(0, x + i)).Where(x => Q.W(1, x))",
        "a.Where(x => Q.W(0, x)).Select((x, i) => Q.S(1, x + i))",
        "a.Where((x, i) => Q.W(0, x + i)).Select(x => Q.S(1, x))",
    ];

    private const string Header = "using System;\nusing System.Collections;\nusing System.Collections.Generic;\n"
        + "using System.Linq;\nusing System.Text;\n\n";

    private const string Runtime = """
        static class Q
        {
            private static List<int> root = new();
            private static List<int> other = new();
            private static int lambdaToChange;
            private static int callToChangeAt;
            private static int change;
            private static int target;
            private static readonly int[] calls = new int[8];
            private static readonly StringBuilder trace = new();

            public static void Site(string label, Func<List<int>, List<int>, object?> run)
            {
                var unchanged = Once(label, run, -1, 0, 0, 0);
                foreach (var lambda in new[] { 0, 1, 7 })
                    foreach (var at in new[] { 1, 2, 4 })
                        for (var kind = 0; kind < 5; kind++)
                            for (var which = 0; which < 2; which++)
                                if (unchanged[lambda] >= at) Once(label, run, lambda, at, kind, which);
            }

            public static bool W(int lambda, int x)
            {
                Enter(lambda, x);
                return x % 3 != 2;
            }

            public static bool P(int lambda, int x)
            {
                Enter(lambda, x);
                return x % 2 == 1;
            }

            public static int S(int lambda, int x)
            {
                Enter(lambda, x);
                return x + 10;
            }

            public static int F(int lambda, int total, int x)
            {
                Enter(lambda, x);
                return (total * 3 + x) % 1009;
            }

            private static int[] Once(
                string label, Func<List<int>, List<int>, object?> run, int lambda, int at, int kind, int which)
            {
                root = new List<int> { 1, 2, 3, 4, 5, 6 };
                other = new List<int> { 21, 22, 23 };
                lambdaToChange = lambda;
                callToChangeAt = at;
                change = kind;
                target = which;
                Array.Clear(calls);
                trace.Clear();
                string outcome;
                try { outcome = "= " + Show(run(root, other)); }
                catch (Exception e)
                {
                    outcome = "! " + e.GetType().FullName + "|" + (e as ArgumentException)?.ParamName;
                }

                Console.WriteLine(label + " " + lambda + "." + at + "." + kind + "." + which + ":" + trace + " "
                    + outcome + " [" + Join(root) + "] [" + Join(other) + "]");
                return (int[])calls.Clone();
            }

            private static string Show(object? value) => value switch
            {
                null => "null",
                IList items => "[" + Join(items) + "]#" + items.Count,
                _ => value.ToString()!,
            };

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
                if (lambda == lambdaToChange && calls[lambda] == callToChangeAt) Change(target == 0 ? root : other);
            }

            private static void Change(List<int> list)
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

    public static string Source(string terminal)
    {
        var text = new StringBuilder(Header);
        for (var index = 0; index < Chains.Length; index++)
        {
            text.Append("Q.Site(\"" + index + "\", S" + index + ".Run);\n");
        }

        text.Append('\n').Append(Runtime).Append('\n');
        for (var index = 0; index < Chains.Length; index++)
        {
            text.Append("static class S" + index + "\n{\n    public static object? Run(List<int> a, List<int> b) =>\n"
                + "        " + Chains[index] + "." + terminal + ";\n}\n");
        }

        return text.ToString();
    }
}
