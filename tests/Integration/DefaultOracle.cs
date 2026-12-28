using LinqLite.Emit;
using LinqLite.Oracle;
using Neemle.LinqLite.Tools;

namespace LinqLite.Integration.Tests;

internal static class DefaultOracle
{
    // Its text and its ids are held in files for the many readers of one run: in memory they take gigabytes.
    public static OracleProgram Program { get; } = Held(OracleProgram.Build());

    // Every shape in one program, for the checks of one compilation: each chain over the entries of many elements.
    public static string Shapes(IReadOnlyList<RootKind> roots, ShardSpec? part = null) => ProgramWriter.Write(
        [.. OracleSet.Default.Chains().Where(chain => InEveryShapeProgram(chain) && roots.Contains(chain.Root)
            && (part is null || part.Owns(chain.Shape.Key)))]);

    // A generated root has entries of its own, so an entry is taken by what it holds and not by its name.
    public static bool InEveryShapeProgram(ChainSpec chain) => chain.Entry.Situation == Situation.Many;

    private static OracleProgram Held(OracleProgram built)
    {
        var ids = new RecordLines();
        AppDomain.CurrentDomain.ProcessExit += (_, _) => ids.Dispose();
        foreach (var id in built.Ids)
        {
            ids.Add(id);
        }

        return built with { Source = OracleText.Held(built.Source), Ids = ids };
    }
}
