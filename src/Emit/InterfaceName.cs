using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace LinqLite.Emit;

// An explicit member is named by its interface spelled in full, and metadata holds 1023 bytes of a name.
internal static class InterfaceName
{
    private const int Longest = 1023;

    private const int Spelled = 10;

    private const string Around = "System.Collections.Generic.IEnumerable<>.GetEnumerator";

    private static readonly HashSet<string> Keywords =
    [
        "bool", "byte", "sbyte", "char", "short", "ushort", "int", "uint", "long", "ulong", "float", "double",
        "decimal", "string", "object", "nint", "nuint",
    ];

    public static bool Fits(string element) => Around.Length
        + Encoding.UTF8.GetByteCount(element.Replace("global::", string.Empty).Replace(" ", string.Empty))
        + (Spelled * TypeText.Names(element).Count(Keywords.Contains)) <= Longest;
}
