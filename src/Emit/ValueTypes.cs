using System;
using System.Collections.Generic;

namespace LinqLite.Emit;

// Whether a type text names a value type; null where only the runtime knows.
internal static class ValueTypes
{
    private static readonly HashSet<string> Values = new(StringComparer.Ordinal)
    {
        "bool", "byte", "sbyte", "char", "decimal", "double", "float", "int", "uint", "nint", "nuint", "long", "ulong",
        "short", "ushort", "global::System.Int32", "global::System.Boolean",
    };

    private static readonly HashSet<string> References = new(StringComparer.Ordinal) { "string", "object", "dynamic" };

    // True unless the text is a reference or a primitive: a returned copy may then be a large struct.
    public static bool MayBeLarge(string text) =>
        !Values.Contains(text.Trim().TrimEnd('?').TrimEnd()) && Known(text) != false;

    public static bool? Known(string text)
    {
        var bare = text.Trim().TrimEnd('?').TrimEnd();
        if (Values.Contains(bare) || bare.StartsWith('('))
        {
            return !bare.EndsWith(']');
        }

        return References.Contains(bare) || bare.EndsWith(']') ? false : null;
    }
}
