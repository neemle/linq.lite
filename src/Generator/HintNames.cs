using System;
using System.Collections.Generic;
using System.Text;

namespace LinqLite.Generator;

internal static class HintNames
{
    public static string For(string key, ISet<string> taken)
    {
        var baseName = "LinqLite." + Hash(key);
        var name = baseName;
        for (var suffix = 1; !taken.Add(name); suffix++)
        {
            name = baseName + "." + suffix;
        }

        return name + ".g.cs";
    }

    private static string Hash(string text)
    {
        var hash = 14695981039346656037UL;
        foreach (var b in Encoding.UTF8.GetBytes(text))
        {
            hash = (hash ^ b) * 1099511628211UL;
        }

        return hash.ToString("x16");
    }
}
