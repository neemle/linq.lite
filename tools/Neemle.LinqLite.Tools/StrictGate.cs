namespace Neemle.LinqLite.Tools;

// The switch of the strict bar: report only, until the repository variable STRICT_GATE is "required".
internal static class StrictGate
{
    public static bool Required(ToolContext tool) => tool.Variable("STRICT_GATE") == "required";
}
