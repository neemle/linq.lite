using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// The only rows of the instr gate whose instruction comparison warns, each on the platforms where it was above.
internal static class InstrWarnings
{
    public const string Reason = "more instructions than System.Linq that no code change removed, "
        + "approved by the owner on 2027-01-02 as a warning only (LINQ-678, CI run 53031813428)";

    private const string JitX64 = "JIT x86-64";
    private const string JitArm64 = "JIT ARM64";
    private const string AotX64 = "NativeAOT x86-64";
    private const string AotArm64 = "NativeAOT ARM64";

    private static readonly (string Name, string[] Platforms)[] Listed =
    [
        ("concat-empty-tolist", [JitX64, JitArm64, AotX64, AotArm64]),
        ("conditional-null-where-count", [JitX64, JitArm64]),
        ("segment-lambda-throws", [AotX64]),
        ("string-lambda-throws", [AotX64, AotArm64]),
        ("grid-lambda-throws", [AotX64]),
        ("dictionary-lambda-throws", [AotX64]),
        ("linked-list-lambda-throws", [AotX64]),
        ("hash-set-lambda-throws", [AotX64]),
        ("values-lambda-throws", [AotX64]),
        ("subclass-list-lambda-throws", [AotX64, AotArm64]),
        ("immutable-array-lambda-throws", [AotArm64]),
    ];

    public static IEnumerable<string> Names => Listed.Select(entry => entry.Name);

    public static IEnumerable<string> Entries =>
        Listed.Select(entry => $"{entry.Name} ({string.Join(", ", entry.Platforms)})");

    public static bool Excuses(string name, string platform)
    {
        return Listed.Any(entry => entry.Name == name && entry.Platforms.Contains(platform));
    }

    public static IEnumerable<ScenarioMeasure> Enforced(
        IEnumerable<ScenarioMeasure> rows, string runtime, string? architecture)
    {
        var platform = NotBetter.Platform(runtime, architecture);
        return rows.Where(row => !Excuses(row.Name, platform));
    }
}
