using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

// Count, Any and All with a predicate over one chain per partition state of the table: windows, select windows, where
// over them, skip-takes over the where states and where over those. Every chain is one call site per root, so the
// same site answers a real predicate, a null one and a real one again.
public sealed class PredicatePartitionTests
{
    private static readonly (string Name, string Links)[] Chains =
    [
        ("window-skip", ".Skip(k)"),
        ("window-take", ".Take(t)"),
        ("window", ".Skip(k).Take(t)"),
        ("select-window", ".Select(s).Skip(k).Take(t)"),
        ("window-select", ".Skip(k).Take(t).Select(s)"),
        ("window-where", ".Skip(k).Take(t).Where(H.W)"),
        ("window-where-select", ".Skip(k).Take(t).Where(H.W).Select(s)"),
        ("select-window-where", ".Select(s).Skip(k).Take(t).Where(H.W)"),
        ("where-skip", ".Where(H.W).Skip(k)"),
        ("where-take", ".Where(H.W).Take(t)"),
        ("where-skip-take", ".Where(H.W).Skip(k).Take(t)"),
        ("where-take-skip", ".Where(H.W).Take(t).Skip(k)"),
        ("where-select-skip", ".Where(H.W).Select(s).Skip(k)"),
        ("where-select-take-skip", ".Where(H.W).Select(s).Take(t).Skip(k)"),
        ("skip-where", ".Where(H.W).Skip(k).Where(H.V)"),
        ("skip-take-where-select", ".Where(H.W).Skip(k).Take(t).Where(H.V).Select(s)"),
        ("take-skip-where", ".Where(H.W).Take(t).Skip(k).Where(H.V)"),
    ];

    private const string Header = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n"
        + "using System.Text;\n\n";

    // Every lambda throws once the terminal predicate has given the deciding answer, and that answer also changes the
    // list, so that one more read of it is seen: by the trace of its Count and indexer, or by its version check.
    private const string Runtime = """
        static class H
        {
            public static readonly StringBuilder Trace = new();

            private static List<int>? source;

            private static bool decided;

            private static int calls;

            private static int decideAt;

            public static void Every(int[] lengths, Action<string, int, int, int> run)
            {
                foreach (var length in lengths)
                {
                    var counts = new List<int>();
                    foreach (var count in new[] { -1, 0, 1, length - 1, length, length + 1, int.MaxValue })
                        if (!counts.Contains(count)) counts.Add(count);
                    foreach (var k in counts)
                        foreach (var t in counts)
                            run(length + " " + k + " " + t, length, k, t);
                }
            }

            public static int[] Array(int length)
            {
                var items = new int[length];
                for (var i = 0; i < length; i++) items[i] = i + 1;
                return items;
            }

            public static List<int> List(int length)
            {
                var items = new Traced();
                items.AddRange(Array(length));
                return items;
            }

            public static void Write(string label, object a, int at, Func<object> go)
            {
                Trace.Clear();
                source = a as List<int>;
                (decided, calls, decideAt) = (false, 0, at);
                string outcome;
                try { outcome = "= " + go(); }
                catch (Exception e)
                {
                    outcome = "! " + e.GetType().Name + " " + (e as ArgumentException)?.ParamName;
                }

                Console.WriteLine(label + " " + outcome + Trace);
            }

            public static bool W(int x) => Called(" w", x) && x != 2;

            public static bool V(int x) => Called(" v", x) && x != 4;

            public static int S(int x) => Called(" s", x) ? x * 10 : 0;

            public static bool Count(int x) => Called(" p", x) && x % 3 != 0;

            public static bool Any(int x) => Called(" p", x) && Decides();

            public static bool All(int x) => Called(" p", x) && !Decides();

            private static bool Called(string lambda, int x)
            {
                if (decided) throw new NotSupportedException("called after the answer");
                Trace.Append(lambda).Append(x);
                return true;
            }

            private static bool Decides()
            {
                if (++calls != decideAt) return false;
                decided = true;
                source?.Add(0);
                return true;
            }
        }

        class Traced : List<int>, IList<int>
        {
            int ICollection<int>.Count
            {
                get
                {
                    H.Trace.Append(" C");
                    return base.Count;
                }
            }

            int IList<int>.this[int index]
            {
                get
                {
                    H.Trace.Append(" i").Append(index);
                    return base[index];
                }

                set => throw new NotSupportedException();
            }
        }


        """;

