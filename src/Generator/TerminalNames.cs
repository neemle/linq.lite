using LinqLite.Emit;

namespace LinqLite.Generator;

internal static class TerminalNames
{
    public static bool TryGet(string name, out TerminalKind kind)
    {
        switch (name)
        {
            case "Count":
                kind = TerminalKind.Count;
                return true;
            case "Sum":
                kind = TerminalKind.Sum;
                return true;
            default:
                kind = default;
                return false;
        }
    }
}
