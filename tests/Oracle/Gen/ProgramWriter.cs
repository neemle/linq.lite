using System.Globalization;
using System.Text;
using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class ProgramWriter
{
    public static string Write(IReadOnlyList<ChainSpec> chains) => string.Concat(Chunks(chains));

    public static IEnumerable<string> Chunks(IReadOnlyList<ChainSpec> chains)
    {
        var groups = ChainGroups.From(chains).GroupBy(group => group.Class).ToList();
        yield return
            "#nullable enable\nusing System;\nusing System.Collections.Generic;\nusing System.Linq;\n\nnamespace "
                + "Oracle;\n\n";
        yield return EntryClass(groups.Select(group => ClassName(group.Key))) + "\n";
        yield return Support.Source + "\n";
        foreach (var chunk in groups.SelectMany(group => StateClass(group.Key, group.ToList())))
        {
            yield return chunk;
        }
    }

    // A structural state is named Kind(name=value)[Source], which is no identifier.
    internal static string ClassName(string group) =>
        group.Replace("[", "Over", StringComparison.Ordinal).Replace("]", string.Empty, StringComparison.Ordinal)
            .Replace("(", "With", StringComparison.Ordinal).Replace("=", "Is", StringComparison.Ordinal)
            .Replace(",", "And", StringComparison.Ordinal).Replace(")", string.Empty, StringComparison.Ordinal)
        + "Chains";

    internal static string EntryClass(IEnumerable<string> classes)
    {
        var text = new StringBuilder("internal static class Program\n{\n    private static int Main()\n    {\n");
        foreach (var name in classes)
        {
            text.Append("        foreach (var record in ").Append(name)
                .Append(".Run())\n        {\n            Console.WriteLine(record);\n        }\n\n");
        }

        return text.Append("        return 0;\n    }\n}\n").ToString();
    }

    private static IEnumerable<string> StateClass(string group, IReadOnlyList<ChainGroup> chains)
    {
        yield return "\ninternal static class " + ClassName(group)
            + "\n{\n    public static string[] Run() =>\n    [\n";
        for (var i = 0; i < chains.Count; i++)
        {
            yield return "        " + RunEntry(MethodName(i), chains[i]) + ",\n";
        }

        yield return "    ];\n";
        for (var i = 0; i < chains.Count; i++)
        {
            yield return "\n" + Methods(MethodName(i), chains[i]);
        }

        yield return (chains[0].First.Shape.Kind?.Members ?? string.Empty) + "}\n";
    }

    internal static string RunEntry(string name, ChainGroup group) =>
        group.Rowed ? RowText.Run(name, group) : name + "()";

    internal static string Methods(string name, ChainGroup group) =>
        group.Rowed ? RowText.Rows(name, group) + "\n" + Method(name, group.First) : Method(name, group.First);

    internal static string MethodName(int index) => "C" + index.ToString("0000", CultureInfo.InvariantCulture);

    private static string Method(string name, ChainSpec chain) => chain.Family switch
    {
        _ when chain.Shape.Kind is not null => SpelledText.Method(name, chain),
        ChainFamily.Twice => Scenarios.Twice(name, chain),
        ChainFamily.Nested => Scenarios.Nested(name, chain),
        ChainFamily.Recursive => Scenarios.Recursive(name, chain),
        ChainFamily.Configuring => Scenarios.Configuring(name, chain),
        ChainFamily.Table => Scenarios.Plain(name, chain),
        _ => RowText.Plain(name, chain),
    };
}
