using System.Collections.Generic;
using LinqLite.Emit;

namespace LinqLite.Generator;

public static class HintNames
{
    private const string Prefix = "LinqLite.";

    private const string Suffix = ".g.cs";

    public const string Attribute = Prefix + LocationAttribute.Name + Suffix;

    public static string For(string key, ISet<string> taken)
    {
        var baseName = Prefix + Emitter.KeyHash(key);
        var name = baseName;
        for (var number = 1; !taken.Add(name); number++)
        {
            name = baseName + "." + number;
        }

        return name + Suffix;
    }

    public static string Site(string hint, int site) => hint[..^Suffix.Length] + ".site" + site + Suffix;

    public static string Scope(string hint) =>
        Emitter.Scope(hint[Prefix.Length..^Suffix.Length].Replace('.', '_'));
}
