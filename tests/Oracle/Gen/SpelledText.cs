using System.Text;
using LinqLite.Emit;

namespace LinqLite.Oracle;

// The method of a chain over a spelled kind: its lambdas as locals typed by a witness, then the chain over them.
internal static class SpelledText
{
    public static string Method(string name, ChainSpec chain)
    {
        var kind = chain.Shape.Kind!;
        return kind.Instantiations.Count == 0 ? Closed(name, chain, kind) : Open(name, chain, kind);
    }

    private static string Closed(string name, ChainSpec chain, SpelledKind kind) =>
        RowText.Head(name, chain) + "        try\n        {\n" + Body(chain, kind)
        + "            return Trace.Record(row.Id, " + Outcome(kind) + ");\n" + RowText.Catch;

    private static string Open(string name, ChainSpec chain, SpelledKind kind)
    {
        var helper = "G" + name[1..];
        var text = new StringBuilder(RowText.Head(name, chain));
        var outcomes = new List<string>();
        foreach (var instantiation in kind.Instantiations)
        {
            outcomes.Add("outcome" + outcomes.Count);
            text.Append("        Trace.Rearm();\n        var ").Append(outcomes[^1]).Append(" = ").Append(helper)
                .Append(instantiation).Append(";\n");
        }

        text.Append("        return Trace.Record(row.Id, ").Append(string.Join(" + \"|\" + ", outcomes))
            .Append(");\n    }\n\n");
        text.Append("    private static string ").Append(helper).Append(kind.TypeParameter).Append("(Row<")
            .Append(ChainText.RootType(chain)).Append("> row").Append(kind.Parameters).Append(')')
            .Append(kind.Constraint).Append("\n    {\n        try\n        {\n").Append(Body(chain, kind));
        text.Append("            return ").Append(Outcome(kind)).Append(";\n        }\n");
        return text.Append("        catch (Exception e)\n        {\n            return Trace.Failure(e);\n")
            .Append("        }\n    }\n").ToString();
    }

    private static string Outcome(SpelledKind kind) => kind.Guarded
        ? "Trace.Shown(result) + Trace.Origin(source, result) + Trace.Guard(source, result, before)"
        : "Trace.Shown(result)";

    private static string Body(ChainSpec chain, SpelledKind kind)
    {
        var links = new SpelledLinks(chain.Shape, kind);
        var terminal = SpelledTerminals.Argument(chain.Shape, kind, links);
        var text = new StringBuilder("            ").Append(Source(chain.Root, kind)).Append(";\n");
        text.Append(kind.Guarded ? "            var before = Trace.Snapshot(source);\n" : string.Empty);
        foreach (var local in links.Locals)
        {
            text.Append("            var ").Append(local).Append(";\n");
        }

        return text.Append("            var result = ").Append(kind.Receiver).Append(links.Calls).Append('.')
            .Append(chain.Shape.Links[^1]).Append('(').Append(terminal).Append(");\n").ToString();
    }

    private static string Source(RootKind root, SpelledKind kind) => (kind.Item, root) switch
    {
        ("v => v", _) => "var source = row.Source",
        (_, RootKind.List) => "var source = Trace.Listed(row.Source, " + kind.Item + ")!",
        _ => "var source = Trace.Carried(row.Source, " + kind.Item + ")!",
    };
}
