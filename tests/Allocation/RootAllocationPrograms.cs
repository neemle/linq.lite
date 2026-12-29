using System.Text;

namespace LinqLite.Integration.Tests;

// Chains over a generated root: the fluent form is intercepted, the static form of the same chain is System.Linq's.
internal static class RootAllocationPrograms
{
    public static readonly string[] Roots =
    [
        "Enumerable.Range(3, 6)", "Enumerable.Range(3, 0)", "Enumerable.Repeat(5, 6)", "Enumerable.Repeat(5, 0)",
    ];

    private static readonly string[] Proven = ["((IEnumerable<int>)Data.Array)", "Data.List.AsEnumerable()"];

    // The states the root call and one link make: they take every terminal, the longer chains the first three.
    private static readonly string[] Near = ["bare", "select", "where"];

    public static readonly (string Name, string[] Links)[] Chains =
    [
        ("bare", []),
        ("select", ["Select:x => x + 1"]),
        ("select-select", ["Select:x => x + 1", "Select:x => x * 2"]),
        ("where", ["Where:x => x > 4"]),
        ("where-select", ["Where:x => x > 4", "Select:x => x + 1"]),
        ("select-where", ["Select:x => x + 1", "Where:x => x > 4"]),
        ("four", ["Select:x => x + 1", "Where:x => x > 4", "Select:x => x * 2", "Where:x => x > 11"]),
        ("skip", ["Skip:2"]),
        ("take", ["Take:2"]),
        ("collapsed-skip", ["Select:x => x + 1", "Skip:99"]),
        ("collapsed-take", ["Take:0", "Select:x => x + 1"]),
        ("narrowed-four", ["Skip:1", "Select:x => x + 1", "Take:3", "Select:x => x * 2", "Skip:1"]),
        ("where-skip-take", ["Where:x => x > 3", "Skip:1", "Take:2"]),
        ("raising", ["Select:x => Data.Passes(x + 2).GetHashCode()"]),
        ("null-selector", ["Select:(Func<int, int>)null!"]),
        ("null-predicate", ["Select:x => x + 1", "Where:(Func<int, bool>)null!"]),
    ];

    public static readonly (string Method, string Arguments, bool Collects)[] Terminals =
    [
        ("Count", "", false), ("Sum", "", false), ("ToList", "", true), ("ToArray", "", true), ("Min", "", false),
        ("Max", "", false), ("Aggregate", "(sum, x) => sum + x", false), ("Aggregate", "7, (sum, x) => sum + x", false),
        ("Aggregate", "7, (sum, x) => sum + x, sum => sum * 2", false), ("Any", "", false), ("First", "", false),
        ("FirstOrDefault", "", false), ("Last", "", false), ("Single", "", false), ("ElementAt", "1", false),
        ("ElementAt", "90", false), ("ElementAtOrDefault", "90", false), ("Contains", "4", false),
        ("Count", "x => x > 4", false), ("Any", "x => x > 4", false), ("All", "x => x > 0", false),
        ("First", "x => x > 4", false), ("Last", "x => x > 4", false), ("Single", "x => x == 4", false),
    ];

    // The filled generated roots alone take the wrappers: over an empty one the chain goes on as System.Linq's own.
    private static readonly string[] Filled = ["Enumerable.Range(3, 6)", "Enumerable.Repeat(5, 6)"];

    private static readonly string[] Collections = ["Data.Array", "Data.List"];

    private static readonly (string Name, string[] Links)[] Wrapped =
    [
        ("append", ["Append:1"]),
        ("prepend-append", ["Prepend:1", "Append:2"]),
        ("concat", ["Concat:Data.Array"]),
        ("concat-list", ["Concat:Data.List"]),
        ("select-append", ["Select:x => x + 1", "Append:1"]),
        ("concat-range", ["Concat:Enumerable.Range(7, 3)"]),
        ("where-concat-repeat", ["Where:x => x > 2", "Concat:Enumerable.Repeat(7, 3)"]),
    ];

