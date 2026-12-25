using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace LinqLite.Emit;

// An explicit member is named by its interface spelled in full, metadata holds 1023 bytes, one public member stands in.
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

    public static int? SecondTooLong(ChainPlan plan)
    {
        var results = plan.Stages.Select(stage => stage.ResultElementType).ToList();
        string[] root = RootTraits.Generated(plan.Root) ? [plan.ElementType] : [];
        var tooLong = root.Concat(results).Where(text => !Fits(text)).DistinctBy(TypeText.RunTimeType).ToList();
        return tooLong.Count > 1 ? results.IndexOf(tooLong[1]) : null;
    }
}
