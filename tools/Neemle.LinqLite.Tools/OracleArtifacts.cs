using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

internal static class OracleArtifacts
{
    public const string Jit = "oracle-jit";
    public const string Aot = "oracle-aot";
    public const string AotCompact = "oracle-aot-compact";
    public const string Off = "off";
    public const string On = "on";
    public const string JitOn = "oracle-jit/on";
    public const string AotOff = "oracle-aot/off";
    public const string AotOn = "oracle-aot/on";
    public const string CompactOff = "oracle-aot-compact/off";
    public const string CompactOn = "oracle-aot-compact/on";
    public const string Manifest = "manifest.json";
    public const string Output = "output.txt";
    public const string CompactOutput = "compact.txt";
    public const string OffOutput = "output-off.txt";
    public const string Gen = "gen.txt";
    public const string Report = "report.sarif";
    public const string Alloc = "alloc-gate.json";
    public const string Log = "aot.log";
    public const string TreeZip = "gen.zip";
    public const string TreeIndex = "gen-index.json";
    public const string SwitchFile = "switch.txt";
    public const string CompactSwitchFile = "compact-switch.txt";
    public const string Switch = "System.Linq.Enumerable.IsSizeOptimized";
    public const string ProgramFact = "program_sha256";
    public const string SwitchFact = "size_optimized";
    public const string CountsFact = "counts";
    public const string IlFact = "il_warnings";
    public const string InfoFact = "info";
    public const string ShardFact = "shard";

    public static readonly IReadOnlyList<string> Slots = [JitOn, AotOff, AotOn, CompactOff, CompactOn];
    public static readonly IReadOnlyList<string> JitSlots = [JitOn];

    public static IReadOnlyList<string> Required(string kind)
    {
        return kind == Jit ? [Output, OffOutput, Gen, Report, Alloc] : [Output, Gen, Log];
    }
}
