using System;
using System.IO;

namespace Neemle.LinqLite.Tools;

internal sealed record ToolContext(TextWriter Output, Func<string, string?> Variable)
{
    public static ToolContext Process => new(Console.Out, Environment.GetEnvironmentVariable);
}
