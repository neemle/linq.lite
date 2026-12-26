using System.Text;
using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class RowText
{
    public static string RowsName(string method) => "R" + method[1..];

    public static bool Keeps(TerminalKind terminal) =>
        terminal is TerminalKind.ToList or TerminalKind.ToArray or TerminalKind.ToHashSet
        || TerminalForms.Keys(terminal);

    public static string Run(string name, ChainGroup group) =>
        ".. Trace.Both<" + ChainText.RootType(group.First) + ">(" + RowsName(name) + ", " + name + ")";

    public static string Rows(string name, ChainGroup group)
    {
        var text = new StringBuilder("    private static Row<" + ChainText.RootType(group.First) + ">[] ");
        text.Append(RowsName(name)).Append("() =>\n    [\n");
        foreach (var chain in group.Chains)
        {
            text.Append("        ").Append(Row(chain)).Append(",\n");
        }

        return text.Append("    ];\n").ToString();
    }

    public static string Plain(string name, ChainSpec chain)
    {
        var keep = RowText.Keeps(chain.Terminal) ? KeepResult : string.Empty;
        var expression = ChainText.Expression(chain.Shape, null, "source", string.Empty, ExpressionOptions.Rows);
        return Head(name, chain) + "        try\n        {\n"
            + "            " + ChainText.RootType(chain) + " source = row.Source;\n"
            + "            var before = Trace.Snapshot(source);\n"
            + SlotValues.Declarations(chain.Shape)
            + Finish(chain, expression, keep)
            + Catch;
    }

    public static string Recorded(string id) =>
        "            return Trace.Record(" + id + ", Trace.Show(result) + Trace.Guard(source, result, before));\n";

    private static string Finish(ChainSpec chain, string expression, string keep) =>
        ArgumentSweep.Sweeps(chain)
            ? ArgumentSweep.Statements("row.Id", chain, expression, "row.Counts!")
            : "            var result = " + expression + ";\n" + keep + Recorded("row.Id");

    public static string Head(string name, ChainSpec chain) =>
        "    private static string " + name + "(Row<" + ChainText.RootType(chain) + "> row)\n    {\n"
        + "        Trace.Reset(row.PredicateThrowsOn, row.SelectorThrowsOn, row.TerminalThrowsAt,"
        + " row.TerminalDecidesAt, row.WhereAccepts);\n";

    private const string KeepResult = "            Trace.Keep(() => Trace.Show(result));\n";

    public const string Catch =
        "        }\n        catch (Exception e)\n        {\n"
        + "            return Trace.Record(row.Id, Trace.Failure(e));\n        }\n    }\n";

    private static string Row(ChainSpec chain)
    {
        var shape = chain.Id[..^(chain.Entry.Name.Length + 1)];
        var text = new StringBuilder("Trace.Row(\"").Append(shape).Append("\", \"").Append(chain.Entry.Name)
            .Append("\", ").Append(ChainText.Root(chain));
        if (chain.Entry.Arming.Length > 0)
        {
            text.Append(", ").Append(chain.Entry.Arming);
        }

        if (chain.Entry.NulledLink is { } nulled)
        {
            text.Append(", nulls: NullArg.").Append(nulled);
        }
        else if (chain.Entry.NullsTerminal)
        {
            text.Append(", nulls: NullArg.Terminal");
        }
        else if (chain.Entry.NullsResult)
        {
            text.Append(", nulls: NullArg.Result");
        }

        if (chain.Shape.Kind is null && ArgumentSlots.Of(chain.Shape).Count > 0)
        {
            text.Append(", counts: ").Append(ArgumentSlots.Source(chain.Shape, chain.Entry));
        }

        return text.Append(')').ToString();
    }
}