    // The decision falls on the first delivered element, on the second, or never. Count has no deciding element.
    [Theory]
    [InlineData("Count", "0")]
    [InlineData("Any", "1, 2, 0")]
    [InlineData("All", "1, 2, 0")]
    public void APredicateTerminalOverAPartitionAnswersAndCallsAsSystemLinqDoes(string terminal, string decisions)
    {
        var run = new StringBuilder();
        foreach (var (site, root, _) in Sites())
        {
            run.Append("H.Every(new[] { 0, 1, 5 }, (of, n, k, t) =>\n{\n")
                .Append("    foreach (var at in new[] { " + decisions + " })\n    {\n")
                .Append("        var a = H." + root + "(n);\n")
                .Append("        S" + site + ".Run(of + \" \" + at, a, at, k, t, H.S, H." + terminal + ");\n")
                .Append("    }\n});\n");
        }

        var result = Intercepted(terminal, run.ToString());

        Assert.DoesNotContain("NotSupportedException", result.Output, StringComparison.Ordinal);
        Assert.DoesNotContain("InvalidOperationException", result.Output, StringComparison.Ordinal);
        Assert.Contains(" s1 p10", result.Output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Count")]
    [InlineData("Any")]
    [InlineData("All")]
    public void ANullPredicateOverAPartitionRaisesAfterTheLinksAndTheSiteAnswersAgain(string terminal)
    {
        var run = new StringBuilder();
        foreach (var (site, root, name) in Sites())
        {
            var of = "\"" + name + " \" + of + ";
            run.Append("H.Every(new[] { 0, 5 }, (of, n, k, t) =>\n{\n")
                .Append("    var a = H." + root + "(n);\n")
                .Append("    S" + site + ".Run(" + of + "\" null\", a, 1, k, t, H.S, null!);\n")
                .Append("    S" + site + ".Run(" + of + "\" earlier\", a, 1, k, t, null!, null!);\n")
                .Append("    S" + site + ".Run(" + of + "\" again\", a, 1, k, t, H.S, H." + terminal + ");\n")
                .Append("});\n");
        }

        var lines = Intercepted(terminal, run.ToString()).Output.Split('\n');

        var missing = lines.Where(line => line.Contains(" null ", StringComparison.Ordinal)).ToList();
        Assert.NotEmpty(missing);
        const string Raised = "! ArgumentNullException predicate";
        Assert.All(missing, line => Assert.EndsWith(Raised, line, StringComparison.Ordinal));
        Assert.All(
            lines.Where(line => line.Contains(" earlier ", StringComparison.Ordinal)),
            line => Assert.EndsWith(
                "! ArgumentNullException " + (line.Contains("select", StringComparison.Ordinal) ? "selector"
                    : "predicate"),
                line,
                StringComparison.Ordinal));
        Assert.Contains(lines, line => line.Contains(" again = ", StringComparison.Ordinal)
            && line.Contains(" p", StringComparison.Ordinal));
    }

    private static IEnumerable<(int Site, string Root, string Name)> Sites() =>
        from overList in new[] { false, true }
        from chain in Chains.Index()
        select (chain.Index + (overList ? Chains.Length : 0), overList ? "List" : "Array", chain.Item.Name);

    // Every link and every terminal of every site is intercepted: a refused chain would compare System.Linq to itself.
    private static HarnessResult Intercepted(string terminal, string run)
    {
        var text = new StringBuilder(Header).Append(run).Append('\n').Append(Runtime);
        var links = 0;
        foreach (var (site, root, _) in Sites())
        {
            var type = root == "List" ? "List<int>" : "int[]";
            var call = "a" + Chains[site % Chains.Length].Links + "." + terminal + "(p)";
            links += Parity.Links(call);
            text.Append("static class S" + site + "\n{\n    public static void Run(string of, " + type
                + " a, int at, int k, int t, Func<int, int> s, Func<int, bool> p) =>\n"
                + "        H.Write(\"S" + site + " \" + of, a, at, () => " + call + ");\n}\n\n");
        }

        var result = Parity.Intercepted(text.ToString());

        Assert.Equal(links, Parity.InterceptorCount(result));
        return result;
    }
}
