using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Neemle.LinqLite.Tools;

internal sealed record DemoImageRequest(string Source, string Out, string Rid)
{
    public string Project { get; init; } = "samples/Demo";

    public string Binary { get; init; } = "Demo";

    public string Enabled { get; init; } = "true";

    public string Version { get; init; } = "";

    public string Optimization { get; init; } = "";

    public string Extra { get; init; } = "";

    public string Generated => Path.Join(Out, "gen");

    public static DemoImageRequest Read(string source, string output, Architecture architecture, ToolContext context)
    {
        return new DemoImageRequest(source, output, RuntimeIdentifier(architecture))
        {
            Project = context.Variable("PROJECT") ?? "samples/Demo",
            Binary = context.Variable("BIN") ?? "Demo",
            Enabled = context.Variable("LINQLITE_ENABLED") ?? "true",
            Version = context.Variable("LINQLITE_VERSION") ?? "",
            Optimization = context.Variable("OPTIMIZATION") ?? "",
            Extra = context.Variable("MSBUILD_EXTRA") ?? "",
        };
    }

    public string[] Properties()
    {
        string[] optimization = Optimization.Length == 0 ? [] : [$"-p:OptimizationPreference={Optimization}"];
        return
        [
            $"-p:LinqLitePackageVersion={Version}", $"-p:LinqLiteEnabled={Enabled}", "-p:PublishAot=true",
            "-p:StaticExecutable=true", "-p:InvariantGlobalization=true", .. optimization,
            "-p:EmitCompilerGeneratedFiles=true", $"-p:CompilerGeneratedFilesOutputPath={Generated}",
            .. Extra.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries),
        ];
    }

    private static string RuntimeIdentifier(Architecture architecture)
    {
        return architecture switch
        {
            Architecture.Arm64 => "linux-musl-arm64",
            Architecture.X64 => "linux-musl-x64",
            _ => throw new ToolFailure($"unsupported {architecture}"),
        };
    }
}
