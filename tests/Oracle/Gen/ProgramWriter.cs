using System.Globalization;
using System.Text;
using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class ProgramWriter
{
    public static string Write(IReadOnlyList<ChainSpec> chains)
    {
        var groups = ChainGroups.From(chains).GroupBy(group => group.Class).ToList();
        var text = new StringBuilder();
        text.Append(
            "#nullable enable\nusing System;\nusing System.Collections.Generic;\nusing System.Linq;\n\nnamespace "
                + "Oracle;\n\n");
        text.Append(EntryClass(groups.Select(group => ClassName(group.Key)))).Append('\n');
        text.Append(Support.Source).Append('\n');
        foreach (var group in groups)
        {
            text.Append('\n').Append(StateClass(group.Key, group.ToList()));
        }

        return text.ToString();
    }

    // A structural state is named Kind(name=value)[Source], which is no identifier.
    private static string ClassName(string group) =>
        group.Replace("[", "Over", StringComparison.Ordinal).Replace("]", string.Empty, StringComparison.Ordinal)
            .Replace("(", "With", StringComparison.Ordinal).Replace("=", "Is", StringComparison.Ordinal)
            .Replace(",", "And", StringComparison.Ordinal).Replace(")", string.Empty, StringComparison.Ordinal)
        + "Chains";

    private static string EntryClass(IEnumerable<string> classes)
    {
        var text = new StringBuilder("internal static class Program\n{\n    private static int Main()\n    {\n");
        foreach (var name in classes)
        {
            text.Append("        foreach (var record in ").Append(name)
                .Append(".Run())\n        {\n            Console.WriteLine(record);\n        }\n\n");
        }

        return text.Append("        return 0;\n    }\n}\n").ToString();
    }

    private static string StateClass(string group, IReadOnlyList<ChainGroup> chains)
    {
        var text = new StringBuilder("internal static class ").Append(ClassName(group));
        text.Append("\n{\n    public static string[] Run() =>\n    [\n");
        for (var i = 0; i < chains.Count; i++)
        {
            text.Append("        ").Append(RunEntry(MethodName(i), chains[i])).Append(",\n");
        }

        text.Append("    ];\n");
        for (var i = 0; i < chains.Count; i++)
        {
            text.Append('\n').Append(Methods(MethodName(i), chains[i]));
        }

        return text.Append("}\n").ToString();
    }

    private static string RunEntry(string name, ChainGroup group) =>
        group.Rowed ? RowText.Run(name, group) : name + "()";

    private static string Methods(string name, ChainGroup group) =>
        group.Rowed ? RowText.Rows(name, group) + "\n" + Method(name, group.First) : Method(name, group.First);

    private static string MethodName(int index) => "C" + index.ToString("0000", CultureInfo.InvariantCulture);

    private static string Method(string name, ChainSpec chain) => chain.Family switch
    {
        ChainFamily.Twice => Scenarios.Twice(name, chain),
        ChainFamily.Nested => Scenarios.Nested(name, chain),
        ChainFamily.Recursive => Scenarios.Recursive(name, chain),
        ChainFamily.Configuring => Scenarios.Configuring(name, chain),
        ChainFamily.Table => Scenarios.Plain(name, chain),
        _ => RowText.Plain(name, chain),
    };
}
