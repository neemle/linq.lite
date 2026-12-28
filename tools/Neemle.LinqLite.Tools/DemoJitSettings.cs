namespace Neemle.LinqLite.Tools;

internal sealed record DemoJitSettings(string? Bin, string? Keep, string? Errors)
{
    public static DemoJitSettings Read(ToolContext context)
    {
        return new DemoJitSettings(Set(context, "DEMO_BIN"), Set(context, "DEMO_OUT"), Set(context, "DEMO_ERR"));
    }

    private static string? Set(ToolContext context, string name)
    {
        var value = context.Variable(name);
        return string.IsNullOrEmpty(value) ? null : value;
    }
}
