using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

internal static class DemoArtifacts
{
    public const string Aot = "demo-aot";
    public const string Jit = "demo-jit";
    public const string Off = "off";
    public const string On = "on";
    public const string AotBinary = "Demo";
    public const string JitFolder = "bin";
    public const string JitBinary = "bin/Demo.dll";
    public const string InfoFact = "info";

    public static readonly IReadOnlyList<string> Kinds = [Aot, Jit];
    public static readonly IReadOnlyList<string> Modes = [Off, On];

    public static readonly IReadOnlyList<string> Slots =
        [$"{Jit}/{Off}", $"{Jit}/{On}", $"{Aot}/{Off}", $"{Aot}/{On}"];

    public static string MainFile(string kind)
    {
        return kind == Aot ? AotBinary : JitBinary;
    }
}
