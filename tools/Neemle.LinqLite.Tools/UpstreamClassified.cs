using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

// Test name, with or without the arguments of a theory, to `defect LINQ-n` or `reference internals: <one line>`.
internal static class UpstreamClassified
{
    public const string None = "UNCLASSIFIED";

    public static IReadOnlyDictionary<string, string> Table { get; } = new Dictionary<string, string>();

    public static UpstreamFailure Mark(string name, IReadOnlyDictionary<string, string> table)
    {
        var text = table.GetValueOrDefault(name) ?? table.GetValueOrDefault(Method(name));
        return new UpstreamFailure(name, text ?? None);
    }

    public static bool Covers(string row, string name)
    {
        return row == name || row == Method(name);
    }

    private static string Method(string name)
    {
        return name.Split('(')[0];
    }
}
