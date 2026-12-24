using System.Text;

namespace LinqLite.Integration.Tests;

// Chains over a generated root: the fluent form is intercepted, the static form of the same chain is System.Linq's.
internal static class RootAllocationPrograms
{
    public static readonly string[] Roots =
    [
        "Enumerable.Range(3, 6)", "Enumerable.Range(3, 0)", "Enumerable.Repeat(5, 6)", "Enumerable.Repeat(5, 0)",
    ];

    public static readonly (string Name, string[] Links)[] Chains =
    [
        ("bare", []),
        ("select", ["Select:x => x + 1"]),
        ("select-select", ["Select:x => x + 1", "Select:x => x * 2"]),
        ("where", ["Where:x => x > 4"]),
        ("where-select", ["Where:x => x > 4", "Select:x => x + 1"]),
        ("select-where", ["Select:x => x + 1", "Where:x => x > 4"]),
        ("four", ["Select:x => x + 1", "Where:x => x > 4", "Select:x => x * 2", "Where:x => x > 11"]),
        ("raising", ["Select:x => Data.Passes(x + 2).GetHashCode()"]),
        ("null-selector", ["Select:(Func<int, int>)null!"]),
        ("null-predicate", ["Select:x => x + 1", "Where:(Func<int, bool>)null!"]),
    ];

    public static readonly (string Method, string Arguments, bool Collects)[] Terminals =
        [("Count", "", false), ("Sum", "", false), ("ToList", "", true)];

    public static readonly (string Row, string Root, string[] Links, string Method, string Arguments)[] Rows =
    [
        .. from root in Roots
           from chain in Chains
           from terminal in Terminals
           where chain.Links.Length > 0 || !terminal.Collects || !root.Contains("Range")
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
        root + " " + chain + " " + terminal.Method + (terminal.Arguments.Contains("=>") ? "-lambda" : "")
        + (terminal.Collects ? " collects" : " answers");
}
