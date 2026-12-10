using System.Collections.Immutable;
using Neemle.LinqLite.Core.Code;

namespace Neemle.LinqLite.Core.Application;

internal static class StageChunks
{
    internal const int Limit = 5;

    internal static ImmutableArray<ProgramStage> Of(Program program)
    {
        var total = program.Parameters.Length;
        if (program.Stages.IsEmpty && total <= Limit) return program.Stages;
        var stages = new List<ProgramStage>();
        var from = 0;
        var checks = 0;
        foreach (var stage in program.Stages.Append(new ProgramStage(total, -1)))
        {
            while (stage.Parameters - from > Room(from))
            {
                from += Room(from);
                stages.Add(new ProgramStage(from, checks));
            }
            if (stage.Checks < 0) break;
            stages.Add(stage);
            from = stage.Parameters;
            checks = stage.Checks;
        }
        return [.. stages];
    }

    private static int Room(int from) => from == 0 ? Limit : Limit - 1;
}
