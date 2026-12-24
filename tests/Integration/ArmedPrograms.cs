using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

// Programs of one statement per armed row and root over the elements 1 to 5: every lambda call is traced, and the
// output is compared with System.Linq's.
internal static class ArmedPrograms
{
    private const string Header = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Text;

        int[] array = { 1, 2, 3, 4, 5 };
        List<int> list = new(array);


        """;

    private const string Runtime = """

        static class T
        {
            public static readonly StringBuilder Trace = new();

            public static int From;

            public static int Upto;

            public static int Only;

            public static void Write<R>(string label, int from, int upto, int only, Func<R> go)
            {
                Trace.Clear();
                (From, Upto, Only) = (from, upto, only);
                string outcome;
                try { outcome = "= " + Shown(go()); }
                catch (Exception e) { outcome = "! " + e.GetType().Name + " " + (e as ArgumentException)?.ParamName; }
                Console.WriteLine(label + " " + outcome + Trace);
            }

            private static object? Shown(object? value) =>
                value is IEnumerable<int> items ? string.Join(",", items) : value;
        }

        static class W
        {
            public static bool P(int x) => Handed(" p", x) != 2;

            public static bool Q(int x) => Handed(" q", x) > 0;

            public static bool X(int x, int i) => Handed(" x" + i + "@", x) != 2;

            public static int Y(int x, int i) => Handed(" y" + i + "@", x);

            public static bool M(int x) => Handed(" m", x) == T.Only;

            public static bool D(int x) => Handed(" m", x) - T.Only is 0 or 1;

            public static int U(int x) => Handed(" u", x);

            public static int F(int total, int x) => (total * 3) + Handed(" f" + total + ",", x);

            public static int R(int total)
            {
                T.Trace.Append(" r").Append(total);
                return total + 1000;
            }

            public static int G(int x)
            {
                T.Trace.Append(" g").Append(x);
                return x == T.Only ? x * 10 : throw new NotSupportedException();
            }

            public static int Handed(string lambda, int x)
            {
                T.Trace.Append(lambda).Append(x);
                return x >= T.From && x <= T.Upto ? x : throw new NotSupportedException();
            }
        }
        """;

    public static string Program(string statements) => Header + statements + Runtime;

    public static HarnessResult Run(IReadOnlyList<ArmedRow> rows, string terminal)
    {
        var text = new StringBuilder();
        var links = 0;
        foreach (var root in new[] { "array", "list" })
        {
            foreach (var row in rows)
            {
                var call = root + row.Links + "." + terminal;
                links += Parity.Links(call);
                text.Append("T.Write(\"" + call + "\", " + row.From + ", " + row.Upto + ", " + row.Only + ", () => "
                    + call + ");\n");
            }
        }

        var result = Parity.Intercepted(Program(text.ToString()));

        Assert.Equal(links, Parity.InterceptorCount(result));
        return result;
    }

    public static HarnessResult Answered(IReadOnlyList<ArmedRow> rows, string terminal)
    {
        var result = Run(rows, terminal);

        Assert.DoesNotContain("NotSupportedException", result.Output, StringComparison.Ordinal);
        return result;
    }

    public static IReadOnlyList<string> Lines(HarnessResult result) =>
        result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
}
