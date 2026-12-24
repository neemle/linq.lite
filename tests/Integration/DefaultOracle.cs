using LinqLite.Emit;
using LinqLite.Oracle;

namespace LinqLite.Integration.Tests;

internal static class DefaultOracle
{
    // Its pieces are held for the many readers of one run.
    public static OracleProgram Program { get; } = Held(OracleProgram.Build());

    // Every shape in one program, for the checks of one compilation: each chain over the two entries of many elements.
    public static string Shapes(IReadOnlyList<RootKind> roots) => ProgramWriter.Write(
        [.. OracleSet.Default.Chains().Where(chain => InEveryShapeProgram(chain) && roots.Contains(chain.Root))]);

    public static bool InEveryShapeProgram(ChainSpec chain) => chain.Entry.Name is "n2" or "n5";

    private static OracleProgram Held(OracleProgram built) => built with { Source = [.. built.Source] };
}