    private static readonly (string Method, string Arguments, bool Collects)[] Parted =
    [
        .. Terminals.Where((terminal, at) => at < 3 || terminal.Method is "Contains" or "Last" or "ElementAt"),
    ];

    public static readonly (string Row, string Root, string[] Links, string Method, string Arguments)[] Rows =
    [
        .. from root in Roots
           from chain in Chains
           from terminal in Terminals
           where Array.IndexOf(Terminals, terminal) < 3 || Near.Contains(chain.Name)
           select (Named(root, chain.Name, terminal), root, chain.Links, terminal.Method, terminal.Arguments),
        .. from root in Proven
           from chain in Chains
           where chain.Name is "select" or "where"
           from terminal in Terminals.Take(3)
           select (Named(root, chain.Name, terminal), root, chain.Links, terminal.Method, terminal.Arguments),
        .. from root in Filled
           from chain in Wrapped
           from terminal in Parted
           select (Named(root, chain.Name, terminal), root, chain.Links, terminal.Method, terminal.Arguments),
        .. from root in Collections
           from chain in Wrapped
           where chain.Name is "concat-range" or "where-concat-repeat"
           from terminal in Parted
           select (Named(root, chain.Name, terminal), root, chain.Links, terminal.Method, terminal.Arguments),
    ];

    public const int GenericRows = 12;

    private const string Generic = """
        static class G
        {
            public static void Run<T>(string name, T x, T y)
            {
                Cost.Row(name + " repeat count answers", () => { _ = Enumerable.Repeat(x, 6).Count(); return null; },
                    () => { _ = Enumerable.Count(Enumerable.Repeat(x, 6)); return null; });
                Cost.Row(name + " repeat select last answers",
                    () => { _ = Enumerable.Repeat(x, 6).Select(v => v).Skip(2).Last(); return null; },
                    () => { _ = Enumerable.Last(Enumerable.Skip(
                        Enumerable.Select(Enumerable.Repeat(x, 6), v => v), 2)); return null; });
                Cost.Row(name + " repeat toarray collects",
                    () => { _ = Enumerable.Repeat(x, 6).ToArray(); return null; },
                    () => { _ = Enumerable.ToArray(Enumerable.Repeat(x, 6)); return null; });
                Cost.Row(name + " range select count answers",
                    () => { _ = Enumerable.Range(1, 6).Select(i => Data.List[i]).Select(i => default(T))
                        .Count(); return null; },
                    () => { _ = Enumerable.Count(Enumerable.Select(Enumerable.Select(
                        Enumerable.Range(1, 6), i => Data.List[i]), i => default(T))); return null; });
                Cost.Row(name + " range where select tolist collects",
                    () => { _ = Enumerable.Range(1, 6).Where(i => i > 2).Select(i => default(T))
                        .ToList(); return null; },
                    () => { _ = Enumerable.ToList(Enumerable.Select(Enumerable.Where(
                        Enumerable.Range(1, 6), i => i > 2), i => default(T))); return null; });
                Cost.Row(name + " range null selector answers",
                    () => { _ = Enumerable.Range(1, 6).Select((Func<int, T>)null!).Count(); return null; },
                    () => { _ = Enumerable.Count(Enumerable.Select(
                        Enumerable.Range(1, 6), (Func<int, T>)null!)); return null; });
            }
        }
        """;

    public static string Source()
    {
        var calls = new StringBuilder();
        var sites = new StringBuilder();
        for (var index = 0; index < Rows.Length; index++)
        {
            var (row, root, links, method, arguments) = Rows[index];
            calls.Append("S" + index + ".Run(\"" + row + "\");\n");
            sites.Append(WindowAllocationPrograms.Site(index, root, links, method, arguments));
        }

        calls.Append("G.Run<int>(\"number\", 3, 4);\nG.Run<string>(\"text\", \"a\", \"b\");\n");
        return WindowAllocationPrograms.Fill(calls.ToString(), sites + Generic);
    }

    private static string Named(string root, string chain, (string Method, string Arguments, bool Collects) terminal) =>
        root + " " + chain + " " + terminal.Method + "(" + terminal.Arguments + ")"
        + (terminal.Collects ? " collects" : " answers");
}
