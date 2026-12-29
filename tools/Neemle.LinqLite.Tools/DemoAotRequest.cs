using System;
using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

internal sealed record DemoAotRequest(string Channel, string Mode, string Name)
{
    public IReadOnlyList<string> Arguments { get; init; } = [];

    public string Optimization { get; init; } = "Size";

    public string Extra { get; init; } = "";

    public string Project { get; init; } = "samples/Demo";

    public string Binary { get; init; } = "Demo";

    public string Expected { get; init; } = "samples/Demo/expected.txt";

    public string? Keep { get; init; }

    public string? Generated { get; init; }

    public string? Log { get; init; }

    public static DemoAotRequest Read(string[] args, ToolContext context)
    {
        var channel = args[0].EndsWith(".x", StringComparison.Ordinal) ? args[0][..^2] : args[0];
        var mode = args.Length > 1 ? args[1] : "both";
        var name = args.Length > 2 ? args[2] : "demo-aot";
        return new DemoAotRequest(channel, mode, name)
        {
            Arguments = args.Length > 3 ? args[3..] : [],
            Optimization = context.Variable("OPTIMIZATION") ?? "Size",
            Extra = context.Variable("MSBUILD_EXTRA") ?? "",
            Project = context.Variable("AOT_PROJECT") ?? "samples/Demo",
            Binary = context.Variable("AOT_BIN") ?? "Demo",
            Expected = context.Variable("AOT_EXPECT") ?? "samples/Demo/expected.txt",
            Keep = Set(context, "DEMO_OUT"),
            Generated = Set(context, "DEMO_GEN"),
            Log = Set(context, "DEMO_LOG"),
        };
    }

    private static string? Set(ToolContext context, string name)
    {
        var value = context.Variable(name);
        return string.IsNullOrEmpty(value) ? null : value;
    }
}
