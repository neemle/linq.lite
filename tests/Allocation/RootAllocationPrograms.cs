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
    ];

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

        return WindowAllocationPrograms.Fill(calls.ToString(), sites.ToString());
    }

    private static string Named(string root, string chain, (string Method, string Arguments, bool Collects) terminal) =>
        root + " " + chain + " " + terminal.Method + "(" + terminal.Arguments + ")"
        + (terminal.Collects ? " collects" : " answers");
}
